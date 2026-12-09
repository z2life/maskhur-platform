using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Modules.Wallet.Models;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.Wallet.Services;

/// <summary>
/// The ONLY place that changes a wallet balance. Every call appends one immutable ledger entry.
/// Points are always passed as a positive magnitude; the entry type decides the direction.
/// Call inside a database transaction (Earning, Redemption, Refund, Adjustment services).
/// </summary>
public class LedgerService
{
    private readonly AppDbContext _db;

    public LedgerService(AppDbContext db) => _db = db;

    public async Task<PointsLedgerEntry> PostAsync(
        Guid memberId, LedgerEntryType type, long points,
        Guid? businessId = null, Guid? branchId = null,
        string? referenceType = null, Guid? referenceId = null,
        string? description = null, DateTime? expiresAt = null,
        CancellationToken ct = default)
    {
        if (points <= 0) throw new BadRequestException("Points must be greater than zero.");

        // Row lock so two simultaneous requests can never spend the same points.
        var postgres = _db.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true;
        var wallet = postgres
            ? await _db.PointsWallets.FromSqlInterpolated($"SELECT * FROM \"PointsWallets\" WHERE \"MemberId\" = {memberId} FOR UPDATE").FirstOrDefaultAsync(ct)
            : await _db.PointsWallets.FromSqlInterpolated($"SELECT * FROM PointsWallets WITH (UPDLOCK, ROWLOCK) WHERE MemberId = {memberId}").FirstOrDefaultAsync(ct);

        if (wallet is null)
        {
            wallet = new PointsWallet { MemberId = memberId };
            _db.PointsWallets.Add(wallet);
        }

        switch (type)
        {
            case LedgerEntryType.Earned:
                wallet.AvailablePoints += points; wallet.TotalEarned += points; break;
            case LedgerEntryType.EarnedPending:
                wallet.PendingPoints += points; wallet.TotalEarned += points; break;
            case LedgerEntryType.PendingReleased:
                Require(wallet.PendingPoints, points, "pending");
                wallet.PendingPoints -= points; wallet.AvailablePoints += points; break;
            case LedgerEntryType.RedemptionHold:
                Require(wallet.AvailablePoints, points, "available");
                wallet.AvailablePoints -= points; wallet.HeldPoints += points; break;
            case LedgerEntryType.RedemptionHoldReleased:
                Require(wallet.HeldPoints, points, "held");
                wallet.HeldPoints -= points; wallet.AvailablePoints += points; break;
            case LedgerEntryType.Redeemed:
                Require(wallet.HeldPoints, points, "held");
                wallet.HeldPoints -= points; wallet.TotalRedeemed += points; break;
            case LedgerEntryType.EarnReversed:
                Require(wallet.AvailablePoints, points, "available");
                wallet.AvailablePoints -= points; wallet.TotalEarned -= points; break;
            case LedgerEntryType.RedemptionReversed:
                wallet.AvailablePoints += points; wallet.TotalRedeemed -= points; break;
            case LedgerEntryType.Expired:
                Require(wallet.AvailablePoints, points, "available");
                wallet.AvailablePoints -= points; break;
            case LedgerEntryType.PendingReversed:
                Require(wallet.PendingPoints, points, "pending");
                wallet.PendingPoints -= points; wallet.TotalEarned -= points; break;
            case LedgerEntryType.AdjustmentCredit:
                wallet.AvailablePoints += points; wallet.TotalEarned += points; break;
            case LedgerEntryType.AdjustmentDebit:
                Require(wallet.AvailablePoints, points, "available");
                wallet.AvailablePoints -= points; break;
            default:
                throw new BadRequestException("Unsupported ledger entry type.");
        }

        var entry = new PointsLedgerEntry
        {
            PointsWalletId = wallet.Id,
            MemberId = memberId,
            EntryType = type,
            Points = points,
            BalanceAfter = wallet.AvailablePoints,
            BusinessId = businessId,
            BranchId = branchId,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            Description = description,
            ExpiresAt = expiresAt
        };
        _db.PointsLedgerEntries.Add(entry);
        await _db.SaveChangesAsync(ct);
        return entry;
    }

    private static void Require(long have, long need, string bucket)
    {
        if (have < need) throw new BadRequestException($"Insufficient {bucket} points.");
    }
}
