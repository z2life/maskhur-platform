// // using Maskhur.Api.Authorization;
// // using Maskhur.Api.Common;
// // using Maskhur.Api.Data;
// // using Maskhur.Api.Helpers;
// // using Maskhur.Api.Modules.Audit.Services;
// // using Maskhur.Api.Modules.CardNotifications.Models;
// // using Maskhur.Api.Modules.Earning.Models;
// // using Maskhur.Api.Modules.Refunds.Dtos;
// // using Maskhur.Api.Modules.Refunds.Models;
// // using Maskhur.Api.Modules.Wallet.Services;
// // using Microsoft.EntityFrameworkCore;

// // namespace Maskhur.Api.Modules.Refunds.Services;

// // /// <summary>
// // /// Refunds take back the points the sale earned, in proportion to the amount refunded: first the part still pending, then
// // /// available points. Points the member has already spent cannot be taken back; the response says how many were not recovered.
// // /// A refund lowers the spend that counts toward a card level, but a level that was reached is never taken away.
// // /// Manual point adjustments need a second person to approve.
// // /// </summary>
// // public class RefundsService
// // {
// //     private readonly AppDbContext _db;
// //     private readonly CurrentUser _currentUser;
// //     private readonly LedgerService _ledger;
// //     private readonly AuditService _audit;

// //     public RefundsService(AppDbContext db, CurrentUser currentUser, LedgerService ledger, AuditService audit)
// //     {
// //         _db = db;
// //         _currentUser = currentUser;
// //         _ledger = ledger;
// //         _audit = audit;
// //     }

// //     private static RefundDto ToDto(Refund r, long notRecovered = 0) => new()
// //     {
// //         Id = r.Id, PosTransactionId = r.PosTransactionId, Type = r.Type, Amount = r.Amount, PointsReversed = r.PointsReversed,
// //         PointsNotRecovered = notRecovered, Reason = r.Reason, CreatedAt = r.CreatedAt
// //     };

// //     // POST /api/v1/pos/transactions/{id}/refund
// //     public async Task<RefundDto> RefundTransaction(Guid id, RefundRequestDto request, string idempotencyKey, CancellationToken ct)
// //     {
// //         if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("The Idempotency-Key header is required.");
// //         var key = idempotencyKey.Trim();
// //         var staffId = _currentUser.UserIdOrNull ?? throw new UnauthorizedException();

// //         var sale = await _db.PosTransactions.FirstOrDefaultAsync(t => t.Id == id, ct) ?? throw new NotFoundException("Transaction not found.");
// //         _currentUser.EnsureBusinessAccess(sale.BusinessId);
// //         _currentUser.EnsureBranchAccess(sale.BranchId);

// //         // A retry with the same key returns the first result instead of refunding twice.
// //         var done = await _db.Refunds.AsNoTracking().FirstOrDefaultAsync(r => r.PosTransactionId == id && r.IdempotencyKey == key, ct);
// //         if (done is not null) return ToDto(done);
// //         if (await _db.Refunds.AnyAsync(r => r.IdempotencyKey == key, ct)) throw new ConflictException("This Idempotency-Key was already used for a different refund.");

// //         if (sale.Status is not (TransactionStatus.Completed or TransactionStatus.PartiallyRefunded))
// //             throw new ConflictException(sale.Status == TransactionStatus.Refunded ? "This sale was already fully refunded." : "This sale cannot be refunded.");
// //         var reason = request.Reason.Trim();
// //         if (reason.Length == 0) throw new BadRequestException("A reason is required.");

// //         var previous = await _db.Refunds.AsNoTracking().Where(r => r.PosTransactionId == id).ToListAsync(ct);
// //         var refundedBefore = previous.Sum(r => r.Amount);
// //         var reversedBefore = previous.Sum(r => r.PointsReversed);
// //         var refundable = sale.GrossAmount - refundedBefore;
// //         if (refundable <= 0) throw new ConflictException("This sale was already fully refunded.");

// //         List<PosTransactionLine>? chosen = null;
// //         if (request.LineIds is { Count: > 0 })
// //         {
// //             var ids = request.LineIds.Distinct().ToList();
// //             chosen = await _db.PosTransactionLines.Where(l => l.PosTransactionId == id && ids.Contains(l.Id)).ToListAsync(ct);
// //             if (chosen.Count != ids.Count) throw new BadRequestException("One of the selected products is not on this sale.");
// //             if (chosen.Any(l => l.RefundedAt != null)) throw new ConflictException("A selected product was already refunded.");
// //         }

// //         decimal amount;
// //         if (chosen is not null)
// //         {
// //             request.Type = RefundType.Partial;
// //             amount = Math.Min(refundable, decimal.Round(chosen.Sum(l => l.LineAmount), 3));
// //         }
// //         else if (request.Type == RefundType.Full) amount = refundable;
// //         else
// //         {
// //             if (request.Amount is null || request.Amount <= 0) throw new BadRequestException("Enter the amount to refund.");
// //             amount = decimal.Round(request.Amount.Value, 3);
// //             if (amount > refundable) throw new BadRequestException($"At most {refundable:0.###} can still be refunded on this sale.");
// //         }
// //         var refundedAfter = refundedBefore + amount;
// //         var chosenIds = chosen?.Select(l => l.Id).ToList() ?? new List<Guid>();
// //         var fullyRefunded = refundedAfter >= sale.GrossAmount
// //             || (chosen is not null && !await _db.PosTransactionLines.AnyAsync(l => l.PosTransactionId == id && l.RefundedAt == null && !chosenIds.Contains(l.Id), ct));
// //         var targetReversed = fullyRefunded || sale.GrossAmount <= 0
// //             ? sale.PointsAwarded
// //             : (long)Math.Floor(sale.PointsAwarded * (double)(refundedAfter / sale.GrossAmount));
// //         var toReverse = chosen is not null ? chosen.Sum(l => l.PointsAwarded) : Math.Max(0L, targetReversed - reversedBefore);

// //         await using var tx = await _db.Database.BeginTransactionAsync(ct);
// //         long reversed = 0;
// //         if (toReverse > 0)
// //         {
// //             // 1) points still pending for this sale
// //             var entry = await _db.PointsLedgerEntries.AsNoTracking()
// //                 .Where(e => e.ReferenceType == "PosTransaction" && e.ReferenceId == sale.Id && (e.EntryType == LedgerEntryType.Earned || e.EntryType == LedgerEntryType.EarnedPending))
// //                 .FirstOrDefaultAsync(ct);
// //             if (entry is not null && entry.EntryType == LedgerEntryType.EarnedPending)
// //             {
// //                 var rel = await _db.PendingPointReleases.FirstOrDefaultAsync(p => p.PointsLedgerEntryId == entry.Id && p.ReleasedAt == null, ct);
// //                 if (rel is not null && rel.Points > 0)
// //                 {
// //                     var take = Math.Min(toReverse, rel.Points);
// //                     await _ledger.PostAsync(sale.MemberId, LedgerEntryType.PendingReversed, take, sale.BusinessId, sale.BranchId, "Refund", sale.Id,
// //                         $"Refund on purchase {sale.ReceiptNumber}", null, ct);
// //                     rel.Points -= take;
// //                     if (rel.Points == 0) rel.ReleasedAt = DateTime.UtcNow;
// //                     await _db.SaveChangesAsync(ct);
// //                     reversed += take;
// //                 }
// //             }
// //             // 2) then points that are already available
// //             var left = toReverse - reversed;
// //             if (left > 0)
// //             {
// //                 var wallet = await _db.PointsWallets.AsNoTracking().FirstOrDefaultAsync(w => w.MemberId == sale.MemberId, ct);
// //                 var take = Math.Min(left, wallet?.AvailablePoints ?? 0);
// //                 if (take > 0)
// //                 {
// //                     await _ledger.PostAsync(sale.MemberId, LedgerEntryType.EarnReversed, take, sale.BusinessId, sale.BranchId, "Refund", sale.Id,
// //                         $"Refund on purchase {sale.ReceiptNumber}", null, ct);
// //                     reversed += take;
// //                 }
// //             }
// //         }
// //         var notRecovered = toReverse - reversed;

// //         var refund = new Refund
// //         {
// //             PosTransactionId = sale.Id, StaffUserId = staffId, Type = request.Type, Amount = amount, PointsReversed = reversed,
// //             Reason = reason, IdempotencyKey = key
// //         };
// //         _db.Refunds.Add(refund);
// //         var refundedLines = chosen ?? (fullyRefunded ? await _db.PosTransactionLines.Where(l => l.PosTransactionId == id && l.RefundedAt == null).ToListAsync(ct) : new List<PosTransactionLine>());
// //         foreach (var l in refundedLines) l.RefundedAt = DateTime.UtcNow;
// //         var productNames = string.Join(", ", (chosen ?? new List<PosTransactionLine>()).Select(l => l.ProductName ?? l.ProductCode).Where(n => !string.IsNullOrWhiteSpace(n)).Take(3));
// //         sale.Status = fullyRefunded ? TransactionStatus.Refunded : TransactionStatus.PartiallyRefunded;
// //         sale.UpdatedAt = DateTime.UtcNow;
// //         _db.Notifications.Add(new Notification
// //         {
// //             MemberId = sale.MemberId, Channel = NotificationChannel.InApp, Title = "Refund recorded",
// //             Body = (productNames.Length > 0 ? $"Returned: {productNames}. " : "") + (reversed > 0 ? $"A refund of KWD {amount:0.###} was recorded and {reversed:N0} points were taken back." : $"A refund of KWD {amount:0.###} was recorded.")
// //         });
// //         await _db.SaveChangesAsync(ct);
// //         await tx.CommitAsync(ct);
// //         await _audit.LogAsync("refund.create", nameof(Refund), refund.Id, null,
// //             new { sale.Id, sale.ReceiptNumber, amount, reversed, notRecovered, request.Type, reason }, ct);
// //         var dto = ToDto(refund, notRecovered);
// //         dto.ProductsRefunded = refundedLines.Count;
// //         return dto;
// //     }

// //     // GET /api/v1/pos/refunds/{id}
// //     public async Task<RefundDto> GetRefund(Guid id, CancellationToken ct)
// //     {
// //         var r = await _db.Refunds.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Refund not found.");
// //         var sale = await _db.PosTransactions.AsNoTracking().FirstOrDefaultAsync(t => t.Id == r.PosTransactionId, ct) ?? throw new NotFoundException("Refund not found.");
// //         _currentUser.EnsureBusinessAccess(sale.BusinessId);
// //         _currentUser.EnsureBranchAccess(sale.BranchId);
// //         return ToDto(r);
// //     }

// //     // ---------------------------------------------------------------- manual point adjustments (two-person control)

// //     private static PointAdjustmentDto ToDto(PointAdjustment a) => new()
// //     {
// //         Id = a.Id, MemberId = a.MemberId, Points = a.Points, Reason = a.Reason, Status = a.Status,
// //         RequestedBy = a.RequestedBy, ReviewedBy = a.ReviewedBy, CreatedAt = a.CreatedAt
// //     };

// //     // POST /api/v1/admin/points/adjustments  (positive = add, negative = remove)
// //     public async Task<PointAdjustmentDto> SubmitAdjustment(PointAdjustmentRequestDto request, CancellationToken ct)
// //     {
// //         if (request.Points == 0) throw new BadRequestException("Points cannot be zero.");
// //         if (Math.Abs(request.Points) > 1_000_000) throw new BadRequestException("That is too many points for one adjustment.");
// //         if (!await _db.Members.AnyAsync(m => m.Id == request.MemberId, ct)) throw new BadRequestException("Member not found.");
// //         var reason = request.Reason.Trim();
// //         if (reason.Length < 5) throw new BadRequestException("Please explain the reason (at least 5 characters).");
// //         var a = new PointAdjustment { MemberId = request.MemberId, Points = request.Points, Reason = reason, Status = AdjustmentStatus.Pending, RequestedBy = _currentUser.UserId };
// //         _db.PointAdjustments.Add(a);
// //         await _db.SaveChangesAsync(ct);
// //         await _audit.LogAsync("points.adjustment.submit", nameof(PointAdjustment), a.Id, null, ToDto(a), ct);
// //         return ToDto(a);
// //     }

// //     // GET /api/v1/admin/points/adjustments
// //     public Task<PagedResult<PointAdjustmentDto>> ListAdjustments(PagedQuery query, CancellationToken ct) =>
// //         _db.PointAdjustments.AsNoTracking().OrderBy(a => a.Status).ThenByDescending(a => a.CreatedAt)
// //             .Select(a => new PointAdjustmentDto
// //             {
// //                 Id = a.Id, MemberId = a.MemberId, Points = a.Points, Reason = a.Reason, Status = a.Status,
// //                 RequestedBy = a.RequestedBy, ReviewedBy = a.ReviewedBy, CreatedAt = a.CreatedAt
// //             }).ToPagedAsync(query, ct);

// //     private async Task<PointAdjustment> LoadPending(Guid id, CancellationToken ct)
// //     {
// //         var a = await _db.PointAdjustments.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Adjustment not found.");
// //         if (a.Status != AdjustmentStatus.Pending) throw new ConflictException("This adjustment was already reviewed.");
// //         if (a.RequestedBy == _currentUser.UserIdOrNull) throw new ForbiddenException("A second person must review an adjustment you requested.");
// //         return a;
// //     }

// //     // POST /api/v1/admin/points/adjustments/{id}/approve
// //     public async Task<PointAdjustmentDto> ApproveAdjustment(Guid id, ReviewAdjustmentDto request, CancellationToken ct)
// //     {
// //         var a = await LoadPending(id, ct);
// //         await using var tx = await _db.Database.BeginTransactionAsync(ct);
// //         var credit = a.Points > 0;
// //         try
// //         {
// //             await _ledger.PostAsync(a.MemberId, credit ? LedgerEntryType.AdjustmentCredit : LedgerEntryType.AdjustmentDebit, Math.Abs(a.Points),
// //                 referenceType: "PointAdjustment", referenceId: a.Id, description: a.Reason, ct: ct);
// //         }
// //         catch (BadRequestException e) when (!credit) { throw new BadRequestException($"The member does not have enough available points. {e.Message}"); }
// //         a.Status = AdjustmentStatus.Approved; a.ReviewedBy = _currentUser.UserIdOrNull; a.ReviewedAt = DateTime.UtcNow; a.ReviewComment = request.Comment?.Trim(); a.UpdatedAt = DateTime.UtcNow;
// //         _db.Notifications.Add(new Notification
// //         {
// //             MemberId = a.MemberId, Channel = NotificationChannel.InApp, Title = credit ? "Points added" : "Points adjusted",
// //             Body = credit ? $"{a.Points:N0} points were added to your wallet." : $"{Math.Abs(a.Points):N0} points were removed from your wallet."
// //         });
// //         await _db.SaveChangesAsync(ct);
// //         await tx.CommitAsync(ct);
// //         await _audit.LogAsync("points.adjustment.approve", nameof(PointAdjustment), a.Id, new { Status = AdjustmentStatus.Pending }, ToDto(a), ct);
// //         return ToDto(a);
// //     }

// //     // POST /api/v1/admin/points/adjustments/{id}/reject
// //     public async Task<PointAdjustmentDto> RejectAdjustment(Guid id, ReviewAdjustmentDto request, CancellationToken ct)
// //     {
// //         var a = await LoadPending(id, ct);
// //         if (string.IsNullOrWhiteSpace(request.Comment)) throw new BadRequestException("Please give a reason for rejecting.");
// //         a.Status = AdjustmentStatus.Rejected; a.ReviewedBy = _currentUser.UserIdOrNull; a.ReviewedAt = DateTime.UtcNow; a.ReviewComment = request.Comment.Trim(); a.UpdatedAt = DateTime.UtcNow;
// //         await _db.SaveChangesAsync(ct);
// //         await _audit.LogAsync("points.adjustment.reject", nameof(PointAdjustment), a.Id, new { Status = AdjustmentStatus.Pending }, ToDto(a), ct);
// //         return ToDto(a);
// //     }
// // }
// using Maskhur.Api.Authorization;
// using Maskhur.Api.Common;
// using Maskhur.Api.Data;
// using Maskhur.Api.Helpers;
// using Maskhur.Api.Modules.Audit.Services;
// using Maskhur.Api.Modules.CardNotifications.Models;
// using Maskhur.Api.Modules.Earning.Models;
// using Maskhur.Api.Modules.Refunds.Dtos;
// using Maskhur.Api.Modules.Refunds.Models;
// using Maskhur.Api.Modules.Wallet.Services;
// using Microsoft.EntityFrameworkCore;

// namespace Maskhur.Api.Modules.Refunds.Services;

// /// <summary>
// /// Refunds take back the points the sale earned, in proportion to the amount refunded: first the part still pending, then
// /// available points. Points the member has already spent cannot be taken back; the response says how many were not recovered.
// /// A refund lowers the spend that counts toward a card level, but a level that was reached is never taken away.
// /// Manual point adjustments need a second person to approve.
// /// </summary>
// public class RefundsService
// {
//     private readonly AppDbContext _db;
//     private readonly CurrentUser _currentUser;
//     private readonly LedgerService _ledger;
//     private readonly AuditService _audit;

//     public RefundsService(AppDbContext db, CurrentUser currentUser, LedgerService ledger, AuditService audit)
//     {
//         _db = db;
//         _currentUser = currentUser;
//         _ledger = ledger;
//         _audit = audit;
//     }

//     private static RefundDto ToDto(Refund r, long notRecovered = 0) => new()
//     {
//         Id = r.Id, PosTransactionId = r.PosTransactionId, Type = r.Type, Amount = r.Amount, PointsReversed = r.PointsReversed,
//         PointsNotRecovered = notRecovered, Reason = r.Reason, CreatedAt = r.CreatedAt
//     };

//     // POST /api/v1/pos/transactions/{id}/refund
//     public async Task<RefundDto> RefundTransaction(Guid id, RefundRequestDto request, string idempotencyKey, CancellationToken ct)
//     {
//         if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("The Idempotency-Key header is required.");
//         var key = idempotencyKey.Trim();
//         var staffId = _currentUser.UserIdOrNull ?? throw new UnauthorizedException();

//         var sale = await _db.PosTransactions.FirstOrDefaultAsync(t => t.Id == id, ct) ?? throw new NotFoundException("Transaction not found.");
//         _currentUser.EnsureBusinessAccess(sale.BusinessId);
//         _currentUser.EnsureBranchAccess(sale.BranchId);
//         return await RefundCore(sale, request, key, staffId, ct);
//     }

//     /// <summary>Refund started by a connected shop (Shopify cancelled or refunded an order). The sale is found by the shop's own order id. Returns null when we never recorded that order.</summary>
//     public async Task<RefundDto?> RefundFromIntegration(Guid businessId, string externalReference, RefundRequestDto request, string key, CancellationToken ct)
//     {
//         var sale = await _db.PosTransactions.FirstOrDefaultAsync(t => t.BusinessId == businessId && t.ExternalReference == externalReference, ct);
//         if (sale is null) return null;
//         return await RefundCore(sale, request, key, Guid.Empty, ct);
//     }

//     private async Task<RefundDto> RefundCore(PosTransaction sale, RefundRequestDto request, string key, Guid staffId, CancellationToken ct)
//     {
//         var id = sale.Id;

//         // A retry with the same key returns the first result instead of refunding twice.
//         var done = await _db.Refunds.AsNoTracking().FirstOrDefaultAsync(r => r.PosTransactionId == id && r.IdempotencyKey == key, ct);
//         if (done is not null) return ToDto(done);
//         if (await _db.Refunds.AnyAsync(r => r.IdempotencyKey == key, ct)) throw new ConflictException("This Idempotency-Key was already used for a different refund.");

//         if (sale.Status is not (TransactionStatus.Completed or TransactionStatus.PartiallyRefunded))
//             throw new ConflictException(sale.Status == TransactionStatus.Refunded ? "This sale was already fully refunded." : "This sale cannot be refunded.");
//         var reason = request.Reason.Trim();
//         if (reason.Length == 0) throw new BadRequestException("A reason is required.");

//         var previous = await _db.Refunds.AsNoTracking().Where(r => r.PosTransactionId == id).ToListAsync(ct);
//         var refundedBefore = previous.Sum(r => r.Amount);
//         var reversedBefore = previous.Sum(r => r.PointsReversed);
//         var refundable = sale.GrossAmount - refundedBefore;
//         if (refundable <= 0) throw new ConflictException("This sale was already fully refunded.");

//         List<PosTransactionLine>? chosen = null;
//         if (request.LineIds is { Count: > 0 })
//         {
//             var ids = request.LineIds.Distinct().ToList();
//             chosen = await _db.PosTransactionLines.Where(l => l.PosTransactionId == id && ids.Contains(l.Id)).ToListAsync(ct);
//             if (chosen.Count != ids.Count) throw new BadRequestException("One of the selected products is not on this sale.");
//             if (chosen.Any(l => l.RefundedAt != null)) throw new ConflictException("A selected product was already refunded.");
//         }

//         decimal amount;
//         if (chosen is not null)
//         {
//             request.Type = RefundType.Partial;
//             amount = Math.Min(refundable, decimal.Round(chosen.Sum(l => l.LineAmount), 3));
//         }
//         else if (request.Type == RefundType.Full) amount = refundable;
//         else
//         {
//             if (request.Amount is null || request.Amount <= 0) throw new BadRequestException("Enter the amount to refund.");
//             amount = decimal.Round(request.Amount.Value, 3);
//             if (amount > refundable) throw new BadRequestException($"At most {refundable:0.###} can still be refunded on this sale.");
//         }
//         var refundedAfter = refundedBefore + amount;
//         var chosenIds = chosen?.Select(l => l.Id).ToList() ?? new List<Guid>();
//         var fullyRefunded = refundedAfter >= sale.GrossAmount
//             || (chosen is not null && !await _db.PosTransactionLines.AnyAsync(l => l.PosTransactionId == id && l.RefundedAt == null && !chosenIds.Contains(l.Id), ct));
//         var targetReversed = fullyRefunded || sale.GrossAmount <= 0
//             ? sale.PointsAwarded
//             : (long)Math.Floor(sale.PointsAwarded * (double)(refundedAfter / sale.GrossAmount));
//         var toReverse = chosen is not null ? chosen.Sum(l => l.PointsAwarded) : Math.Max(0L, targetReversed - reversedBefore);

//         await using var tx = await _db.Database.BeginTransactionAsync(ct);
//         long reversed = 0;
//         if (toReverse > 0)
//         {
//             // 1) points still pending for this sale
//             var entry = await _db.PointsLedgerEntries.AsNoTracking()
//                 .Where(e => e.ReferenceType == "PosTransaction" && e.ReferenceId == sale.Id && (e.EntryType == LedgerEntryType.Earned || e.EntryType == LedgerEntryType.EarnedPending))
//                 .FirstOrDefaultAsync(ct);
//             if (entry is not null && entry.EntryType == LedgerEntryType.EarnedPending)
//             {
//                 var rel = await _db.PendingPointReleases.FirstOrDefaultAsync(p => p.PointsLedgerEntryId == entry.Id && p.ReleasedAt == null, ct);
//                 if (rel is not null && rel.Points > 0)
//                 {
//                     var take = Math.Min(toReverse, rel.Points);
//                     await _ledger.PostAsync(sale.MemberId, LedgerEntryType.PendingReversed, take, sale.BusinessId, sale.BranchId, "Refund", sale.Id,
//                         $"Refund on purchase {sale.ReceiptNumber}", null, ct);
//                     rel.Points -= take;
//                     if (rel.Points == 0) rel.ReleasedAt = DateTime.UtcNow;
//                     await _db.SaveChangesAsync(ct);
//                     reversed += take;
//                 }
//             }
//             // 2) then points that are already available
//             var left = toReverse - reversed;
//             if (left > 0)
//             {
//                 var wallet = await _db.PointsWallets.AsNoTracking().FirstOrDefaultAsync(w => w.MemberId == sale.MemberId, ct);
//                 var take = Math.Min(left, wallet?.AvailablePoints ?? 0);
//                 if (take > 0)
//                 {
//                     await _ledger.PostAsync(sale.MemberId, LedgerEntryType.EarnReversed, take, sale.BusinessId, sale.BranchId, "Refund", sale.Id,
//                         $"Refund on purchase {sale.ReceiptNumber}", null, ct);
//                     reversed += take;
//                 }
//             }
//         }
//         var notRecovered = toReverse - reversed;

//         var refund = new Refund
//         {
//             PosTransactionId = sale.Id, StaffUserId = staffId, Type = request.Type, Amount = amount, PointsReversed = reversed,
//             Reason = reason, IdempotencyKey = key
//         };
//         _db.Refunds.Add(refund);
//         var refundedLines = chosen ?? (fullyRefunded ? await _db.PosTransactionLines.Where(l => l.PosTransactionId == id && l.RefundedAt == null).ToListAsync(ct) : new List<PosTransactionLine>());
//         foreach (var l in refundedLines) l.RefundedAt = DateTime.UtcNow;
//         var productNames = string.Join(", ", (chosen ?? new List<PosTransactionLine>()).Select(l => l.ProductName ?? l.ProductCode).Where(n => !string.IsNullOrWhiteSpace(n)).Take(3));
//         sale.Status = fullyRefunded ? TransactionStatus.Refunded : TransactionStatus.PartiallyRefunded;
//         sale.UpdatedAt = DateTime.UtcNow;
//         _db.Notifications.Add(new Notification
//         {
//             MemberId = sale.MemberId, Channel = NotificationChannel.InApp, Title = "Refund recorded",
//             Body = (productNames.Length > 0 ? $"Returned: {productNames}. " : "") + (reversed > 0 ? $"A refund of KWD {amount:0.###} was recorded and {reversed:N0} points were taken back." : $"A refund of KWD {amount:0.###} was recorded.")
//         });
//         await _db.SaveChangesAsync(ct);
//         await tx.CommitAsync(ct);
//         await _audit.LogAsync("refund.create", nameof(Refund), refund.Id, null,
//             new { sale.Id, sale.ReceiptNumber, amount, reversed, notRecovered, request.Type, reason }, ct);
//         var dto = ToDto(refund, notRecovered);
//         dto.ProductsRefunded = refundedLines.Count;
//         return dto;
//     }

//     // GET /api/v1/pos/refunds/{id}
//     public async Task<RefundDto> GetRefund(Guid id, CancellationToken ct)
//     {
//         var r = await _db.Refunds.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Refund not found.");
//         var sale = await _db.PosTransactions.AsNoTracking().FirstOrDefaultAsync(t => t.Id == r.PosTransactionId, ct) ?? throw new NotFoundException("Refund not found.");
//         _currentUser.EnsureBusinessAccess(sale.BusinessId);
//         _currentUser.EnsureBranchAccess(sale.BranchId);
//         return ToDto(r);
//     }

//     // ---------------------------------------------------------------- manual point adjustments (two-person control)

//     private static PointAdjustmentDto ToDto(PointAdjustment a) => new()
//     {
//         Id = a.Id, MemberId = a.MemberId, Points = a.Points, Reason = a.Reason, Status = a.Status,
//         RequestedBy = a.RequestedBy, ReviewedBy = a.ReviewedBy, CreatedAt = a.CreatedAt
//     };

//     // POST /api/v1/admin/points/adjustments  (positive = add, negative = remove)
//     public async Task<PointAdjustmentDto> SubmitAdjustment(PointAdjustmentRequestDto request, CancellationToken ct)
//     {
//         if (request.Points == 0) throw new BadRequestException("Points cannot be zero.");
//         if (Math.Abs(request.Points) > 1_000_000) throw new BadRequestException("That is too many points for one adjustment.");
//         if (!await _db.Members.AnyAsync(m => m.Id == request.MemberId, ct)) throw new BadRequestException("Member not found.");
//         var reason = request.Reason.Trim();
//         if (reason.Length < 5) throw new BadRequestException("Please explain the reason (at least 5 characters).");
//         var a = new PointAdjustment { MemberId = request.MemberId, Points = request.Points, Reason = reason, Status = AdjustmentStatus.Pending, RequestedBy = _currentUser.UserId };
//         _db.PointAdjustments.Add(a);
//         await _db.SaveChangesAsync(ct);
//         await _audit.LogAsync("points.adjustment.submit", nameof(PointAdjustment), a.Id, null, ToDto(a), ct);
//         return ToDto(a);
//     }

//     // GET /api/v1/admin/points/adjustments
//     public Task<PagedResult<PointAdjustmentDto>> ListAdjustments(PagedQuery query, CancellationToken ct) =>
//         _db.PointAdjustments.AsNoTracking().OrderBy(a => a.Status).ThenByDescending(a => a.CreatedAt)
//             .Select(a => new PointAdjustmentDto
//             {
//                 Id = a.Id, MemberId = a.MemberId, Points = a.Points, Reason = a.Reason, Status = a.Status,
//                 RequestedBy = a.RequestedBy, ReviewedBy = a.ReviewedBy, CreatedAt = a.CreatedAt
//             }).ToPagedAsync(query, ct);

//     private async Task<PointAdjustment> LoadPending(Guid id, CancellationToken ct)
//     {
//         var a = await _db.PointAdjustments.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Adjustment not found.");
//         if (a.Status != AdjustmentStatus.Pending) throw new ConflictException("This adjustment was already reviewed.");
//         if (a.RequestedBy == _currentUser.UserIdOrNull) throw new ForbiddenException("A second person must review an adjustment you requested.");
//         return a;
//     }

//     // POST /api/v1/admin/points/adjustments/{id}/approve
//     public async Task<PointAdjustmentDto> ApproveAdjustment(Guid id, ReviewAdjustmentDto request, CancellationToken ct)
//     {
//         var a = await LoadPending(id, ct);
//         await using var tx = await _db.Database.BeginTransactionAsync(ct);
//         var credit = a.Points > 0;
//         try
//         {
//             await _ledger.PostAsync(a.MemberId, credit ? LedgerEntryType.AdjustmentCredit : LedgerEntryType.AdjustmentDebit, Math.Abs(a.Points),
//                 referenceType: "PointAdjustment", referenceId: a.Id, description: a.Reason, ct: ct);
//         }
//         catch (BadRequestException e) when (!credit) { throw new BadRequestException($"The member does not have enough available points. {e.Message}"); }
//         a.Status = AdjustmentStatus.Approved; a.ReviewedBy = _currentUser.UserIdOrNull; a.ReviewedAt = DateTime.UtcNow; a.ReviewComment = request.Comment?.Trim(); a.UpdatedAt = DateTime.UtcNow;
//         _db.Notifications.Add(new Notification
//         {
//             MemberId = a.MemberId, Channel = NotificationChannel.InApp, Title = credit ? "Points added" : "Points adjusted",
//             Body = credit ? $"{a.Points:N0} points were added to your wallet." : $"{Math.Abs(a.Points):N0} points were removed from your wallet."
//         });
//         await _db.SaveChangesAsync(ct);
//         await tx.CommitAsync(ct);
//         await _audit.LogAsync("points.adjustment.approve", nameof(PointAdjustment), a.Id, new { Status = AdjustmentStatus.Pending }, ToDto(a), ct);
//         return ToDto(a);
//     }

//     // POST /api/v1/admin/points/adjustments/{id}/reject
//     public async Task<PointAdjustmentDto> RejectAdjustment(Guid id, ReviewAdjustmentDto request, CancellationToken ct)
//     {
//         var a = await LoadPending(id, ct);
//         if (string.IsNullOrWhiteSpace(request.Comment)) throw new BadRequestException("Please give a reason for rejecting.");
//         a.Status = AdjustmentStatus.Rejected; a.ReviewedBy = _currentUser.UserIdOrNull; a.ReviewedAt = DateTime.UtcNow; a.ReviewComment = request.Comment.Trim(); a.UpdatedAt = DateTime.UtcNow;
//         await _db.SaveChangesAsync(ct);
//         await _audit.LogAsync("points.adjustment.reject", nameof(PointAdjustment), a.Id, new { Status = AdjustmentStatus.Pending }, ToDto(a), ct);
//         return ToDto(a);
//     }
// }

using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Audit.Services;
using Maskhur.Api.Modules.CardNotifications.Models;
using Maskhur.Api.Modules.Earning.Models;
using Maskhur.Api.Modules.Refunds.Dtos;
using Maskhur.Api.Modules.Refunds.Models;
using Maskhur.Api.Modules.Wallet.Services;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.Refunds.Services;

/// <summary>
/// Refunds take back the points the sale earned, in proportion to the amount refunded: first the part still pending, then
/// available points. Points the member has already spent cannot be taken back; the response says how many were not recovered.
/// A refund lowers the spend that counts toward a card level, but a level that was reached is never taken away.
/// Manual point adjustments need a second person to approve.
/// </summary>
public class RefundsService
{
    private readonly AppDbContext _db;
    private readonly CurrentUser _currentUser;
    private readonly LedgerService _ledger;
    private readonly AuditService _audit;

    public RefundsService(AppDbContext db, CurrentUser currentUser, LedgerService ledger, AuditService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _ledger = ledger;
        _audit = audit;
    }

    private static RefundDto ToDto(Refund r, long notRecovered = 0) => new()
    {
        Id = r.Id, PosTransactionId = r.PosTransactionId, Type = r.Type, Amount = r.Amount, PointsReversed = r.PointsReversed,
        PointsNotRecovered = notRecovered, Reason = r.Reason, CreatedAt = r.CreatedAt
    };

    // POST /api/v1/pos/transactions/{id}/refund
    public async Task<RefundDto> RefundTransaction(Guid id, RefundRequestDto request, string idempotencyKey, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("The Idempotency-Key header is required.");
        var key = idempotencyKey.Trim();
        var staffId = _currentUser.UserIdOrNull ?? throw new UnauthorizedException();

        var sale = await _db.PosTransactions.FirstOrDefaultAsync(t => t.Id == id, ct) ?? throw new NotFoundException("Transaction not found.");
        _currentUser.EnsureBusinessAccess(sale.BusinessId);
        _currentUser.EnsureBranchAccess(sale.BranchId);
        return await RefundCore(sale, request, key, staffId, ct);
    }

    /// <summary>Refund started by a connected shop (Shopify cancelled or refunded an order). The sale is found by the shop's own order id. Returns null when we never recorded that order.</summary>
    public async Task<RefundDto?> RefundFromIntegration(Guid businessId, string externalReference, RefundRequestDto request, string key, CancellationToken ct)
    {
        var sale = await _db.PosTransactions.FirstOrDefaultAsync(t => t.BusinessId == businessId && t.ExternalReference == externalReference, ct)
            // the billing system may send the receipt number instead of its own order id
            ?? await _db.PosTransactions.FirstOrDefaultAsync(t => t.BusinessId == businessId && t.ReceiptNumber == externalReference, ct);
        if (sale is null) return null;
        return await RefundCore(sale, request, key, Guid.Empty, ct);
    }

    private async Task<RefundDto> RefundCore(PosTransaction sale, RefundRequestDto request, string key, Guid staffId, CancellationToken ct)
    {
        var id = sale.Id;

        // A retry with the same key returns the first result instead of refunding twice.
        var done = await _db.Refunds.AsNoTracking().FirstOrDefaultAsync(r => r.PosTransactionId == id && r.IdempotencyKey == key, ct);
        if (done is not null) return ToDto(done);
        if (await _db.Refunds.AnyAsync(r => r.IdempotencyKey == key, ct)) throw new ConflictException("This Idempotency-Key was already used for a different refund.");

        if (sale.Status is not (TransactionStatus.Completed or TransactionStatus.PartiallyRefunded))
            throw new ConflictException(sale.Status == TransactionStatus.Refunded ? "This sale was already fully refunded." : "This sale cannot be refunded.");
        var reason = request.Reason.Trim();
        if (reason.Length == 0) throw new BadRequestException("A reason is required.");

        var previous = await _db.Refunds.AsNoTracking().Where(r => r.PosTransactionId == id).ToListAsync(ct);
        var refundedBefore = previous.Sum(r => r.Amount);
        var reversedBefore = previous.Sum(r => r.PointsReversed);
        var refundable = sale.GrossAmount - refundedBefore;
        if (refundable <= 0) throw new ConflictException("This sale was already fully refunded.");

        List<PosTransactionLine>? chosen = null;
        if (request.LineIds is { Count: > 0 })
        {
            var ids = request.LineIds.Distinct().ToList();
            chosen = await _db.PosTransactionLines.Where(l => l.PosTransactionId == id && ids.Contains(l.Id)).ToListAsync(ct);
            if (chosen.Count != ids.Count) throw new BadRequestException("One of the selected products is not on this sale.");
            if (chosen.Any(l => l.RefundedAt != null)) throw new ConflictException("A selected product was already refunded.");
        }

        decimal amount;
        if (chosen is not null)
        {
            request.Type = RefundType.Partial;
            amount = Math.Min(refundable, decimal.Round(chosen.Sum(l => l.LineAmount), 3));
        }
        else if (request.Type == RefundType.Full) amount = refundable;
        else
        {
            if (request.Amount is null || request.Amount <= 0) throw new BadRequestException("Enter the amount to refund.");
            amount = decimal.Round(request.Amount.Value, 3);
            if (amount > refundable) throw new BadRequestException($"At most {refundable:0.###} can still be refunded on this sale.");
        }
        var refundedAfter = refundedBefore + amount;
        var chosenIds = chosen?.Select(l => l.Id).ToList() ?? new List<Guid>();
        var fullyRefunded = refundedAfter >= sale.GrossAmount
            || (chosen is not null && !await _db.PosTransactionLines.AnyAsync(l => l.PosTransactionId == id && l.RefundedAt == null && !chosenIds.Contains(l.Id), ct));
        var targetReversed = fullyRefunded || sale.GrossAmount <= 0
            ? sale.PointsAwarded
            : (long)Math.Floor(sale.PointsAwarded * (double)(refundedAfter / sale.GrossAmount));
        var toReverse = chosen is not null ? chosen.Sum(l => l.PointsAwarded) : Math.Max(0L, targetReversed - reversedBefore);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        long reversed = 0;
        if (toReverse > 0)
        {
            // 1) points still pending for this sale
            var entry = await _db.PointsLedgerEntries.AsNoTracking()
                .Where(e => e.ReferenceType == "PosTransaction" && e.ReferenceId == sale.Id && (e.EntryType == LedgerEntryType.Earned || e.EntryType == LedgerEntryType.EarnedPending))
                .FirstOrDefaultAsync(ct);
            if (entry is not null && entry.EntryType == LedgerEntryType.EarnedPending)
            {
                var rel = await _db.PendingPointReleases.FirstOrDefaultAsync(p => p.PointsLedgerEntryId == entry.Id && p.ReleasedAt == null, ct);
                if (rel is not null && rel.Points > 0)
                {
                    var take = Math.Min(toReverse, rel.Points);
                    await _ledger.PostAsync(sale.MemberId, LedgerEntryType.PendingReversed, take, sale.BusinessId, sale.BranchId, "Refund", sale.Id,
                        $"Refund on purchase {sale.ReceiptNumber}", null, ct);
                    rel.Points -= take;
                    if (rel.Points == 0) rel.ReleasedAt = DateTime.UtcNow;
                    await _db.SaveChangesAsync(ct);
                    reversed += take;
                }
            }
            // 2) then points that are already available
            var left = toReverse - reversed;
            if (left > 0)
            {
                var wallet = await _db.PointsWallets.AsNoTracking().FirstOrDefaultAsync(w => w.MemberId == sale.MemberId, ct);
                var take = Math.Min(left, wallet?.AvailablePoints ?? 0);
                if (take > 0)
                {
                    await _ledger.PostAsync(sale.MemberId, LedgerEntryType.EarnReversed, take, sale.BusinessId, sale.BranchId, "Refund", sale.Id,
                        $"Refund on purchase {sale.ReceiptNumber}", null, ct);
                    reversed += take;
                }
            }
        }
        var notRecovered = toReverse - reversed;

        var refund = new Refund
        {
            PosTransactionId = sale.Id, StaffUserId = staffId == Guid.Empty ? null : staffId, Type = request.Type, Amount = amount, PointsReversed = reversed,
            Reason = reason, IdempotencyKey = key
        };
        _db.Refunds.Add(refund);
        var refundedLines = chosen ?? (fullyRefunded ? await _db.PosTransactionLines.Where(l => l.PosTransactionId == id && l.RefundedAt == null).ToListAsync(ct) : new List<PosTransactionLine>());
        foreach (var l in refundedLines) l.RefundedAt = DateTime.UtcNow;
        var productNames = string.Join(", ", (chosen ?? new List<PosTransactionLine>()).Select(l => l.ProductName ?? l.ProductCode).Where(n => !string.IsNullOrWhiteSpace(n)).Take(3));
        sale.Status = fullyRefunded ? TransactionStatus.Refunded : TransactionStatus.PartiallyRefunded;
        sale.UpdatedAt = DateTime.UtcNow;
        _db.Notifications.Add(new Notification
        {
            MemberId = sale.MemberId, Channel = NotificationChannel.InApp, Title = "Refund recorded",
            Body = (productNames.Length > 0 ? $"Returned: {productNames}. " : "") + (reversed > 0 ? $"A refund of KWD {amount:0.###} was recorded and {reversed:N0} points were taken back." : $"A refund of KWD {amount:0.###} was recorded.")
        });
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        await _audit.LogAsync("refund.create", nameof(Refund), refund.Id, null,
            new { sale.Id, sale.ReceiptNumber, amount, reversed, notRecovered, request.Type, reason }, ct);
        var dto = ToDto(refund, notRecovered);
        dto.ProductsRefunded = refundedLines.Count;
        return dto;
    }

    // GET /api/v1/pos/refunds/{id}
    public async Task<RefundDto> GetRefund(Guid id, CancellationToken ct)
    {
        var r = await _db.Refunds.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Refund not found.");
        var sale = await _db.PosTransactions.AsNoTracking().FirstOrDefaultAsync(t => t.Id == r.PosTransactionId, ct) ?? throw new NotFoundException("Refund not found.");
        _currentUser.EnsureBusinessAccess(sale.BusinessId);
        _currentUser.EnsureBranchAccess(sale.BranchId);
        return ToDto(r);
    }

    // ---------------------------------------------------------------- manual point adjustments (two-person control)

    private static PointAdjustmentDto ToDto(PointAdjustment a) => new()
    {
        Id = a.Id, MemberId = a.MemberId, Points = a.Points, Reason = a.Reason, Status = a.Status,
        RequestedBy = a.RequestedBy, ReviewedBy = a.ReviewedBy, CreatedAt = a.CreatedAt
    };

    // POST /api/v1/admin/points/adjustments  (positive = add, negative = remove)
    public async Task<PointAdjustmentDto> SubmitAdjustment(PointAdjustmentRequestDto request, CancellationToken ct)
    {
        if (request.Points == 0) throw new BadRequestException("Points cannot be zero.");
        if (Math.Abs(request.Points) > 1_000_000) throw new BadRequestException("That is too many points for one adjustment.");
        if (!await _db.Members.AnyAsync(m => m.Id == request.MemberId, ct)) throw new BadRequestException("Member not found.");
        var reason = request.Reason.Trim();
        if (reason.Length < 5) throw new BadRequestException("Please explain the reason (at least 5 characters).");
        var a = new PointAdjustment { MemberId = request.MemberId, Points = request.Points, Reason = reason, Status = AdjustmentStatus.Pending, RequestedBy = _currentUser.UserId };
        _db.PointAdjustments.Add(a);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("points.adjustment.submit", nameof(PointAdjustment), a.Id, null, ToDto(a), ct);
        return ToDto(a);
    }

    // GET /api/v1/admin/points/adjustments
    public Task<PagedResult<PointAdjustmentDto>> ListAdjustments(PagedQuery query, CancellationToken ct) =>
        _db.PointAdjustments.AsNoTracking().OrderBy(a => a.Status).ThenByDescending(a => a.CreatedAt)
            .Select(a => new PointAdjustmentDto
            {
                Id = a.Id, MemberId = a.MemberId, Points = a.Points, Reason = a.Reason, Status = a.Status,
                RequestedBy = a.RequestedBy, ReviewedBy = a.ReviewedBy, CreatedAt = a.CreatedAt
            }).ToPagedAsync(query, ct);

    private async Task<PointAdjustment> LoadPending(Guid id, CancellationToken ct)
    {
        var a = await _db.PointAdjustments.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Adjustment not found.");
        if (a.Status != AdjustmentStatus.Pending) throw new ConflictException("This adjustment was already reviewed.");
        if (a.RequestedBy == _currentUser.UserIdOrNull) throw new ForbiddenException("A second person must review an adjustment you requested.");
        return a;
    }

    // POST /api/v1/admin/points/adjustments/{id}/approve
    public async Task<PointAdjustmentDto> ApproveAdjustment(Guid id, ReviewAdjustmentDto request, CancellationToken ct)
    {
        var a = await LoadPending(id, ct);
        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        var credit = a.Points > 0;
        try
        {
            await _ledger.PostAsync(a.MemberId, credit ? LedgerEntryType.AdjustmentCredit : LedgerEntryType.AdjustmentDebit, Math.Abs(a.Points),
                referenceType: "PointAdjustment", referenceId: a.Id, description: a.Reason, ct: ct);
        }
        catch (BadRequestException e) when (!credit) { throw new BadRequestException($"The member does not have enough available points. {e.Message}"); }
        a.Status = AdjustmentStatus.Approved; a.ReviewedBy = _currentUser.UserIdOrNull; a.ReviewedAt = DateTime.UtcNow; a.ReviewComment = request.Comment?.Trim(); a.UpdatedAt = DateTime.UtcNow;
        _db.Notifications.Add(new Notification
        {
            MemberId = a.MemberId, Channel = NotificationChannel.InApp, Title = credit ? "Points added" : "Points adjusted",
            Body = credit ? $"{a.Points:N0} points were added to your wallet." : $"{Math.Abs(a.Points):N0} points were removed from your wallet."
        });
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        await _audit.LogAsync("points.adjustment.approve", nameof(PointAdjustment), a.Id, new { Status = AdjustmentStatus.Pending }, ToDto(a), ct);
        return ToDto(a);
    }

    // POST /api/v1/admin/points/adjustments/{id}/reject
    public async Task<PointAdjustmentDto> RejectAdjustment(Guid id, ReviewAdjustmentDto request, CancellationToken ct)
    {
        var a = await LoadPending(id, ct);
        if (string.IsNullOrWhiteSpace(request.Comment)) throw new BadRequestException("Please give a reason for rejecting.");
        a.Status = AdjustmentStatus.Rejected; a.ReviewedBy = _currentUser.UserIdOrNull; a.ReviewedAt = DateTime.UtcNow; a.ReviewComment = request.Comment.Trim(); a.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("points.adjustment.reject", nameof(PointAdjustment), a.Id, new { Status = AdjustmentStatus.Pending }, ToDto(a), ct);
        return ToDto(a);
    }
}