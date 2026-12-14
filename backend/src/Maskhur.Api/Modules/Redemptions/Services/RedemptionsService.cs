// using Maskhur.Api.Authorization;
// using Maskhur.Api.Common;
// using Maskhur.Api.Config;
// using Maskhur.Api.Data;
// using Maskhur.Api.Helpers;
// using Maskhur.Api.Modules.CardNotifications.Models;
// using Maskhur.Api.Modules.Loyalty.Services;
// using Maskhur.Api.Modules.Redemptions.Dtos;
// using Maskhur.Api.Modules.Redemptions.Models;
// using Maskhur.Api.Modules.Wallet.Services;
// using Microsoft.EntityFrameworkCore;
// using Microsoft.Extensions.Options;

// namespace Maskhur.Api.Modules.Redemptions.Services;

// /// <summary>
// /// Spending points at the counter. Flow: hold the points, the member approves in the app, the cashier completes.
// /// Held points leave the available balance straight away, so they cannot be spent twice; a hold that is not
// /// completed in time goes back to the member.
// /// </summary>
// public class RedemptionsService
// {
//     private readonly AppDbContext _db;
//     private readonly CurrentUser _currentUser;
//     private readonly LoyaltyEngine _engine;
//     private readonly LedgerService _ledger;
//     private readonly LoyaltyRuntimeSettings _runtime;

//     public RedemptionsService(AppDbContext db, CurrentUser currentUser, LoyaltyEngine engine, LedgerService ledger, IOptions<LoyaltyRuntimeSettings> runtime)
//     {
//         _db = db;
//         _currentUser = currentUser;
//         _engine = engine;
//         _ledger = ledger;
//         _runtime = runtime.Value;
//     }

//     private static RedemptionDto ToDto(Redemption r) => new()
//     {
//         Id = r.Id, MemberId = r.MemberId, BusinessId = r.BusinessId, BranchId = r.BranchId, Points = r.Points,
//         DiscountAmount = r.DiscountAmount, Status = r.Status, HoldExpiresAt = r.HoldExpiresAt, ConfirmedAt = r.ConfirmedAt,
//         CreatedAt = r.CreatedAt, BillAmount = r.BillAmount, MemberConfirmed = r.MemberConfirmedAt != null, DiscountCode = r.DiscountCode
//     };

//     // ------------------------------------------------------------------ staff endpoints

//     // POST /api/v1/pos/redemptions
//     public async Task<RedemptionDto> CreateHold(CreateRedemptionDto request, string idempotencyKey, CancellationToken ct)
//     {
//         var branch = await _db.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == request.BranchId, ct) ?? throw new NotFoundException("Branch not found.");
//         _currentUser.EnsureBusinessAccess(branch.BusinessId);
//         _currentUser.EnsureBranchAccess(branch.Id);
//         return await CreateHoldCore(branch.BusinessId, branch.Id, _currentUser.UserIdOrNull, null, request, idempotencyKey, ct);
//     }

//     // GET /api/v1/pos/redemptions/{id}
//     public async Task<RedemptionDto> GetRedemption(Guid id, CancellationToken ct)
//     {
//         var r = await Load(id, _currentUser.IsPlatformStaff ? null : _currentUser.BusinessId, false, ct);
//         _currentUser.EnsureBranchAccess(r.BranchId);
//         return ToDto(r);
//     }

//     // POST /api/v1/pos/redemptions/{id}/confirm
//     public async Task<RedemptionDto> ConfirmAtPos(Guid id, CancellationToken ct)
//     {
//         var r = await Load(id, _currentUser.IsPlatformStaff ? null : _currentUser.BusinessId, false, ct);
//         _currentUser.EnsureBranchAccess(r.BranchId);
//         return await ConfirmCore(id, r.BusinessId, null, ct);
//     }

//     // POST /api/v1/pos/redemptions/{id}/cancel
//     public async Task<RedemptionDto> CancelHold(Guid id, CancellationToken ct)
//     {
//         var r = await Load(id, _currentUser.IsPlatformStaff ? null : _currentUser.BusinessId, false, ct);
//         _currentUser.EnsureBranchAccess(r.BranchId);
//         return await CancelCore(id, r.BusinessId, ct);
//     }

//     // ------------------------------------------------------------------ member endpoints

//     // POST /api/v1/me/redemptions/{id}/confirm
//     public async Task<RedemptionDto> MemberConfirm(Guid id, CancellationToken ct)
//     {
//         var r = await _db.Redemptions.FirstOrDefaultAsync(x => x.Id == id && x.MemberId == _currentUser.UserId, ct)
//                 ?? throw new NotFoundException("Redemption not found.");
//         if (r.Status == RedemptionStatus.Confirmed || r.MemberConfirmedAt != null) return ToDto(r);
//         if (r.Status != RedemptionStatus.Hold) throw new BadRequestException($"This redemption is {r.Status.ToString().ToLowerInvariant()}.");
//         if (r.HoldExpiresAt < DateTime.UtcNow)
//         {
//             await ExpireOneAsync(r.Id, ct);
//             throw new BadRequestException("This request expired. Ask the cashier to start again.");
//         }
//         r.MemberConfirmedAt = DateTime.UtcNow;
//         await _db.SaveChangesAsync(ct);
//         return ToDto(r);
//     }

//     // GET /api/v1/me/redemptions
//     public async Task<PagedResult<RedemptionDto>> ListMyRedemptions(PagedQuery query, CancellationToken ct)
//     {
//         var page = await _db.Redemptions.AsNoTracking().Where(r => r.MemberId == _currentUser.UserId)
//             .OrderByDescending(r => r.CreatedAt).ToPagedAsync(query, ct);
//         return new PagedResult<RedemptionDto> { Page = page.Page, PageSize = page.PageSize, TotalCount = page.TotalCount, Items = page.Items.Select(ToDto).ToList() };
//     }

//     // ------------------------------------------------------------------ core (also used by the Odoo / Shopify API)

//     /// <summary>Checks the rules for this bill, then holds the points. A retry with the same key returns the same hold.</summary>
//     public async Task<RedemptionDto> CreateHoldCore(Guid businessId, Guid branchId, Guid? staffUserId, Guid? integrationId,
//         CreateRedemptionDto request, string idempotencyKey, CancellationToken ct)
//     {
//         if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("The Idempotency-Key header is required.");
//         var key = idempotencyKey.Trim();

//         var existing = await _db.Redemptions.AsNoTracking().FirstOrDefaultAsync(r => r.BusinessId == businessId && r.IdempotencyKey == key, ct);
//         if (existing is not null)
//         {
//             if (existing.MemberId != request.MemberId || existing.Points != request.Points)
//                 throw new ConflictException("This Idempotency-Key was already used for a different redemption.");
//             return ToDto(existing);
//         }

//         var branch = await _db.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == branchId && b.BusinessId == businessId, ct)
//                      ?? throw new NotFoundException("Branch not found.");
//         if (!branch.IsActive) throw new BadRequestException("This branch is switched off.");

//         var member = await _db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == request.MemberId, ct) ?? throw new NotFoundException("Member not found.");
//         if (member.Status != MemberStatus.Active) throw new BadRequestException("This membership is not active.");
//         if (request.Points <= 0) throw new BadRequestException("Enter the points to redeem.");
//         if (request.BillAmount <= 0) throw new BadRequestException("Enter the bill total.");

//         var now = DateTime.UtcNow;
//         var available = await _db.PointsWallets.AsNoTracking().Where(w => w.MemberId == member.Id).Select(w => w.AvailablePoints).FirstOrDefaultAsync(ct);
//         var tier = await _engine.TierOfAsync(member, ct);
//         var limits = await _engine.GetRedeemLimitsAsync(businessId, tier, available, request.BillAmount, now, ct)
//                      ?? throw new BadRequestException("Redeeming points is not switched on yet.");

//         if (request.Points < limits.MinPoints) throw new BadRequestException($"The minimum to redeem is {limits.MinPoints:N0} points.");
//         if (request.Points > available) throw new BadRequestException("The member does not have enough available points.");
//         if (request.Points > limits.MaxPoints)
//             throw new BadRequestException($"At most {limits.MaxPoints:N0} points ({limits.MaxPercentOfBill:0.##}% of the bill) can be used on this bill.");

//         var discount = Math.Round(request.Points * limits.PointValue, 3, MidpointRounding.ToZero);
//         var redemption = new Redemption
//         {
//             MemberId = member.Id, BusinessId = businessId, BranchId = branchId, StaffUserId = staffUserId, PosIntegrationId = integrationId,
//             Points = request.Points, DiscountAmount = discount, BillAmount = request.BillAmount, Status = RedemptionStatus.Hold,
//             HoldExpiresAt = now.AddMinutes(_runtime.RedemptionHoldMinutes), IdempotencyKey = key
//         };

//         try
//         {
//             await using var tx = await _db.Database.BeginTransactionAsync(ct);
//             _db.Redemptions.Add(redemption);
//             _db.Notifications.Add(new Notification
//             {
//                 MemberId = member.Id, Channel = NotificationChannel.InApp, Title = "Confirm your points redemption",
//                 Body = $"The cashier asked to use {request.Points:N0} points (KWD {discount:0.###} off). Open the Maskhur app and approve it within {_runtime.RedemptionHoldMinutes} minutes."
//             });
//             await _db.SaveChangesAsync(ct);
//             await _ledger.PostAsync(member.Id, LedgerEntryType.RedemptionHold, request.Points, businessId, branchId,
//                 "Redemption", redemption.Id, "Points held for a redemption", null, ct);
//             await tx.CommitAsync(ct);
//         }
//         catch (DbUpdateException)
//         {
//             _db.ChangeTracker.Clear();
//             var again = await _db.Redemptions.AsNoTracking().FirstOrDefaultAsync(r => r.BusinessId == businessId && r.IdempotencyKey == key, ct);
//             if (again is not null) return ToDto(again);
//             throw;
//         }
//         return ToDto(redemption);
//     }

//     /// <summary>Throws if the redemption cannot be completed right now (expired, cancelled, or the member has not approved).</summary>
//     public async Task CheckConfirmableAsync(Guid id, Guid? businessId, CancellationToken ct)
//     {
//         var r = await Load(id, businessId, false, ct);
//         if (r.Status == RedemptionStatus.Confirmed) return;
//         if (r.Status != RedemptionStatus.Hold) throw new BadRequestException($"This redemption is {r.Status.ToString().ToLowerInvariant()}.");
//         if (r.HoldExpiresAt < DateTime.UtcNow)
//         {
//             await ExpireOneAsync(r.Id, ct);
//             throw new BadRequestException("The hold expired and the points went back to the member. Start again.");
//         }
//         if (_runtime.RequireMemberConfirmation && r.MemberConfirmedAt == null)
//             throw new BadRequestException("Waiting for the member to approve in the Maskhur app.");
//     }

//     public async Task<RedemptionDto> ConfirmCore(Guid id, Guid? businessId, string? discountCode, CancellationToken ct)
//     {
//         await CheckConfirmableAsync(id, businessId, ct);
//         await using var tx = await _db.Database.BeginTransactionAsync(ct);
//         var r = await Load(id, businessId, true, ct);
//         if (r.Status == RedemptionStatus.Confirmed) return ToDto(r);   // a retry after success
//         await _ledger.PostAsync(r.MemberId, LedgerEntryType.Redeemed, r.Points, r.BusinessId, r.BranchId, "Redemption", r.Id,
//             $"Redeemed for KWD {r.DiscountAmount:0.000}", null, ct);
//         r.Status = RedemptionStatus.Confirmed;
//         r.ConfirmedAt = DateTime.UtcNow;
//         _db.Notifications.Add(new Notification
//         {
//             MemberId = r.MemberId, Channel = NotificationChannel.InApp, Title = "Points redeemed",
//             Body = $"{r.Points:N0} points were used. You got KWD {r.DiscountAmount:0.###} off your bill."
//         });
//         if (!string.IsNullOrWhiteSpace(discountCode)) r.DiscountCode = discountCode;
//         await _db.SaveChangesAsync(ct);
//         await tx.CommitAsync(ct);
//         return ToDto(r);
//     }

//     public async Task<RedemptionDto> CancelCore(Guid id, Guid? businessId, CancellationToken ct)
//     {
//         await using var tx = await _db.Database.BeginTransactionAsync(ct);
//         var r = await Load(id, businessId, true, ct);
//         if (r.Status == RedemptionStatus.Cancelled || r.Status == RedemptionStatus.Expired) return ToDto(r);
//         if (r.Status == RedemptionStatus.Confirmed) throw new ConflictException("This redemption was already completed. Use a refund instead.");
//         await _ledger.PostAsync(r.MemberId, LedgerEntryType.RedemptionHoldReleased, r.Points, r.BusinessId, r.BranchId, "Redemption", r.Id,
//             "Redemption cancelled, points returned", null, ct);
//         r.Status = RedemptionStatus.Cancelled;
//         r.CancelledAt = DateTime.UtcNow;
//         await _db.SaveChangesAsync(ct);
//         await tx.CommitAsync(ct);
//         return ToDto(r);
//     }

//     public async Task<RedemptionDto> GetCore(Guid id, Guid? businessId, CancellationToken ct) => ToDto(await Load(id, businessId, false, ct));

//     private async Task<Redemption> Load(Guid id, Guid? businessId, bool track, CancellationToken ct)
//     {
//         var q = track ? _db.Redemptions.AsQueryable() : _db.Redemptions.AsNoTracking();
//         var r = await q.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Redemption not found.");
//         if (businessId.HasValue && r.BusinessId != businessId.Value) throw new ForbiddenException();
//         return r;
//     }

//     // ------------------------------------------------------------------ expiry

//     private async Task ExpireOneAsync(Guid id, CancellationToken ct)
//     {
//         await using var tx = await _db.Database.BeginTransactionAsync(ct);
//         var r = await _db.Redemptions.FirstOrDefaultAsync(x => x.Id == id, ct);
//         if (r is null || r.Status != RedemptionStatus.Hold) return;
//         await _ledger.PostAsync(r.MemberId, LedgerEntryType.RedemptionHoldReleased, r.Points, r.BusinessId, r.BranchId, "Redemption", r.Id,
//             "Redemption expired, points returned", null, ct);
//         r.Status = RedemptionStatus.Expired;
//         await _db.SaveChangesAsync(ct);
//         await tx.CommitAsync(ct);
//     }

//     /// <summary>Called by the background worker: gives back the points of every hold that ran out of time.</summary>
//     public async Task<int> ExpireHoldsAsync(CancellationToken ct)
//     {
//         var due = await _db.Redemptions.AsNoTracking()
//             .Where(r => r.Status == RedemptionStatus.Hold && r.HoldExpiresAt < DateTime.UtcNow).Select(r => r.Id).Take(200).ToListAsync(ct);
//         var n = 0;
//         foreach (var id in due)
//         {
//             try { await ExpireOneAsync(id, ct); n++; }
//             catch (AppException) { }
//             finally { _db.ChangeTracker.Clear(); }
//         }
//         return n;
//     }
// }


using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Config;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.CardNotifications.Models;
using Maskhur.Api.Modules.Loyalty.Services;
using Maskhur.Api.Modules.Redemptions.Dtos;
using Maskhur.Api.Modules.Redemptions.Models;
using Maskhur.Api.Modules.Wallet.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Maskhur.Api.Modules.Redemptions.Services;

/// <summary>
/// Spending points at the counter. Flow: hold the points, the member approves in the app, the cashier completes.
/// Held points leave the available balance straight away, so they cannot be spent twice; a hold that is not
/// completed in time goes back to the member.
/// </summary>
public class RedemptionsService
{
    private readonly AppDbContext _db;
    private readonly CurrentUser _currentUser;
    private readonly LoyaltyEngine _engine;
    private readonly LedgerService _ledger;
    private readonly LoyaltyRuntimeSettings _runtime;

    public RedemptionsService(AppDbContext db, CurrentUser currentUser, LoyaltyEngine engine, LedgerService ledger, IOptions<LoyaltyRuntimeSettings> runtime)
    {
        _db = db;
        _currentUser = currentUser;
        _engine = engine;
        _ledger = ledger;
        _runtime = runtime.Value;
    }

    private static RedemptionDto ToDto(Redemption r) => new()
    {
        Id = r.Id, MemberId = r.MemberId, BusinessId = r.BusinessId, BranchId = r.BranchId, Points = r.Points,
        DiscountAmount = r.DiscountAmount, Status = r.Status, HoldExpiresAt = r.HoldExpiresAt, ConfirmedAt = r.ConfirmedAt,
        CreatedAt = r.CreatedAt, BillAmount = r.BillAmount, MemberConfirmed = r.MemberConfirmedAt != null, DiscountCode = r.DiscountCode
    };

    // ------------------------------------------------------------------ staff endpoints

    // POST /api/v1/pos/redemptions
    public async Task<RedemptionDto> CreateHold(CreateRedemptionDto request, string idempotencyKey, CancellationToken ct)
    {
        var branch = await _db.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == request.BranchId, ct) ?? throw new NotFoundException("Branch not found.");
        _currentUser.EnsureBusinessAccess(branch.BusinessId);
        _currentUser.EnsureBranchAccess(branch.Id);
        return await CreateHoldCore(branch.BusinessId, branch.Id, _currentUser.UserIdOrNull, null, request, idempotencyKey, ct);
    }

    // GET /api/v1/pos/redemptions/{id}
    public async Task<RedemptionDto> GetRedemption(Guid id, CancellationToken ct)
    {
        var r = await Load(id, _currentUser.IsPlatformStaff ? null : _currentUser.BusinessId, false, ct);
        _currentUser.EnsureBranchAccess(r.BranchId);
        return ToDto(r);
    }

    // POST /api/v1/pos/redemptions/{id}/confirm
    public async Task<RedemptionDto> ConfirmAtPos(Guid id, CancellationToken ct)
    {
        var r = await Load(id, _currentUser.IsPlatformStaff ? null : _currentUser.BusinessId, false, ct);
        _currentUser.EnsureBranchAccess(r.BranchId);
        return await ConfirmCore(id, r.BusinessId, null, ct);
    }

    // POST /api/v1/pos/redemptions/{id}/cancel
    public async Task<RedemptionDto> CancelHold(Guid id, CancellationToken ct)
    {
        var r = await Load(id, _currentUser.IsPlatformStaff ? null : _currentUser.BusinessId, false, ct);
        _currentUser.EnsureBranchAccess(r.BranchId);
        return await CancelCore(id, r.BusinessId, ct);
    }

    // ------------------------------------------------------------------ member endpoints

    // POST /api/v1/me/redemptions/{id}/confirm
    public async Task<RedemptionDto> MemberConfirm(Guid id, CancellationToken ct)
    {
        var r = await _db.Redemptions.FirstOrDefaultAsync(x => x.Id == id && x.MemberId == _currentUser.UserId, ct)
                ?? throw new NotFoundException("Redemption not found.");
        if (r.Status == RedemptionStatus.Confirmed || r.MemberConfirmedAt != null) return ToDto(r);
        if (r.Status != RedemptionStatus.Hold) throw new BadRequestException($"This redemption is {r.Status.ToString().ToLowerInvariant()}.");
        if (r.HoldExpiresAt < DateTime.UtcNow)
        {
            await ExpireOneAsync(r.Id, ct);
            throw new BadRequestException("This request expired. Ask the cashier to start again.");
        }
        r.MemberConfirmedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return ToDto(r);
    }

    // GET /api/v1/me/redemptions
    public async Task<PagedResult<RedemptionDto>> ListMyRedemptions(PagedQuery query, CancellationToken ct)
    {
        var page = await _db.Redemptions.AsNoTracking().Where(r => r.MemberId == _currentUser.UserId)
            .OrderByDescending(r => r.CreatedAt).ToPagedAsync(query, ct);
        return new PagedResult<RedemptionDto> { Page = page.Page, PageSize = page.PageSize, TotalCount = page.TotalCount, Items = page.Items.Select(ToDto).ToList() };
    }

    // ------------------------------------------------------------------ core (also used by the Odoo / Shopify API)

    /// <summary>Checks the rules for this bill, then holds the points. A retry with the same key returns the same hold.</summary>
    public async Task<RedemptionDto> CreateHoldCore(Guid businessId, Guid branchId, Guid? staffUserId, Guid? integrationId,
        CreateRedemptionDto request, string idempotencyKey, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("The Idempotency-Key header is required.");
        var key = idempotencyKey.Trim();

        var existing = await _db.Redemptions.AsNoTracking().FirstOrDefaultAsync(r => r.BusinessId == businessId && r.IdempotencyKey == key, ct);
        if (existing is not null)
        {
            if (existing.MemberId != request.MemberId || existing.Points != request.Points)
                throw new ConflictException("This Idempotency-Key was already used for a different redemption.");
            return ToDto(existing);
        }

        var branch = await _db.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == branchId && b.BusinessId == businessId, ct)
                     ?? throw new NotFoundException("Branch not found.");
        if (!branch.IsActive) throw new BadRequestException("This branch is switched off.");

        var member = await _db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == request.MemberId, ct) ?? throw new NotFoundException("Member not found.");
        if (member.Status != MemberStatus.Active) throw new BadRequestException("This membership is not active.");
        if (request.Points <= 0) throw new BadRequestException("Enter the points to redeem.");
        if (request.BillAmount <= 0) throw new BadRequestException("Enter the bill total.");

        var now = DateTime.UtcNow;
        var available = await _db.PointsWallets.AsNoTracking().Where(w => w.MemberId == member.Id).Select(w => w.AvailablePoints).FirstOrDefaultAsync(ct);
        var tier = await _engine.TierOfAsync(member, ct);
        var limits = await _engine.GetRedeemLimitsAsync(businessId, tier, available, request.BillAmount, now, ct)
                     ?? throw new BadRequestException("Redeeming points is not switched on yet.");

        if (request.Points < limits.MinPoints) throw new BadRequestException($"The minimum to redeem is {limits.MinPoints:N0} points.");
        if (request.Points > available) throw new BadRequestException("The member does not have enough available points.");
        if (request.Points > limits.MaxPoints)
            throw new BadRequestException($"At most {limits.MaxPoints:N0} points ({limits.MaxPercentOfBill:0.##}% of the bill) can be used on this bill.");

        var discount = Math.Round(request.Points * limits.PointValue, 3, MidpointRounding.ToZero);
        var redemption = new Redemption
        {
            MemberId = member.Id, BusinessId = businessId, BranchId = branchId, StaffUserId = staffUserId, PosIntegrationId = integrationId,
            Points = request.Points, DiscountAmount = discount, BillAmount = request.BillAmount, Status = RedemptionStatus.Hold,
            HoldExpiresAt = now.AddMinutes(_runtime.RedemptionHoldMinutes), IdempotencyKey = key
        };

        var shopName = await _db.Businesses.AsNoTracking().Where(b => b.Id == businessId).Select(b => b.NameEn).FirstOrDefaultAsync(ct) ?? "The shop";
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            _db.Redemptions.Add(redemption);
            _db.Notifications.Add(new Notification
            {
                MemberId = member.Id, Channel = NotificationChannel.InApp, Title = "Confirm your points redemption",
                Body = $"{shopName} asked to use {request.Points:N0} points (KWD {discount:0.###} off). Open the Maskhur app and approve it within {_runtime.RedemptionHoldMinutes} minutes."
            });
            await _db.SaveChangesAsync(ct);
            await _ledger.PostAsync(member.Id, LedgerEntryType.RedemptionHold, request.Points, businessId, branchId,
                "Redemption", redemption.Id, "Points held for a redemption", null, ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            _db.ChangeTracker.Clear();
            var again = await _db.Redemptions.AsNoTracking().FirstOrDefaultAsync(r => r.BusinessId == businessId && r.IdempotencyKey == key, ct);
            if (again is not null) return ToDto(again);
            throw;
        }
        return ToDto(redemption);
    }

    /// <summary>Throws if the redemption cannot be completed right now (expired, cancelled, or the member has not approved).</summary>
    public async Task CheckConfirmableAsync(Guid id, Guid? businessId, CancellationToken ct)
    {
        var r = await Load(id, businessId, false, ct);
        if (r.Status == RedemptionStatus.Confirmed) return;
        if (r.Status != RedemptionStatus.Hold) throw new BadRequestException($"This redemption is {r.Status.ToString().ToLowerInvariant()}.");
        if (r.HoldExpiresAt < DateTime.UtcNow)
        {
            await ExpireOneAsync(r.Id, ct);
            throw new BadRequestException("The hold expired and the points went back to the member. Start again.");
        }
        if (_runtime.RequireMemberConfirmation && r.MemberConfirmedAt == null)
            throw new BadRequestException("Waiting for the member to approve in the Maskhur app.");
    }

    public async Task<RedemptionDto> ConfirmCore(Guid id, Guid? businessId, string? discountCode, CancellationToken ct)
    {
        await CheckConfirmableAsync(id, businessId, ct);
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var r = await Load(id, businessId, true, ct);
        if (r.Status == RedemptionStatus.Confirmed) return ToDto(r);   // a retry after success
        await _ledger.PostAsync(r.MemberId, LedgerEntryType.Redeemed, r.Points, r.BusinessId, r.BranchId, "Redemption", r.Id,
            $"Redeemed for KWD {r.DiscountAmount:0.000}", null, ct);
        r.Status = RedemptionStatus.Confirmed;
        r.ConfirmedAt = DateTime.UtcNow;
        _db.Notifications.Add(new Notification
        {
            MemberId = r.MemberId, Channel = NotificationChannel.InApp, Title = "Points redeemed",
            Body = $"{r.Points:N0} points were used. You got KWD {r.DiscountAmount:0.###} off your bill."
        });
        if (!string.IsNullOrWhiteSpace(discountCode)) r.DiscountCode = discountCode;
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ToDto(r);
    }

    /// <summary>A paid online order was cancelled: give the spent points back. Safe to call twice; the points come back only once.</summary>
    public async Task<bool> ReverseConfirmedAsync(Guid id, Guid? businessId, string reason, CancellationToken ct)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var r = await Load(id, businessId, true, ct);
        if (r.Status != RedemptionStatus.Confirmed) return false;
        var already = await _db.PointsLedgerEntries.AnyAsync(e => e.ReferenceType == "Redemption" && e.ReferenceId == r.Id && e.EntryType == LedgerEntryType.RedemptionReversed, ct);
        if (already) return false;
        await _ledger.PostAsync(r.MemberId, LedgerEntryType.RedemptionReversed, r.Points, r.BusinessId, r.BranchId, "Redemption", r.Id, reason, null, ct);
        _db.Notifications.Add(new Notification
        {
            MemberId = r.MemberId, Channel = NotificationChannel.InApp, Title = "Points returned",
            Body = $"{r.Points:N0} points were returned to your wallet because the order was cancelled."
        });
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<RedemptionDto> CancelCore(Guid id, Guid? businessId, CancellationToken ct)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var r = await Load(id, businessId, true, ct);
        if (r.Status == RedemptionStatus.Cancelled || r.Status == RedemptionStatus.Expired) return ToDto(r);
        if (r.Status == RedemptionStatus.Confirmed) throw new ConflictException("This redemption was already completed. Use a refund instead.");
        await _ledger.PostAsync(r.MemberId, LedgerEntryType.RedemptionHoldReleased, r.Points, r.BusinessId, r.BranchId, "Redemption", r.Id,
            "Redemption cancelled, points returned", null, ct);
        r.Status = RedemptionStatus.Cancelled;
        r.CancelledAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ToDto(r);
    }

    public async Task<RedemptionDto> GetCore(Guid id, Guid? businessId, CancellationToken ct) => ToDto(await Load(id, businessId, false, ct));

    private async Task<Redemption> Load(Guid id, Guid? businessId, bool track, CancellationToken ct)
    {
        var q = track ? _db.Redemptions.AsQueryable() : _db.Redemptions.AsNoTracking();
        var r = await q.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Redemption not found.");
        if (businessId.HasValue && r.BusinessId != businessId.Value) throw new ForbiddenException();
        return r;
    }

    // ------------------------------------------------------------------ expiry

    private async Task ExpireOneAsync(Guid id, CancellationToken ct)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var r = await _db.Redemptions.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null || r.Status != RedemptionStatus.Hold) return;
        await _ledger.PostAsync(r.MemberId, LedgerEntryType.RedemptionHoldReleased, r.Points, r.BusinessId, r.BranchId, "Redemption", r.Id,
            "Redemption expired, points returned", null, ct);
        r.Status = RedemptionStatus.Expired;
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    /// <summary>Called by the background worker: gives back the points of every hold that ran out of time.</summary>
    public async Task<int> ExpireHoldsAsync(CancellationToken ct)
    {
        var due = await _db.Redemptions.AsNoTracking()
            .Where(r => r.Status == RedemptionStatus.Hold && r.HoldExpiresAt < DateTime.UtcNow).Select(r => r.Id).Take(200).ToListAsync(ct);
        var n = 0;
        foreach (var id in due)
        {
            try { await ExpireOneAsync(id, ct); n++; }
            catch (AppException) { }
            finally { _db.ChangeTracker.Clear(); }
        }
        return n;
    }
}