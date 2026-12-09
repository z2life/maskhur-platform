using System.Globalization;
using System.Text;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Audit.Services;
using Maskhur.Api.Modules.Settlements.Dtos;
using Maskhur.Api.Modules.Settlements.Models;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.Settlements.Services;

/// <summary>
/// Monthly statement per business. Assumption pending Finance sign-off: NetPayable = the value of the points discounts the business
/// honoured in the month (what the programme reimburses). Sales and points are shown net of refunds.
/// Generated -> Approved (or Rejected) -> Paid once recorded payments cover NetPayable.
/// </summary>
public class SettlementsService
{
    private readonly AppDbContext _db;
    private readonly CurrentUser _currentUser;
    private readonly AuditService _audit;

    public SettlementsService(AppDbContext db, CurrentUser currentUser, AuditService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    private async Task<SettlementDto> ToDtoAsync(Settlement s, CancellationToken ct)
    {
        var paid = await _db.SettlementPayments.AsNoTracking().Where(p => p.SettlementId == s.Id).SumAsync(p => (decimal?)p.Amount, ct) ?? 0m;
        var name = await _db.Businesses.AsNoTracking().Where(b => b.Id == s.BusinessId).Select(b => b.NameEn).FirstOrDefaultAsync(ct);
        return Map(s, paid, name);
    }

    private static SettlementDto Map(Settlement s, decimal paid, string? name) => new()
    {
        Id = s.Id, BusinessId = s.BusinessId, PeriodStart = s.PeriodStart, PeriodEnd = s.PeriodEnd, TotalSales = s.TotalSales,
        PointsEarned = s.PointsEarned, PointsRedeemed = s.PointsRedeemed, RedemptionValue = s.RedemptionValue, NetPayable = s.NetPayable,
        PaidAmount = paid, BusinessName = name, ReviewComment = s.ReviewComment, Status = s.Status
    };

    private async Task<Settlement> Load(Guid id, CancellationToken ct) =>
        await _db.Settlements.FirstOrDefaultAsync(s => s.Id == id, ct) ?? throw new NotFoundException("Settlement not found.");

    // GET /api/v1/admin/settlements
    public async Task<PagedResult<SettlementDto>> ListSettlements(PagedQuery query, CancellationToken ct)
    {
        var q = _db.Settlements.AsNoTracking().AsQueryable();
        if (_currentUser.BusinessId.HasValue) { var b = _currentUser.BusinessId.Value; q = q.Where(s => s.BusinessId == b); }
        var page = await q.OrderByDescending(s => s.PeriodStart).ThenBy(s => s.BusinessId).ToPagedAsync(query, ct);
        var ids = page.Items.Select(s => s.Id).ToList();
        var paid = await _db.SettlementPayments.AsNoTracking().Where(p => ids.Contains(p.SettlementId))
            .GroupBy(p => p.SettlementId).Select(g => new { Id = g.Key, Sum = g.Sum(x => x.Amount) }).ToListAsync(ct);
        var bids = page.Items.Select(s => s.BusinessId).Distinct().ToList();
        var names = await _db.Businesses.AsNoTracking().Where(b => bids.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b.NameEn, ct);
        return new PagedResult<SettlementDto>
        {
            Page = page.Page, PageSize = page.PageSize, TotalCount = page.TotalCount,
            Items = page.Items.Select(s => Map(s, paid.FirstOrDefault(p => p.Id == s.Id)?.Sum ?? 0m, names.GetValueOrDefault(s.BusinessId))).ToList()
        };
    }

    // POST /api/v1/admin/settlements/generate
    public async Task<List<SettlementDto>> GenerateSettlements(GenerateSettlementDto request, CancellationToken ct)
    {
        if (request.Month is < 1 or > 12 || request.Year is < 2020 or > 2100) throw new BadRequestException("Choose a valid month and year.");
        var start = new DateTime(request.Year, request.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddMonths(1);
        if (start >= DateTime.UtcNow) throw new BadRequestException("That month has not started yet.");

        var businessIds = request.BusinessId.HasValue
            ? new List<Guid> { request.BusinessId.Value }
            : await _db.Businesses.AsNoTracking().Where(b => b.IsActive).Select(b => b.Id).ToListAsync(ct);
        if (request.BusinessId.HasValue && !await _db.Businesses.AnyAsync(b => b.Id == request.BusinessId, ct)) throw new BadRequestException("Business not found.");

        var result = new List<SettlementDto>();
        foreach (var bid in businessIds)
        {
            var sales = _db.PosTransactions.AsNoTracking().Where(t => t.BusinessId == bid && t.TransactionTime >= start && t.TransactionTime < end && t.Status != TransactionStatus.Voided);
            var gross = await sales.SumAsync(t => (decimal?)t.GrossAmount, ct) ?? 0m;
            var earned = await sales.SumAsync(t => (long?)t.PointsAwarded, ct) ?? 0L;
            var refunds = _db.Refunds.AsNoTracking().Where(r => r.CreatedAt >= start && r.CreatedAt < end &&
                _db.PosTransactions.Any(t => t.Id == r.PosTransactionId && t.BusinessId == bid));
            var refundAmount = await refunds.SumAsync(r => (decimal?)r.Amount, ct) ?? 0m;
            var reversed = await refunds.SumAsync(r => (long?)r.PointsReversed, ct) ?? 0L;
            var red = _db.Redemptions.AsNoTracking().Where(r => r.BusinessId == bid && r.Status == RedemptionStatus.Confirmed && r.ConfirmedAt >= start && r.ConfirmedAt < end);
            var redPoints = await red.SumAsync(r => (long?)r.Points, ct) ?? 0L;
            var redValue = await red.SumAsync(r => (decimal?)r.DiscountAmount, ct) ?? 0m;
            if (gross == 0 && redPoints == 0) continue; // nothing happened this month

            var existing = await _db.Settlements.FirstOrDefaultAsync(s => s.BusinessId == bid && s.PeriodStart == start, ct);
            if (existing is not null && existing.Status != SettlementStatus.Generated && existing.Status != SettlementStatus.Rejected)
            {
                result.Add(await ToDtoAsync(existing, ct)); // approved or paid statements are never rewritten
                continue;
            }
            var s = existing ?? new Settlement { BusinessId = bid, PeriodStart = start, PeriodEnd = end.AddTicks(-1) };
            s.TotalSales = Math.Max(0m, gross - refundAmount);
            s.PointsEarned = Math.Max(0L, earned - reversed);
            s.PointsRedeemed = redPoints;
            s.RedemptionValue = redValue;
            s.NetPayable = redValue;
            s.Status = SettlementStatus.Generated; s.ReviewComment = null; s.ReviewedBy = null;
            if (existing is null) _db.Settlements.Add(s); else s.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
            await _audit.LogAsync("settlement.generate", nameof(Settlement), s.Id, null, new { s.BusinessId, s.PeriodStart, s.TotalSales, s.NetPayable }, ct);
            result.Add(await ToDtoAsync(s, ct));
        }
        return result;
    }

    // GET /api/v1/admin/settlements/{id}
    public async Task<SettlementDto> GetSettlement(Guid id, CancellationToken ct)
    {
        var s = await Load(id, ct);
        _currentUser.EnsureBusinessAccess(s.BusinessId);
        return await ToDtoAsync(s, ct);
    }

    // POST /api/v1/admin/settlements/{id}/approve
    public async Task<SettlementDto> ApproveSettlement(Guid id, ReviewSettlementDto request, CancellationToken ct)
    {
        var s = await Load(id, ct);
        if (s.Status != SettlementStatus.Generated) throw new ConflictException("Only a newly generated statement can be approved.");
        s.Status = SettlementStatus.Approved; s.ReviewedBy = _currentUser.UserIdOrNull; s.ReviewComment = request.Comment?.Trim(); s.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("settlement.approve", nameof(Settlement), s.Id, new { Status = SettlementStatus.Generated }, new { s.Status }, ct);
        return await ToDtoAsync(s, ct);
    }

    // POST /api/v1/admin/settlements/{id}/reject
    public async Task<SettlementDto> RejectSettlement(Guid id, ReviewSettlementDto request, CancellationToken ct)
    {
        var s = await Load(id, ct);
        if (s.Status != SettlementStatus.Generated) throw new ConflictException("Only a newly generated statement can be rejected.");
        if (string.IsNullOrWhiteSpace(request.Comment)) throw new BadRequestException("Please give a reason for rejecting.");
        s.Status = SettlementStatus.Rejected; s.ReviewedBy = _currentUser.UserIdOrNull; s.ReviewComment = request.Comment.Trim(); s.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("settlement.reject", nameof(Settlement), s.Id, new { Status = SettlementStatus.Generated }, new { s.Status, s.ReviewComment }, ct);
        return await ToDtoAsync(s, ct);
    }

    // POST /api/v1/admin/settlements/{id}/payment
    public async Task<SettlementDto> RecordPayment(Guid id, RecordPaymentDto request, CancellationToken ct)
    {
        var s = await Load(id, ct);
        if (s.Status != SettlementStatus.Approved) throw new ConflictException(s.Status == SettlementStatus.Paid ? "This statement is already fully paid." : "Only an approved statement can be paid.");
        var amount = decimal.Round(request.Amount, 3);
        if (amount <= 0) throw new BadRequestException("Enter the amount paid.");
        var reference = request.Reference.Trim();
        if (await _db.SettlementPayments.AnyAsync(p => p.Reference == reference, ct)) throw new ConflictException("This payment reference was already recorded.");
        var paid = await _db.SettlementPayments.Where(p => p.SettlementId == id).SumAsync(p => (decimal?)p.Amount, ct) ?? 0m;
        if (paid + amount > s.NetPayable) throw new BadRequestException($"At most {s.NetPayable - paid:0.###} is still payable.");
        _db.SettlementPayments.Add(new SettlementPayment { SettlementId = id, Amount = amount, PaidAt = request.PaidAt == default ? DateTime.UtcNow : DateHelper.AsUtc(request.PaidAt), Reference = reference, RecordedBy = _currentUser.UserId });
        if (paid + amount >= s.NetPayable) s.Status = SettlementStatus.Paid;
        s.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("settlement.payment", nameof(Settlement), s.Id, new { Paid = paid }, new { amount, reference, s.Status }, ct);
        return await ToDtoAsync(s, ct);
    }

    // GET /api/v1/admin/settlements/{id}/export  (CSV that opens in Excel)
    public async Task<FileResultDto> ExportSettlement(Guid id, CancellationToken ct)
    {
        var s = await Load(id, ct);
        _currentUser.EnsureBusinessAccess(s.BusinessId);
        var d = await ToDtoAsync(s, ct);
        var inv = CultureInfo.InvariantCulture;
        static string Q(string? v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\"";
        var sb = new StringBuilder();
        sb.AppendLine("Field,Value");
        sb.AppendLine($"Business,{Q(d.BusinessName)}");
        sb.AppendLine($"Period start,{d.PeriodStart:yyyy-MM-dd}");
        sb.AppendLine($"Period end,{d.PeriodEnd:yyyy-MM-dd}");
        sb.AppendLine($"Total sales (KWD),{d.TotalSales.ToString("0.000", inv)}");
        sb.AppendLine($"Points earned,{d.PointsEarned}");
        sb.AppendLine($"Points redeemed,{d.PointsRedeemed}");
        sb.AppendLine($"Redemption value (KWD),{d.RedemptionValue.ToString("0.000", inv)}");
        sb.AppendLine($"Net payable (KWD),{d.NetPayable.ToString("0.000", inv)}");
        sb.AppendLine($"Paid so far (KWD),{d.PaidAmount.ToString("0.000", inv)}");
        sb.AppendLine($"Status,{d.Status}");
        sb.AppendLine();
        sb.AppendLine("Payment date,Amount (KWD),Reference");
        foreach (var p in await _db.SettlementPayments.AsNoTracking().Where(p => p.SettlementId == id).OrderBy(p => p.PaidAt).ToListAsync(ct))
            sb.AppendLine($"{p.PaidAt:yyyy-MM-dd},{p.Amount.ToString("0.000", inv)},{Q(p.Reference)}");
        var bytes = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return new FileResultDto { Content = bytes, ContentType = "text/csv", FileName = $"settlement-{s.PeriodStart:yyyy-MM}-{s.BusinessId.ToString()[..8]}.csv" };
    }
}
