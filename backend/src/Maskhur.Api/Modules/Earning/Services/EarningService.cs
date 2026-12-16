// using Maskhur.Api.Authorization;
// using Maskhur.Api.Common;
// using Maskhur.Api.Config;
// using Maskhur.Api.Data;
// using Maskhur.Api.Helpers;
// using Maskhur.Api.Modules.Earning.Dtos;
// using Maskhur.Api.Modules.Earning.Models;
// using Maskhur.Api.Modules.Loyalty.Services;
// using Maskhur.Api.Modules.Members.Models;
// using Maskhur.Api.Modules.Wallet.Services;
// using Microsoft.EntityFrameworkCore;
// using Microsoft.Extensions.Options;

// namespace Maskhur.Api.Modules.Earning.Services;

// /// <summary>Everything the earning core needs. Built by the staff endpoint or by an Odoo / Shopify integration.</summary>
// public class SaleCommand
// {
//     public Guid BusinessId { get; set; }
//     public Guid BranchId { get; set; }
//     public Guid? StaffUserId { get; set; }
//     public Guid? PosIntegrationId { get; set; }
//     /// <summary>Must be loaded (tracked) from the same DbContext.</summary>
//     public Member Member { get; set; } = null!;
//     public decimal GrossAmount { get; set; }
//     public string Currency { get; set; } = "KWD";
//     public string ReceiptNumber { get; set; } = string.Empty;
//     public string IdempotencyKey { get; set; } = string.Empty;
//     public DateTime TransactionTime { get; set; }
//     public SaleSource Source { get; set; }
//     public string? ExternalReference { get; set; }
//     public List<EarnLineInput> Lines { get; set; } = new();
// }

// /// <summary>Business logic for Earning (Step 9). Concrete class, no interface.</summary>
// public class EarningService
// {
//     private readonly AppDbContext _db;
//     private readonly CurrentUser _currentUser;
//     private readonly LoyaltyEngine _engine;
//     private readonly LedgerService _ledger;
//     private readonly SecuritySettings _security;

//     public EarningService(AppDbContext db, CurrentUser currentUser, LoyaltyEngine engine, LedgerService ledger, IOptions<SecuritySettings> security)
//     {
//         _db = db;
//         _currentUser = currentUser;
//         _engine = engine;
//         _ledger = ledger;
//         _security = security.Value;
//     }

//     // ------------------------------------------------------------------ finding the member

//     /// <summary>Finds the member from a card token, a scanned barcode, a membership number or a phone number (in that order).</summary>
//     public async Task<Member> ResolveMemberAsync(MemberLookupDto r, bool consumeCardToken, CancellationToken ct)
//     {
//         Member? member = null;

//         if (!string.IsNullOrWhiteSpace(r.CardToken))
//         {
//             var hash = TokenHelper.Sha256(r.CardToken.Trim());
//             var token = await _db.CardTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
//             if (token is null || token.ExpiresAt < DateTime.UtcNow || token.UsedAt != null)
//                 throw new BadRequestException("This card code has expired or was already used. Ask the member to refresh it in the app.");
//             if (consumeCardToken) token.UsedAt = DateTime.UtcNow;
//             member = await _db.Members.FirstOrDefaultAsync(m => m.Id == token.MemberId, ct);
//         }
//         else
//         {
//             var number = MembershipNumberHelper.FromBarcode(r.Barcode) ?? MembershipNumberHelper.FromBarcode(r.MembershipNumber);
//             if (number is not null)
//                 member = await _db.Members.FirstOrDefaultAsync(m => m.MembershipNumber == number, ct);
//             else if (!string.IsNullOrWhiteSpace(r.PhoneNumber))
//             {
//                 var phone = PhoneHelper.Normalize(r.PhoneNumber, _security.DefaultCountryCode);
//                 member = await _db.Members.FirstOrDefaultAsync(m => m.PhoneNumber == phone, ct);
//             }
//             else if (!string.IsNullOrWhiteSpace(r.Barcode) || !string.IsNullOrWhiteSpace(r.MembershipNumber))
//                 throw new BadRequestException("That is not a Maskhur card number. It should look like MSK48201937.");
//             else
//                 throw new BadRequestException("Scan the card, or enter the phone number or membership number.");
//         }

//         if (member is null) throw new NotFoundException("No member found.");
//         if (member.Status != MemberStatus.Active) throw new BadRequestException("This membership is not active.");
//         return member;
//     }

//     // POST /api/v1/pos/members/lookup
//     public Task<MemberLookupResultDto> LookupMember(MemberLookupDto request, CancellationToken ct)
//         => LookupMemberCore(_currentUser.BusinessId, request, ct);

//     /// <summary>What the counter shows after scanning: name, card level, points, and whether points can be redeemed on this bill.</summary>
//     public async Task<MemberLookupResultDto> LookupMemberCore(Guid? businessId, MemberLookupDto request, CancellationToken ct)
//     {
//         var member = await ResolveMemberAsync(request, true, ct);
//         var wallet = await _db.PointsWallets.AsNoTracking().FirstOrDefaultAsync(w => w.MemberId == member.Id, ct);
//         var available = wallet?.AvailablePoints ?? 0;
//         var tier = await _engine.TierOfAsync(member, ct);

//         var result = new MemberLookupResultDto
//         {
//             MemberId = member.Id, FullName = member.FullName, MembershipNumber = member.MembershipNumber,
//             Barcode = MembershipNumberHelper.ToBarcode(member.MembershipNumber),
//             AvailablePoints = available, PendingPoints = wallet?.PendingPoints ?? 0,
//             TierCode = tier.Code, TierName = tier.NameEn, TierColor = tier.ColorHex, EarnMultiplier = tier.EarnMultiplier
//         };

//         try
//         {
//             var limits = await _engine.GetRedeemLimitsAsync(businessId, tier, available, request.BillAmount ?? 0, DateTime.UtcNow, ct);
//             if (limits is null)
//             {
//                 result.RedeemMessage = "Redeeming points is not switched on yet.";
//             }
//             else
//             {
//                 result.PointValue = limits.PointValue;
//                 result.RedeemableValue = Math.Round(available * limits.PointValue, 3, MidpointRounding.ToZero);
//                 result.MinRedeemPoints = limits.MinPoints;
//                 result.MaxRedeemPercent = limits.MaxPercentOfBill;
//                 result.MaxRedeemablePoints = limits.MaxPoints;
//                 result.MaxDiscountAmount = limits.MaxDiscount;
//                 result.CanRedeem = available >= limits.MinPoints && limits.MaxPoints >= limits.MinPoints && limits.MaxPoints > 0;
//                 if (available < limits.MinPoints) result.RedeemMessage = $"Needs at least {limits.MinPoints:N0} points to redeem.";
//                 else if (!result.CanRedeem) result.RedeemMessage = "This bill is too small to use the minimum number of points.";
//             }
//         }
//         catch (BadRequestException e)
//         {
//             result.RedeemMessage = e.Message;
//         }

//         await _db.SaveChangesAsync(ct);   // stores that a QR code token was used
//         return result;
//     }

//     // ------------------------------------------------------------------ recording a sale

//     // POST /api/v1/pos/transactions
//     public async Task<PosTransactionDto> SubmitTransaction(SubmitSaleDto request, string idempotencyKey, CancellationToken ct)
//     {
//         if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("The Idempotency-Key header is required.");
//         var branch = await _db.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == request.BranchId, ct)
//                      ?? throw new NotFoundException("Branch not found.");
//         _currentUser.EnsureBusinessAccess(branch.BusinessId);
//         _currentUser.EnsureBranchAccess(branch.Id);

//         var member = await _db.Members.FirstOrDefaultAsync(m => m.Id == request.MemberId, ct) ?? throw new NotFoundException("Member not found.");

//         var lines = new List<EarnLineInput>();
//         if (request.Lines is { Count: > 0 })
//         {
//             foreach (var l in request.Lines)
//                 lines.Add(new EarnLineInput { ProductCode = l.ProductCode, Name = l.Name, Quantity = l.Quantity <= 0 ? 1 : l.Quantity, LineAmount = l.LineAmount, CategoryHint = l.Category });
//         }
//         else
//         {
//             if (request.EligibleAmount <= 0) throw new BadRequestException("Add the products on the bill, or the qualifying amount.");
//             lines.Add(new EarnLineInput { Name = "Bill", LineAmount = request.EligibleAmount, CategoryHint = request.Category });
//         }

//         return await RecordSaleAsync(new SaleCommand
//         {
//             BusinessId = branch.BusinessId, BranchId = branch.Id, StaffUserId = _currentUser.UserIdOrNull, Member = member,
//             GrossAmount = request.GrossAmount, Currency = string.IsNullOrWhiteSpace(request.Currency) ? "KWD" : request.Currency.Trim().ToUpperInvariant(),
//             ReceiptNumber = request.ReceiptNumber.Trim(), IdempotencyKey = idempotencyKey.Trim(),
//             TransactionTime = request.TransactionTime, Source = SaleSource.Manual, Lines = lines
//         }, ct);
//     }

//     /// <summary>
//     /// The one place a sale becomes points. Matches each line to a category, applies the category rule and the member's level
//     /// multiplier, writes the transaction, credits the wallet (pending or available), then moves the member up a level if the
//     /// sale made them qualify. All of it succeeds or none of it does.
//     /// </summary>
//     public async Task<PosTransactionDto> RecordSaleAsync(SaleCommand cmd, CancellationToken ct)
//     {
//         if (cmd.Lines.Count == 0) throw new BadRequestException("The sale has no lines.");
//         if (cmd.GrossAmount <= 0) throw new BadRequestException("The bill total must be greater than zero.");
//         if (!string.Equals(cmd.Currency, "KWD", StringComparison.OrdinalIgnoreCase)) throw new BadRequestException("Only sales in KWD earn points.");
//         if (cmd.Lines.Sum(l => l.LineAmount) > cmd.GrossAmount + 0.001m) throw new BadRequestException("The lines add up to more than the bill total.");
//         if (string.IsNullOrWhiteSpace(cmd.ReceiptNumber)) throw new BadRequestException("The receipt number is required.");
//         if (cmd.Member.Status != MemberStatus.Active) throw new BadRequestException("This membership is not active.");

//         var business = await _db.Businesses.AsNoTracking().FirstOrDefaultAsync(b => b.Id == cmd.BusinessId, ct) ?? throw new NotFoundException("Business not found.");
//         if (!business.IsActive) throw new BadRequestException("This business is switched off.");

//         // A retry of the same request, or the same Odoo / Shopify order delivered twice, returns the original result.
//         var existing = await FindExisting(cmd, ct);
//         if (existing is not null) return await ToDtoAsync(existing, null, ct);

//         // Every product code is one item: once it is sold it cannot be sold again until that sale is refunded.
//         if (cmd.Source == SaleSource.Manual) await EnsureCodesAvailableAsync(cmd.BusinessId, cmd.Lines, null, ct);

//         var now = DateTime.UtcNow;
//         var at = cmd.TransactionTime == default ? now : cmd.TransactionTime.ToUniversalTime();
//         var setting = await _engine.RequirePointSettingAsync(now, ct);
//         var calc = await _engine.CalculateAsync(cmd.BusinessId, cmd.Member, cmd.Lines, at, ct);

//         var sale = new PosTransaction
//         {
//             MemberId = cmd.Member.Id, BusinessId = cmd.BusinessId, BranchId = cmd.BranchId, StaffUserId = cmd.StaffUserId,
//             PosIntegrationId = cmd.PosIntegrationId, GrossAmount = cmd.GrossAmount, EligibleAmount = calc.EligibleAmount,
//             Currency = "KWD", PointsAwarded = calc.TotalPoints, Status = TransactionStatus.Completed, ReceiptNumber = cmd.ReceiptNumber,
//             IdempotencyKey = cmd.IdempotencyKey, TransactionTime = at, Source = cmd.Source, ExternalReference = cmd.ExternalReference,
//             EarnMultiplier = calc.Multiplier
//         };

//         string? upgradedTo = null;
//         try
//         {
//             await using var tx = await _db.Database.BeginTransactionAsync(ct);
//             _db.PosTransactions.Add(sale);
//             foreach (var l in calc.Lines)
//                 _db.PosTransactionLines.Add(new PosTransactionLine
//                 {
//                     PosTransactionId = sale.Id, ProductCode = l.ProductCode, ProductName = l.Name, LoyaltyCategoryId = l.LoyaltyCategoryId,
//                     Quantity = l.Quantity, LineAmount = l.LineAmount, RateApplied = l.Rate, PointsAwarded = l.Points
//                 });
//             await _db.SaveChangesAsync(ct);
//             // Second check inside the transaction: if another cashier sold the same code a moment ago, this sale is cancelled.
//             if (cmd.Source == SaleSource.Manual) await EnsureCodesAvailableAsync(cmd.BusinessId, cmd.Lines, sale.Id, ct);

//             if (calc.TotalPoints > 0)
//             {
//                 var pending = setting.PendingDays > 0;
//                 var entry = await _ledger.PostAsync(cmd.Member.Id, pending ? LedgerEntryType.EarnedPending : LedgerEntryType.Earned, calc.TotalPoints,
//                     cmd.BusinessId, cmd.BranchId, "PosTransaction", sale.Id, $"Purchase {cmd.ReceiptNumber}",
//                     now.AddMonths(setting.ExpiryMonths), ct);
//                 if (pending)
//                 {
//                     _db.PendingPointReleases.Add(new PendingPointRelease
//                     {
//                         MemberId = cmd.Member.Id, PointsLedgerEntryId = entry.Id, Points = calc.TotalPoints, ReleaseAt = now.AddDays(setting.PendingDays)
//                     });
//                     await _db.SaveChangesAsync(ct);
//                 }
//                 _db.Notifications.Add(new Maskhur.Api.Modules.CardNotifications.Models.Notification
//                 {
//                     MemberId = cmd.Member.Id, Channel = NotificationChannel.InApp, Title = "Points earned",
//                     Body = pending
//                         ? $"You earned {calc.TotalPoints:N0} points on purchase {cmd.ReceiptNumber}. They become usable in {setting.PendingDays} days."
//                         : $"You earned {calc.TotalPoints:N0} points on purchase {cmd.ReceiptNumber}."
//                 });
//                 await _db.SaveChangesAsync(ct);
//             }

//             var tier = await _engine.EvaluateTierAsync(cmd.Member, ct);
//             if (tier.Upgraded) upgradedTo = tier.To.NameEn;
//             await tx.CommitAsync(ct);
//         }
//         catch (DbUpdateException)
//         {
//             // The unique index on (business, idempotency key) or (business, source, external reference) fired: a simultaneous duplicate.
//             _db.ChangeTracker.Clear();
//             var again = await FindExisting(cmd, ct);
//             if (again is not null) return await ToDtoAsync(again, null, ct);
//             throw new ConflictException("This receipt was already recorded.");
//         }

//         return await ToDtoAsync(sale, upgradedTo, ct);
//     }

//     /// <summary>Throws when a product code on the bill was already sold (and not refunded), is on the bill twice, or has a quantity above 1.</summary>
//     private async Task EnsureCodesAvailableAsync(Guid businessId, List<EarnLineInput> lines, Guid? exceptSale, CancellationToken ct)
//     {
//         var coded = lines.Where(l => !string.IsNullOrWhiteSpace(l.ProductCode)).ToList();
//         if (coded.Count == 0) return;
//         var codes = coded.Select(l => l.ProductCode!.Trim()).ToList();
//         var twice = codes.GroupBy(c => c, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
//         if (twice is not null) throw new BadRequestException($"Product {twice.Key} is on this bill more than once. Each product code is one item.");
//         var many = coded.FirstOrDefault(l => l.Quantity > 1);
//         if (many is not null) throw new BadRequestException($"Product {many.ProductCode} has quantity {many.Quantity:0.###}. Each product code is one item, so the quantity must be 1.");

//         var sold = await (from l in _db.PosTransactionLines.AsNoTracking()
//                           join t in _db.PosTransactions.AsNoTracking() on l.PosTransactionId equals t.Id
//                           where t.BusinessId == businessId && t.Status != TransactionStatus.Voided && l.RefundedAt == null
//                                 && l.ProductCode != null && codes.Contains(l.ProductCode) && (exceptSale == null || t.Id != exceptSale)
//                           select new { l.ProductCode, t.ReceiptNumber }).FirstOrDefaultAsync(ct);
//         if (sold is not null) throw new ConflictException($"Product {sold.ProductCode} is not available. It was already sold on bill {sold.ReceiptNumber}.");
//     }

//     private async Task<PosTransaction?> FindExisting(SaleCommand cmd, CancellationToken ct)
//     {
//         var byKey = await _db.PosTransactions.AsNoTracking().FirstOrDefaultAsync(t => t.BusinessId == cmd.BusinessId && t.IdempotencyKey == cmd.IdempotencyKey, ct);
//         if (byKey is not null)
//         {
//             if (byKey.MemberId != cmd.Member.Id || byKey.ReceiptNumber != cmd.ReceiptNumber)
//                 throw new ConflictException("This Idempotency-Key was already used for a different sale.");
//             return byKey;
//         }
//         if (cmd.ExternalReference is not null)
//         {
//             var byOrder = await _db.PosTransactions.AsNoTracking()
//                 .FirstOrDefaultAsync(t => t.BusinessId == cmd.BusinessId && t.Source == cmd.Source && t.ExternalReference == cmd.ExternalReference, ct);
//             if (byOrder is not null) return byOrder;
//         }
//         var receipt = await _db.PosTransactions.AsNoTracking().AnyAsync(t => t.BusinessId == cmd.BusinessId && t.ReceiptNumber == cmd.ReceiptNumber && t.Status != TransactionStatus.Voided, ct);
//         if (receipt) throw new ConflictException("This receipt number was already recorded.");
//         return null;
//     }

//     // ------------------------------------------------------------------ reading

//     // GET /api/v1/pos/transactions/{id}
//     public async Task<PosTransactionDto> GetTransaction(Guid id, CancellationToken ct)
//     {
//         var t = await _db.PosTransactions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Transaction not found.");
//         _currentUser.EnsureBusinessAccess(t.BusinessId);
//         _currentUser.EnsureBranchAccess(t.BranchId);
//         return await ToDtoAsync(t, null, ct);
//     }

//     // GET /api/v1/pos/transactions/by-receipt/{receipt}
//     public async Task<PosTransactionDto> GetByReceipt(string receipt, CancellationToken ct)
//     {
//         var r = (receipt ?? string.Empty).Trim();
//         if (r.Length == 0) throw new BadRequestException("Enter the receipt number.");
//         var q = _db.PosTransactions.AsNoTracking().Where(x => x.ReceiptNumber == r);
//         if (_currentUser.BusinessId is Guid business) q = q.Where(x => x.BusinessId == business);
//         var t = await q.OrderByDescending(x => x.CreatedAt).FirstOrDefaultAsync(ct) ?? throw new NotFoundException("No sale with this receipt number.");
//         _currentUser.EnsureBranchAccess(t.BranchId);
//         return await ToDtoAsync(t, null, ct);
//     }

//     // GET /api/v1/business/transactions
//     public async Task<PagedResult<PosTransactionDto>> ListBusinessTransactions(PagedQuery query, CancellationToken ct)
//     {
//         var q = _db.PosTransactions.AsNoTracking().AsQueryable();
//         if (_currentUser.BusinessId is Guid business) q = q.Where(t => t.BusinessId == business);
//         if (_currentUser.IsBranchRestricted)
//         {
//             var branches = _currentUser.BranchIds.ToList();
//             q = q.Where(t => branches.Contains(t.BranchId));
//         }
//         if (!string.IsNullOrWhiteSpace(query.Search))
//         {
//             var s = query.Search.Trim();
//             q = q.Where(t => t.ReceiptNumber.Contains(s));
//         }
//         var page = await q.OrderByDescending(t => t.CreatedAt).ToPagedAsync(query, ct);
//         return new PagedResult<PosTransactionDto>
//         {
//             Page = page.Page, PageSize = page.PageSize, TotalCount = page.TotalCount,
//             Items = page.Items.Select(t => Summary(t)).ToList()
//         };
//     }

//     private static PosTransactionDto Summary(PosTransaction t) => new()
//     {
//         Id = t.Id, MemberId = t.MemberId, BusinessId = t.BusinessId, BranchId = t.BranchId, GrossAmount = t.GrossAmount,
//         EligibleAmount = t.EligibleAmount, PointsAwarded = t.PointsAwarded, Status = t.Status, ReceiptNumber = t.ReceiptNumber,
//         CreatedAt = t.CreatedAt, Source = t.Source.ToString(), EarnMultiplier = t.EarnMultiplier
//     };

//     private async Task<PosTransactionDto> ToDtoAsync(PosTransaction t, string? upgradedTo, CancellationToken ct)
//     {
//         var dto = Summary(t);
//         var names = await _db.LoyaltyCategories.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.NameEn, ct);
//         var lines = await _db.PosTransactionLines.AsNoTracking().Where(l => l.PosTransactionId == t.Id).OrderBy(l => l.CreatedAt).ToListAsync(ct);
//         dto.Lines = lines.Select(l => new PosTransactionLineDto
//         {
//             Id = l.Id, Refunded = l.RefundedAt != null, ProductCode = l.ProductCode, ProductName = l.ProductName,
//             Category = l.LoyaltyCategoryId.HasValue ? names.GetValueOrDefault(l.LoyaltyCategoryId.Value) : null,
//             Quantity = l.Quantity, LineAmount = l.LineAmount, RateApplied = l.RateApplied, PointsAwarded = l.PointsAwarded
//         }).ToList();

//         var entryId = await _db.PointsLedgerEntries.AsNoTracking()
//             .Where(e => e.ReferenceType == "PosTransaction" && e.ReferenceId == t.Id).Select(e => e.Id).FirstOrDefaultAsync(ct);
//         dto.PointsArePending = entryId != Guid.Empty &&
//                                await _db.PendingPointReleases.AsNoTracking().AnyAsync(p => p.PointsLedgerEntryId == entryId && p.ReleasedAt == null, ct);
//         dto.AvailablePointsAfter = await _db.PointsWallets.AsNoTracking().Where(w => w.MemberId == t.MemberId).Select(w => w.AvailablePoints).FirstOrDefaultAsync(ct);

//         var member = await _db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == t.MemberId, ct);
//         if (member is not null) dto.TierCode = (await _engine.TierOfAsync(member, ct)).Code;
//         dto.TierUpgradedTo = upgradedTo;

//         var pv = await _db.PointSettings.AsNoTracking().Where(s => s.EffectiveFrom <= DateTime.UtcNow).OrderByDescending(s => s.EffectiveFrom).Select(s => (decimal?)s.PointValue).FirstOrDefaultAsync(ct) ?? 0m;
//         dto.PointValue = pv;
//         dto.PointsValue = Math.Round(t.PointsAwarded * pv, 3, MidpointRounding.ToZero);
//         return dto;
//     }

//     // ------------------------------------------------------------------ pending points

//     // POST /api/v1/admin/points/pending/{id}/release
//     public async Task<ReleasePendingResultDto> ReleasePending(Guid id, CancellationToken ct)
//         => new() { PointsReleased = await ReleaseOneAsync(id, ct) };

//     private async Task<long> ReleaseOneAsync(Guid id, CancellationToken ct)
//     {
//         await using var tx = await _db.Database.BeginTransactionAsync(ct);
//         var rel = await _db.PendingPointReleases.FirstOrDefaultAsync(p => p.Id == id, ct) ?? throw new NotFoundException("Pending points not found.");
//         if (rel.ReleasedAt != null) throw new ConflictException("These points were already released.");
//         var entry = await _db.PointsLedgerEntries.AsNoTracking().FirstAsync(e => e.Id == rel.PointsLedgerEntryId, ct);
//         await _ledger.PostAsync(rel.MemberId, LedgerEntryType.PendingReleased, rel.Points, entry.BusinessId, entry.BranchId,
//             "PendingRelease", rel.Id, "Points are now available", entry.ExpiresAt, ct);
//         rel.ReleasedAt = DateTime.UtcNow;
//         await _db.SaveChangesAsync(ct);
//         await tx.CommitAsync(ct);
//         return rel.Points;
//     }

//     /// <summary>Called by the background worker: releases every pending batch whose waiting period is over. Returns how many.</summary>
//     public async Task<int> ReleaseDueAsync(CancellationToken ct)
//     {
//         var due = await _db.PendingPointReleases.AsNoTracking()
//             .Where(p => p.ReleasedAt == null && p.ReleaseAt <= DateTime.UtcNow).OrderBy(p => p.ReleaseAt).Select(p => p.Id).Take(200).ToListAsync(ct);
//         var released = 0;
//         foreach (var id in due)
//         {
//             try { await ReleaseOneAsync(id, ct); released++; }
//             catch (AppException) { /* already released by someone else */ }
//             finally { _db.ChangeTracker.Clear(); }
//         }
//         return released;
//     }
// }

using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Config;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Earning.Dtos;
using Maskhur.Api.Modules.Earning.Models;
using Maskhur.Api.Modules.Loyalty.Services;
using Maskhur.Api.Modules.Members.Models;
using Maskhur.Api.Modules.Wallet.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Maskhur.Api.Modules.Earning.Services;

/// <summary>Everything the earning core needs. Built by the staff endpoint or by an Odoo / Shopify integration.</summary>
public class SaleCommand
{
    public Guid BusinessId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? StaffUserId { get; set; }
    public Guid? PosIntegrationId { get; set; }
    /// <summary>Must be loaded (tracked) from the same DbContext.</summary>
    public Member Member { get; set; } = null!;
    public decimal GrossAmount { get; set; }
    public string Currency { get; set; } = "KWD";
    public string ReceiptNumber { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;
    public DateTime TransactionTime { get; set; }
    public SaleSource Source { get; set; }
    public string? ExternalReference { get; set; }
    public List<EarnLineInput> Lines { get; set; } = new();
}

/// <summary>Business logic for Earning (Step 9). Concrete class, no interface.</summary>
public class EarningService
{
    private readonly AppDbContext _db;
    private readonly CurrentUser _currentUser;
    private readonly LoyaltyEngine _engine;
    private readonly LedgerService _ledger;
    private readonly SecuritySettings _security;

    public EarningService(AppDbContext db, CurrentUser currentUser, LoyaltyEngine engine, LedgerService ledger, IOptions<SecuritySettings> security)
    {
        _db = db;
        _currentUser = currentUser;
        _engine = engine;
        _ledger = ledger;
        _security = security.Value;
    }

    // ------------------------------------------------------------------ finding the member

    /// <summary>Finds the member from a card token, a scanned barcode, a membership number or a phone number (in that order).</summary>
    public async Task<Member> ResolveMemberAsync(MemberLookupDto r, bool consumeCardToken, CancellationToken ct)
    {
        Member? member = null;

        if (!string.IsNullOrWhiteSpace(r.CardToken))
        {
            var hash = TokenHelper.Sha256(r.CardToken.Trim());
            var token = await _db.CardTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
            if (token is null || token.ExpiresAt < DateTime.UtcNow || token.UsedAt != null)
                throw new BadRequestException("This card code has expired or was already used. Ask the member to refresh it in the app.");
            if (consumeCardToken) token.UsedAt = DateTime.UtcNow;
            member = await _db.Members.FirstOrDefaultAsync(m => m.Id == token.MemberId, ct);
        }
        else
        {
            var number = MembershipNumberHelper.FromBarcode(r.Barcode) ?? MembershipNumberHelper.FromBarcode(r.MembershipNumber);
            if (number is not null)
                member = await _db.Members.FirstOrDefaultAsync(m => m.MembershipNumber == number, ct);
            else if (!string.IsNullOrWhiteSpace(r.PhoneNumber))
            {
                var phone = PhoneHelper.Normalize(r.PhoneNumber, _security.DefaultCountryCode);
                member = await _db.Members.FirstOrDefaultAsync(m => m.PhoneNumber == phone, ct);
            }
            else if (!string.IsNullOrWhiteSpace(r.Barcode) || !string.IsNullOrWhiteSpace(r.MembershipNumber))
                throw new BadRequestException("That is not a Maskhur card number. It should look like MSK48201937.");
            else
                throw new BadRequestException("Scan the card, or enter the phone number or membership number.");
        }

        if (member is null) throw new NotFoundException("No member found.");
        if (member.Status != MemberStatus.Active) throw new BadRequestException("This membership is not active.");
        return member;
    }

    // POST /api/v1/pos/members/lookup
    public Task<MemberLookupResultDto> LookupMember(MemberLookupDto request, CancellationToken ct)
        => LookupMemberCore(_currentUser.BusinessId, request, ct);

    /// <summary>What the counter shows after scanning: name, card level, points, and whether points can be redeemed on this bill.</summary>
    public async Task<MemberLookupResultDto> LookupMemberCore(Guid? businessId, MemberLookupDto request, CancellationToken ct)
    {
        var member = await ResolveMemberAsync(request, true, ct);
        var wallet = await _db.PointsWallets.AsNoTracking().FirstOrDefaultAsync(w => w.MemberId == member.Id, ct);
        var available = wallet?.AvailablePoints ?? 0;
        var tier = await _engine.TierOfAsync(member, ct);

        var result = new MemberLookupResultDto
        {
            MemberId = member.Id, FullName = member.FullName, MembershipNumber = member.MembershipNumber,
            Barcode = MembershipNumberHelper.ToBarcode(member.MembershipNumber),
            AvailablePoints = available, PendingPoints = wallet?.PendingPoints ?? 0,
            TierCode = tier.Code, TierName = tier.NameEn, TierColor = tier.ColorHex, EarnMultiplier = tier.EarnMultiplier
        };

        try
        {
            var limits = await _engine.GetRedeemLimitsAsync(businessId, tier, available, request.BillAmount ?? 0, DateTime.UtcNow, ct);
            if (limits is null)
            {
                result.RedeemMessage = "Redeeming points is not switched on yet.";
            }
            else
            {
                result.PointValue = limits.PointValue;
                result.RedeemableValue = Math.Round(available * limits.PointValue, 3, MidpointRounding.ToZero);
                result.MinRedeemPoints = limits.MinPoints;
                result.MaxRedeemPercent = limits.MaxPercentOfBill;
                result.MaxRedeemablePoints = limits.MaxPoints;
                result.MaxDiscountAmount = limits.MaxDiscount;
                result.CanRedeem = available >= limits.MinPoints && limits.MaxPoints >= limits.MinPoints && limits.MaxPoints > 0;
                if (available < limits.MinPoints) result.RedeemMessage = $"Needs at least {limits.MinPoints:N0} points to redeem.";
                else if (!result.CanRedeem) result.RedeemMessage = "This bill is too small to use the minimum number of points.";
            }
        }
        catch (BadRequestException e)
        {
            result.RedeemMessage = e.Message;
        }

        await _db.SaveChangesAsync(ct);   // stores that a QR code token was used
        return result;
    }

    // ------------------------------------------------------------------ recording a sale

    // POST /api/v1/pos/transactions
    public async Task<PosTransactionDto> SubmitTransaction(SubmitSaleDto request, string idempotencyKey, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("The Idempotency-Key header is required.");
        var branch = await _db.Branches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == request.BranchId, ct)
                     ?? throw new NotFoundException("Branch not found.");
        _currentUser.EnsureBusinessAccess(branch.BusinessId);
        _currentUser.EnsureBranchAccess(branch.Id);

        var member = await _db.Members.FirstOrDefaultAsync(m => m.Id == request.MemberId, ct) ?? throw new NotFoundException("Member not found.");

        var lines = new List<EarnLineInput>();
        if (request.Lines is { Count: > 0 })
        {
            foreach (var l in request.Lines)
                lines.Add(new EarnLineInput { ProductCode = l.ProductCode, Name = l.Name, Quantity = l.Quantity <= 0 ? 1 : l.Quantity, LineAmount = l.LineAmount, CategoryHint = l.Category });
        }
        else
        {
            if (request.EligibleAmount <= 0) throw new BadRequestException("Add the products on the bill, or the qualifying amount.");
            lines.Add(new EarnLineInput { Name = "Bill", LineAmount = request.EligibleAmount, CategoryHint = request.Category });
        }

        return await RecordSaleAsync(new SaleCommand
        {
            BusinessId = branch.BusinessId, BranchId = branch.Id, StaffUserId = _currentUser.UserIdOrNull, Member = member,
            GrossAmount = request.GrossAmount, Currency = string.IsNullOrWhiteSpace(request.Currency) ? "KWD" : request.Currency.Trim().ToUpperInvariant(),
            ReceiptNumber = request.ReceiptNumber.Trim(), IdempotencyKey = idempotencyKey.Trim(),
            TransactionTime = request.TransactionTime, Source = SaleSource.Manual, Lines = lines
        }, ct);
    }

    /// <summary>
    /// The one place a sale becomes points. Matches each line to a category, applies the category rule and the member's level
    /// multiplier, writes the transaction, credits the wallet (pending or available), then moves the member up a level if the
    /// sale made them qualify. All of it succeeds or none of it does.
    /// </summary>
    public async Task<PosTransactionDto> RecordSaleAsync(SaleCommand cmd, CancellationToken ct)
    {
        if (cmd.Lines.Count == 0) throw new BadRequestException("The sale has no lines.");
        if (cmd.GrossAmount <= 0) throw new BadRequestException("The bill total must be greater than zero.");
        if (!string.Equals(cmd.Currency, "KWD", StringComparison.OrdinalIgnoreCase)) throw new BadRequestException("Only sales in KWD earn points.");
        if (cmd.Lines.Sum(l => l.LineAmount) > cmd.GrossAmount + 0.001m) throw new BadRequestException("The lines add up to more than the bill total.");
        if (string.IsNullOrWhiteSpace(cmd.ReceiptNumber)) throw new BadRequestException("The receipt number is required.");
        if (cmd.Member.Status != MemberStatus.Active) throw new BadRequestException("This membership is not active.");

        var business = await _db.Businesses.AsNoTracking().FirstOrDefaultAsync(b => b.Id == cmd.BusinessId, ct) ?? throw new NotFoundException("Business not found.");
        if (!business.IsActive) throw new BadRequestException("This business is switched off.");

        // A retry of the same request, or the same Odoo / Shopify order delivered twice, returns the original result.
        var existing = await FindExisting(cmd, ct);
        if (existing is not null) return await ToDtoAsync(existing, null, ct);

        // Every product code is one item: once it is sold it cannot be sold again until that sale is refunded.
        if (cmd.Source == SaleSource.Manual) await EnsureCodesAvailableAsync(cmd.BusinessId, cmd.Lines, null, ct);

        var now = DateTime.UtcNow;
        var at = cmd.TransactionTime == default ? now : cmd.TransactionTime.ToUniversalTime();
        var setting = await _engine.RequirePointSettingAsync(now, ct);
        var calc = await _engine.CalculateAsync(cmd.BusinessId, cmd.Member, cmd.Lines, at, ct);

        var sale = new PosTransaction
        {
            MemberId = cmd.Member.Id, BusinessId = cmd.BusinessId, BranchId = cmd.BranchId, StaffUserId = cmd.StaffUserId,
            PosIntegrationId = cmd.PosIntegrationId, GrossAmount = cmd.GrossAmount, EligibleAmount = calc.EligibleAmount,
            Currency = "KWD", PointsAwarded = calc.TotalPoints, Status = TransactionStatus.Completed, ReceiptNumber = cmd.ReceiptNumber,
            IdempotencyKey = cmd.IdempotencyKey, TransactionTime = at, Source = cmd.Source, ExternalReference = cmd.ExternalReference,
            EarnMultiplier = calc.Multiplier
        };

        string? upgradedTo = null;
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            _db.PosTransactions.Add(sale);
            foreach (var l in calc.Lines)
                _db.PosTransactionLines.Add(new PosTransactionLine
                {
                    PosTransactionId = sale.Id, ProductCode = l.ProductCode, ProductName = l.Name, LoyaltyCategoryId = l.LoyaltyCategoryId,
                    Quantity = l.Quantity, LineAmount = l.LineAmount, RateApplied = l.Rate, PointsAwarded = l.Points
                });
            await _db.SaveChangesAsync(ct);
            // Second check inside the transaction: if another cashier sold the same code a moment ago, this sale is cancelled.
            if (cmd.Source == SaleSource.Manual)
            {
                await EnsureCodesAvailableAsync(cmd.BusinessId, cmd.Lines, sale.Id, ct);
                await LowerStockAsync(cmd.BusinessId, cmd.Lines, ct);
            }

            if (calc.TotalPoints > 0)
            {
                var pending = setting.PendingDays > 0;
                var entry = await _ledger.PostAsync(cmd.Member.Id, pending ? LedgerEntryType.EarnedPending : LedgerEntryType.Earned, calc.TotalPoints,
                    cmd.BusinessId, cmd.BranchId, "PosTransaction", sale.Id, $"Purchase {cmd.ReceiptNumber}",
                    now.AddMonths(setting.ExpiryMonths), ct);
                if (pending)
                {
                    _db.PendingPointReleases.Add(new PendingPointRelease
                    {
                        MemberId = cmd.Member.Id, PointsLedgerEntryId = entry.Id, Points = calc.TotalPoints, ReleaseAt = now.AddDays(setting.PendingDays)
                    });
                    await _db.SaveChangesAsync(ct);
                }
                _db.Notifications.Add(new Maskhur.Api.Modules.CardNotifications.Models.Notification
                {
                    MemberId = cmd.Member.Id, Channel = NotificationChannel.InApp, Title = "Points earned",
                    Body = pending
                        ? $"You earned {calc.TotalPoints:N0} points on purchase {cmd.ReceiptNumber}. They become usable in {setting.PendingDays} days."
                        : $"You earned {calc.TotalPoints:N0} points on purchase {cmd.ReceiptNumber}."
                });
                await _db.SaveChangesAsync(ct);
            }

            var tier = await _engine.EvaluateTierAsync(cmd.Member, ct);
            if (tier.Upgraded) upgradedTo = tier.To.NameEn;
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            // The unique index on (business, idempotency key) or (business, source, external reference) fired: a simultaneous duplicate.
            _db.ChangeTracker.Clear();
            var again = await FindExisting(cmd, ct);
            if (again is not null) return await ToDtoAsync(again, null, ct);
            throw new ConflictException("This receipt was already recorded.");
        }

        return await ToDtoAsync(sale, upgradedTo, ct);
    }

    /// <summary>Throws when a product code on the bill was already sold (and not refunded), is on the bill twice, or has a quantity above 1.</summary>
    private async Task EnsureCodesAvailableAsync(Guid businessId, List<EarnLineInput> lines, Guid? exceptSale, CancellationToken ct)
    {
        var codedAll = lines.Where(l => !string.IsNullOrWhiteSpace(l.ProductCode)).ToList();
        if (codedAll.Count == 0) return;

        // Products with a stock count (imported from Shopify / Odoo) can be sold in any quantity while pieces remain.
        var allCodes = codedAll.Select(l => l.ProductCode!.Trim()).ToList();
        var stocked = await _db.LoyaltyProducts.AsNoTracking()
            .Where(p => p.StockQuantity != null && (p.BusinessId == null || p.BusinessId == businessId) && allCodes.Contains(p.ProductCode))
            .Select(p => new { p.ProductCode, Stock = p.StockQuantity!.Value }).ToListAsync(ct);
        var stockOf = stocked.GroupBy(s => s.ProductCode, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First().Stock, StringComparer.OrdinalIgnoreCase);
        if (exceptSale == null)   // the second check (inside the transaction) must not count this sale's own pieces
            foreach (var g in codedAll.Where(l => stockOf.ContainsKey(l.ProductCode!.Trim())).GroupBy(l => l.ProductCode!.Trim(), StringComparer.OrdinalIgnoreCase))
            {
                var left = stockOf[g.Key];
                if (g.Sum(x => x.Quantity) > left)
                    throw new ConflictException(left <= 0 ? $"Product {g.Key} is sold out." : $"Only {left} of product {g.Key} left in stock.");
            }

        var coded = codedAll.Where(l => !stockOf.ContainsKey(l.ProductCode!.Trim())).ToList();
        if (coded.Count == 0) return;
        var codes = coded.Select(l => l.ProductCode!.Trim()).ToList();
        var twice = codes.GroupBy(c => c, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (twice is not null) throw new BadRequestException($"Product {twice.Key} is on this bill more than once. Each product code is one item.");
        var many = coded.FirstOrDefault(l => l.Quantity > 1);
        if (many is not null) throw new BadRequestException($"Product {many.ProductCode} has quantity {many.Quantity:0.###}. Each product code is one item, so the quantity must be 1.");

        var sold = await (from l in _db.PosTransactionLines.AsNoTracking()
                          join t in _db.PosTransactions.AsNoTracking() on l.PosTransactionId equals t.Id
                          where t.BusinessId == businessId && t.Status != TransactionStatus.Voided && l.RefundedAt == null
                                && l.ProductCode != null && codes.Contains(l.ProductCode) && (exceptSale == null || t.Id != exceptSale)
                          select new { l.ProductCode, t.ReceiptNumber }).FirstOrDefaultAsync(ct);
        if (sold is not null) throw new ConflictException($"Product {sold.ProductCode} is not available. It was already sold on bill {sold.ReceiptNumber}.");
    }

    /// <summary>Takes the sold pieces off the stock count of products that have one. Only for sales typed in by hand (the test POS); Shopify orders lower it through their own webhook.</summary>
    private async Task LowerStockAsync(Guid businessId, List<EarnLineInput> lines, CancellationToken ct)
    {
        var qty = lines.Where(l => !string.IsNullOrWhiteSpace(l.ProductCode))
            .GroupBy(l => l.ProductCode!.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => (int)Math.Ceiling(g.Sum(x => x.Quantity)), StringComparer.OrdinalIgnoreCase);
        if (qty.Count == 0) return;
        var codes = qty.Keys.ToList();
        var products = await _db.LoyaltyProducts
            .Where(p => p.StockQuantity != null && (p.BusinessId == null || p.BusinessId == businessId) && codes.Contains(p.ProductCode)).ToListAsync(ct);
        foreach (var p in products) p.StockQuantity = Math.Max(0, p.StockQuantity!.Value - qty[p.ProductCode]);
        if (products.Count > 0) await _db.SaveChangesAsync(ct);
    }

    private async Task<PosTransaction?> FindExisting(SaleCommand cmd, CancellationToken ct)
    {
        var byKey = await _db.PosTransactions.AsNoTracking().FirstOrDefaultAsync(t => t.BusinessId == cmd.BusinessId && t.IdempotencyKey == cmd.IdempotencyKey, ct);
        if (byKey is not null)
        {
            if (byKey.MemberId != cmd.Member.Id || byKey.ReceiptNumber != cmd.ReceiptNumber)
                throw new ConflictException("This Idempotency-Key was already used for a different sale.");
            return byKey;
        }
        if (cmd.ExternalReference is not null)
        {
            var byOrder = await _db.PosTransactions.AsNoTracking()
                .FirstOrDefaultAsync(t => t.BusinessId == cmd.BusinessId && t.Source == cmd.Source && t.ExternalReference == cmd.ExternalReference, ct);
            if (byOrder is not null) return byOrder;
        }
        var receipt = await _db.PosTransactions.AsNoTracking().AnyAsync(t => t.BusinessId == cmd.BusinessId && t.ReceiptNumber == cmd.ReceiptNumber && t.Status != TransactionStatus.Voided, ct);
        if (receipt) throw new ConflictException("This receipt number was already recorded.");
        return null;
    }

    // ------------------------------------------------------------------ reading

    // GET /api/v1/pos/transactions/{id}
    public async Task<PosTransactionDto> GetTransaction(Guid id, CancellationToken ct)
    {
        var t = await _db.PosTransactions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Transaction not found.");
        _currentUser.EnsureBusinessAccess(t.BusinessId);
        _currentUser.EnsureBranchAccess(t.BranchId);
        return await ToDtoAsync(t, null, ct);
    }

    // GET /api/v1/pos/transactions/by-receipt/{receipt}
    public async Task<PosTransactionDto> GetByReceipt(string receipt, CancellationToken ct)
    {
        var r = (receipt ?? string.Empty).Trim();
        if (r.Length == 0) throw new BadRequestException("Enter the receipt number.");
        var q = _db.PosTransactions.AsNoTracking().Where(x => x.ReceiptNumber == r);
        if (_currentUser.BusinessId is Guid business) q = q.Where(x => x.BusinessId == business);
        var t = await q.OrderByDescending(x => x.CreatedAt).FirstOrDefaultAsync(ct) ?? throw new NotFoundException("No sale with this receipt number.");
        _currentUser.EnsureBranchAccess(t.BranchId);
        return await ToDtoAsync(t, null, ct);
    }

    // GET /api/v1/business/transactions
    public async Task<PagedResult<PosTransactionDto>> ListBusinessTransactions(PagedQuery query, CancellationToken ct)
    {
        var q = _db.PosTransactions.AsNoTracking().AsQueryable();
        if (_currentUser.BusinessId is Guid business) q = q.Where(t => t.BusinessId == business);
        if (_currentUser.IsBranchRestricted)
        {
            var branches = _currentUser.BranchIds.ToList();
            q = q.Where(t => branches.Contains(t.BranchId));
        }
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(t => t.ReceiptNumber.Contains(s));
        }
        var page = await q.OrderByDescending(t => t.CreatedAt).ToPagedAsync(query, ct);
        return new PagedResult<PosTransactionDto>
        {
            Page = page.Page, PageSize = page.PageSize, TotalCount = page.TotalCount,
            Items = page.Items.Select(t => Summary(t)).ToList()
        };
    }

    private static PosTransactionDto Summary(PosTransaction t) => new()
    {
        Id = t.Id, MemberId = t.MemberId, BusinessId = t.BusinessId, BranchId = t.BranchId, GrossAmount = t.GrossAmount,
        EligibleAmount = t.EligibleAmount, PointsAwarded = t.PointsAwarded, Status = t.Status, ReceiptNumber = t.ReceiptNumber,
        CreatedAt = t.CreatedAt, Source = t.Source.ToString(), EarnMultiplier = t.EarnMultiplier
    };

    private async Task<PosTransactionDto> ToDtoAsync(PosTransaction t, string? upgradedTo, CancellationToken ct)
    {
        var dto = Summary(t);
        var names = await _db.LoyaltyCategories.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.NameEn, ct);
        var lines = await _db.PosTransactionLines.AsNoTracking().Where(l => l.PosTransactionId == t.Id).OrderBy(l => l.CreatedAt).ToListAsync(ct);
        dto.Lines = lines.Select(l => new PosTransactionLineDto
        {
            Id = l.Id, Refunded = l.RefundedAt != null, ProductCode = l.ProductCode, ProductName = l.ProductName,
            Category = l.LoyaltyCategoryId.HasValue ? names.GetValueOrDefault(l.LoyaltyCategoryId.Value) : null,
            Quantity = l.Quantity, LineAmount = l.LineAmount, RateApplied = l.RateApplied, PointsAwarded = l.PointsAwarded
        }).ToList();

        var entryId = await _db.PointsLedgerEntries.AsNoTracking()
            .Where(e => e.ReferenceType == "PosTransaction" && e.ReferenceId == t.Id).Select(e => e.Id).FirstOrDefaultAsync(ct);
        dto.PointsArePending = entryId != Guid.Empty &&
                               await _db.PendingPointReleases.AsNoTracking().AnyAsync(p => p.PointsLedgerEntryId == entryId && p.ReleasedAt == null, ct);
        dto.AvailablePointsAfter = await _db.PointsWallets.AsNoTracking().Where(w => w.MemberId == t.MemberId).Select(w => w.AvailablePoints).FirstOrDefaultAsync(ct);

        var member = await _db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == t.MemberId, ct);
        if (member is not null) dto.TierCode = (await _engine.TierOfAsync(member, ct)).Code;
        dto.TierUpgradedTo = upgradedTo;

        var pv = await _db.PointSettings.AsNoTracking().Where(s => s.EffectiveFrom <= DateTime.UtcNow).OrderByDescending(s => s.EffectiveFrom).Select(s => (decimal?)s.PointValue).FirstOrDefaultAsync(ct) ?? 0m;
        dto.PointValue = pv;
        dto.PointsValue = Math.Round(t.PointsAwarded * pv, 3, MidpointRounding.ToZero);
        return dto;
    }

    // ------------------------------------------------------------------ pending points

    // POST /api/v1/admin/points/pending/{id}/release
    public async Task<ReleasePendingResultDto> ReleasePending(Guid id, CancellationToken ct)
        => new() { PointsReleased = await ReleaseOneAsync(id, ct) };

    private async Task<long> ReleaseOneAsync(Guid id, CancellationToken ct)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var rel = await _db.PendingPointReleases.FirstOrDefaultAsync(p => p.Id == id, ct) ?? throw new NotFoundException("Pending points not found.");
        if (rel.ReleasedAt != null) throw new ConflictException("These points were already released.");
        var entry = await _db.PointsLedgerEntries.AsNoTracking().FirstAsync(e => e.Id == rel.PointsLedgerEntryId, ct);
        await _ledger.PostAsync(rel.MemberId, LedgerEntryType.PendingReleased, rel.Points, entry.BusinessId, entry.BranchId,
            "PendingRelease", rel.Id, "Points are now available", entry.ExpiresAt, ct);
        rel.ReleasedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return rel.Points;
    }

    /// <summary>Called by the background worker: releases every pending batch whose waiting period is over. Returns how many.</summary>
    public async Task<int> ReleaseDueAsync(CancellationToken ct)
    {
        var due = await _db.PendingPointReleases.AsNoTracking()
            .Where(p => p.ReleasedAt == null && p.ReleaseAt <= DateTime.UtcNow).OrderBy(p => p.ReleaseAt).Select(p => p.Id).Take(200).ToListAsync(ct);
        var released = 0;
        foreach (var id in due)
        {
            try { await ReleaseOneAsync(id, ct); released++; }
            catch (AppException) { /* already released by someone else */ }
            finally { _db.ChangeTracker.Clear(); }
        }
        return released;
    }
}
