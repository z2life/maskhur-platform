using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Reports.Dtos;
using Maskhur.Api.Modules.Settlements.Models;
using Maskhur.Api.Modules.Wallet.Models;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.Reports.Services;

/// <summary>
/// Read-only figures. Business reports are scoped to the caller's business (and branches, for branch staff);
/// platform reports cover everything and can be narrowed with BusinessId. Dates default to the last 30 days.
/// </summary>
public class ReportsService
{
    private readonly AppDbContext _db;
    private readonly CurrentUser _currentUser;

    public ReportsService(AppDbContext db, CurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    private static (DateTime From, DateTime To) Range(ReportQuery q)
    {
        var to = q.To.HasValue ? DateHelper.AsUtc(q.To.Value) : DateTime.UtcNow;
        var from = q.From.HasValue ? DateHelper.AsUtc(q.From.Value) : to.AddDays(-30);
        if (to < from) throw new BadRequestException("The end date is before the start date.");
        if ((to - from).TotalDays > 400) throw new BadRequestException("Choose a period of at most 13 months.");
        // A date-only end value means the whole day.
        if (q.To.HasValue && q.To.Value.TimeOfDay == TimeSpan.Zero) to = to.AddDays(1).AddTicks(-1);
        return (from, to);
    }

    /// <summary>Business id and (for branch staff) branch list a business report may cover.</summary>
    private (Guid BusinessId, List<Guid>? Branches) Scope(ReportQuery q)
    {
        var businessId = _currentUser.BusinessId ?? q.BusinessId
            ?? throw new BadRequestException("Choose a business for this report.");
        _currentUser.EnsureBusinessAccess(businessId);
        List<Guid>? branches = null;
        if (q.BranchId.HasValue)
        {
            _currentUser.EnsureBranchAccess(q.BranchId.Value);
            branches = new List<Guid> { q.BranchId.Value };
        }
        else if (_currentUser.IsBranchRestricted) branches = _currentUser.BranchIds.ToList();
        return (businessId, branches);
    }

    // GET /api/v1/business/reports/sales
    public async Task<SalesReportDto> BusinessSalesReport(ReportQuery query, CancellationToken ct)
    {
        var (from, to) = Range(query);
        var (businessId, branches) = Scope(query);
        var sales = _db.PosTransactions.AsNoTracking().Where(t => t.BusinessId == businessId && t.TransactionTime >= from && t.TransactionTime <= to && t.Status != TransactionStatus.Voided);
        if (branches is not null) sales = sales.Where(t => branches.Contains(t.BranchId));
        var refunds = _db.Refunds.AsNoTracking().Where(r => r.CreatedAt >= from && r.CreatedAt <= to &&
            sales.Select(t => t.Id).Contains(r.PosTransactionId));

        var perDay = await sales.GroupBy(t => t.TransactionTime.Date).Select(g => new { Day = g.Key, Sum = g.Sum(x => x.GrossAmount) }).ToListAsync(ct);
        var refundDay = await refunds.GroupBy(r => r.CreatedAt.Date).Select(g => new { Day = g.Key, Sum = g.Sum(x => x.Amount) }).ToListAsync(ct);
        var days = perDay.Select(x => x.Day).Union(refundDay.Select(x => x.Day)).OrderBy(d => d).ToList();
        var rows = days.Select(d => new ReportRowDto
        {
            Label = d.ToString("yyyy-MM-dd"),
            Value = (perDay.FirstOrDefault(x => x.Day == d)?.Sum ?? 0m) - (refundDay.FirstOrDefault(x => x.Day == d)?.Sum ?? 0m)
        }).ToList();
        return new SalesReportDto { TotalSales = rows.Sum(r => r.Value), TransactionCount = await sales.CountAsync(ct), Rows = rows };
    }

    // GET /api/v1/business/reports/points
    public async Task<PointsReportDto> BusinessPointsReport(ReportQuery query, CancellationToken ct)
    {
        var (from, to) = Range(query);
        var (businessId, branches) = Scope(query);
        var led = _db.PointsLedgerEntries.AsNoTracking().Where(e => e.BusinessId == businessId && e.CreatedAt >= from && e.CreatedAt <= to);
        if (branches is not null) led = led.Where(e => e.BranchId != null && branches.Contains(e.BranchId.Value));
        var dto = await TotalsAsync(led, ct);

        // Points by product category, from the sale lines.
        var lines = from l in _db.PosTransactionLines.AsNoTracking()
                    join t in _db.PosTransactions.AsNoTracking() on l.PosTransactionId equals t.Id
                    where t.BusinessId == businessId && t.TransactionTime >= @from && t.TransactionTime <= to && t.Status != TransactionStatus.Voided
                          && (branches == null || branches.Contains(t.BranchId))
                    select l;
        var byCat = await (from l in lines
                           join c in _db.LoyaltyCategories.AsNoTracking() on l.LoyaltyCategoryId equals c.Id into cj
                           from c in cj.DefaultIfEmpty()
                           group l by (c == null ? "No category" : c.NameEn) into g
                           select new ReportRowDto { Label = g.Key, Value = g.Sum(x => x.PointsAwarded) }).ToListAsync(ct);
        dto.Rows = byCat.OrderByDescending(r => r.Value).ToList();
        return dto;
    }

    private static async Task<PointsReportDto> TotalsAsync(IQueryable<PointsLedgerEntry> led, CancellationToken ct)
    {
        var grouped = await led.GroupBy(e => e.EntryType).Select(g => new { Type = g.Key, Sum = g.Sum(x => x.Points) }).ToListAsync(ct);
        long Sum(params LedgerEntryType[] types) => grouped.Where(g => types.Contains(g.Type)).Sum(g => g.Sum);
        return new PointsReportDto
        {
            Earned = Sum(LedgerEntryType.Earned, LedgerEntryType.EarnedPending, LedgerEntryType.AdjustmentCredit) - Sum(LedgerEntryType.EarnReversed, LedgerEntryType.PendingReversed),
            Redeemed = Sum(LedgerEntryType.Redeemed) - Sum(LedgerEntryType.RedemptionReversed),
            Expired = Sum(LedgerEntryType.Expired)
        };
    }

    // GET /api/v1/admin/reports/members
    public async Task<MembersReportDto> MembersReport(ReportQuery query, CancellationToken ct)
    {
        var (from, to) = Range(query);
        var total = await _db.Members.CountAsync(ct);
        var fresh = await _db.Members.CountAsync(m => m.CreatedAt >= from && m.CreatedAt <= to, ct);
        var tx = _db.PosTransactions.AsNoTracking().Where(t => t.TransactionTime >= from && t.TransactionTime <= to);
        if (query.BusinessId.HasValue) tx = tx.Where(t => t.BusinessId == query.BusinessId);
        var active = await tx.Select(t => t.MemberId).Distinct().CountAsync(ct);
        var byTier = await (from m in _db.Members.AsNoTracking()
                            join t in _db.MembershipTiers.AsNoTracking() on m.MembershipTierId equals t.Id into tj
                            from t in tj.DefaultIfEmpty()
                            group m by (t == null ? "No level" : t.NameEn) into g
                            select new { Label = g.Key, Count = g.Count() }).ToListAsync(ct);
        return new MembersReportDto
        {
            TotalMembers = total, NewMembers = fresh, ActiveMembers = active,
            Rows = byTier.Select(x => new ReportRowDto { Label = x.Label, Value = x.Count }).OrderByDescending(r => r.Value).ToList()
        };
    }

    // GET /api/v1/admin/reports/points
    public async Task<PointsReportDto> PointsReport(ReportQuery query, CancellationToken ct)
    {
        var (from, to) = Range(query);
        var led = _db.PointsLedgerEntries.AsNoTracking().Where(e => e.CreatedAt >= from && e.CreatedAt <= to);
        if (query.BusinessId.HasValue) led = led.Where(e => e.BusinessId == query.BusinessId);
        var dto = await TotalsAsync(led, ct);
        var earnedTypes = new[] { LedgerEntryType.Earned, LedgerEntryType.EarnedPending };
        var perBusiness = await (from e in led.Where(e => earnedTypes.Contains(e.EntryType) && e.BusinessId != null)
                                 join b in _db.Businesses.AsNoTracking() on e.BusinessId equals b.Id
                                 group e by b.NameEn into g
                                 select new ReportRowDto { Label = g.Key, Value = g.Sum(x => x.Points) }).ToListAsync(ct);
        dto.Rows = perBusiness.OrderByDescending(r => r.Value).ToList();
        return dto;
    }

    // GET /api/v1/admin/reports/settlements
    public async Task<SettlementsReportDto> SettlementsReport(ReportQuery query, CancellationToken ct)
    {
        var (from, to) = Range(query);
        var s = _db.Settlements.AsNoTracking().Where(x => x.PeriodStart >= from.AddMonths(-1) && x.PeriodStart <= to && x.Status != SettlementStatus.Rejected);
        if (query.BusinessId.HasValue) s = s.Where(x => x.BusinessId == query.BusinessId);
        var payable = await s.SumAsync(x => (decimal?)x.NetPayable, ct) ?? 0m;
        var paid = await _db.SettlementPayments.AsNoTracking().Where(p => s.Select(x => x.Id).Contains(p.SettlementId)).SumAsync(p => (decimal?)p.Amount, ct) ?? 0m;
        var rows = await (from x in s join b in _db.Businesses.AsNoTracking() on x.BusinessId equals b.Id
                          group x by b.NameEn into g select new ReportRowDto { Label = g.Key, Value = g.Sum(v => v.NetPayable) }).ToListAsync(ct);
        return new SettlementsReportDto { TotalPayable = payable, TotalPaid = paid, Rows = rows.OrderByDescending(r => r.Value).ToList() };
    }
}
