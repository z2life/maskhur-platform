using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Wallet.Dtos;
using Maskhur.Api.Modules.Wallet.Models;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.Wallet.Services;

/// <summary>Business logic for Wallet (Step 8). Concrete class, no interface.</summary>
public class WalletService
{
    private const int ExpiryWarningDays = 30;

    private readonly AppDbContext _db;
    private readonly CurrentUser _currentUser;

    public WalletService(AppDbContext db, CurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    // GET /api/v1/me/wallet
    public Task<WalletDto> GetMyWallet(CancellationToken ct) => BuildWallet(_currentUser.UserId, ct);

    // GET /api/v1/admin/members/{id}/wallet
    public async Task<WalletDto> GetMemberWallet(Guid id, CancellationToken ct)
    {
        if (!await _db.Members.AnyAsync(m => m.Id == id, ct)) throw new NotFoundException("Member not found.");
        return await BuildWallet(id, ct);
    }

    private async Task<WalletDto> BuildWallet(Guid memberId, CancellationToken ct)
    {
        var w = await _db.PointsWallets.AsNoTracking().FirstOrDefaultAsync(x => x.MemberId == memberId, ct);
        var expiring = await ExpiringEntries(memberId, ct);
        return new WalletDto
        {
            AvailablePoints = w?.AvailablePoints ?? 0, PendingPoints = w?.PendingPoints ?? 0,
            TotalEarned = w?.TotalEarned ?? 0, TotalRedeemed = w?.TotalRedeemed ?? 0,
            // Never more than the member actually has left.
            ExpiringPoints = Math.Min(w?.AvailablePoints ?? 0, expiring.Sum(e => e.Points))
        };
    }

    // GET /api/v1/me/wallet/expiring-points
    public async Task<List<ExpiringPointsDto>> GetExpiringPoints(CancellationToken ct)
    {
        var items = await ExpiringEntries(_currentUser.UserId, ct);
        return items.GroupBy(e => e.ExpiresAt!.Value.Date)
            .Select(g => new ExpiringPointsDto { Points = g.Sum(e => e.Points), ExpiresAt = g.Key })
            .OrderBy(x => x.ExpiresAt).ToList();
    }

    /// <summary>Points that became available and expire within the warning window. Approximate: it does not track which points were spent first.</summary>
    private async Task<List<PointsLedgerEntry>> ExpiringEntries(Guid memberId, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var until = now.AddDays(ExpiryWarningDays);
        return await _db.PointsLedgerEntries.AsNoTracking()
            .Where(e => e.MemberId == memberId && e.ExpiresAt != null && e.ExpiresAt > now && e.ExpiresAt <= until &&
                        (e.EntryType == LedgerEntryType.Earned || e.EntryType == LedgerEntryType.PendingReleased || e.EntryType == LedgerEntryType.AdjustmentCredit))
            .ToListAsync(ct);
    }

    // GET /api/v1/me/transactions
    public async Task<PagedResult<LedgerEntryDto>> GetMyTransactions(PagedQuery query, CancellationToken ct)
    {
        // Holds are internal bookkeeping; the member sees the final "redeemed" line instead.
        var q = _db.PointsLedgerEntries.AsNoTracking()
            .Where(e => e.MemberId == _currentUser.UserId &&
                        e.EntryType != LedgerEntryType.RedemptionHold && e.EntryType != LedgerEntryType.RedemptionHoldReleased);
        return await Page(q, query, ct);
    }

    // GET /api/v1/admin/members/{id}/ledger
    public async Task<PagedResult<LedgerEntryDto>> GetMemberLedger(Guid id, PagedQuery query, CancellationToken ct)
    {
        if (!await _db.Members.AnyAsync(m => m.Id == id, ct)) throw new NotFoundException("Member not found.");
        return await Page(_db.PointsLedgerEntries.AsNoTracking().Where(e => e.MemberId == id), query, ct);
    }

    private static async Task<PagedResult<LedgerEntryDto>> Page(IQueryable<PointsLedgerEntry> q, PagedQuery query, CancellationToken ct)
    {
        var page = await q.OrderByDescending(e => e.CreatedAt).ToPagedAsync(query, ct);
        return new PagedResult<LedgerEntryDto>
        {
            Page = page.Page, PageSize = page.PageSize, TotalCount = page.TotalCount,
            Items = page.Items.Select(e => new LedgerEntryDto
            {
                Id = e.Id, EntryType = e.EntryType, Points = Signed(e), BalanceAfter = e.BalanceAfter,
                Description = e.Description, BusinessId = e.BusinessId, CreatedAt = e.CreatedAt
            }).ToList()
        };
    }

    /// <summary>The ledger stores a positive amount and the type decides the direction. Screens want a sign.</summary>
    private static long Signed(PointsLedgerEntry e) => e.EntryType switch
    {
        LedgerEntryType.RedemptionHold or LedgerEntryType.Redeemed or LedgerEntryType.EarnReversed or
        LedgerEntryType.Expired or LedgerEntryType.AdjustmentDebit or LedgerEntryType.PendingReversed => -e.Points,
        _ => e.Points
    };
}
