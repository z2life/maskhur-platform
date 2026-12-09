using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Modules.CardNotifications.Models;
using Maskhur.Api.Modules.Loyalty.Dtos;
using Maskhur.Api.Modules.Loyalty.Models;
using Maskhur.Api.Modules.Members.Models;
using Maskhur.Api.Modules.Wallet.Services;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.Loyalty.Services;

public class EarnLineInput
{
    public string? ProductCode { get; set; }
    public string? Name { get; set; }
    public decimal Quantity { get; set; } = 1;
    /// <summary>What the customer paid for this line, after line discounts, in KWD.</summary>
    public decimal LineAmount { get; set; }
    /// <summary>Used only when the product code is unknown (older clients send a category name or code).</summary>
    public string? CategoryHint { get; set; }
}

public class EarnLineResult
{
    public string? ProductCode { get; set; }
    public string? Name { get; set; }
    public Guid? LoyaltyCategoryId { get; set; }
    public string? CategoryName { get; set; }
    public decimal Quantity { get; set; }
    public decimal LineAmount { get; set; }
    public decimal Rate { get; set; }
    public long Points { get; set; }
    public bool Matched { get; set; }
}

public class EarnCalculation
{
    public List<EarnLineResult> Lines { get; set; } = new();
    public decimal EligibleAmount { get; set; }
    public long TotalPoints { get; set; }
    public decimal Multiplier { get; set; } = 1m;
    public MembershipTier Tier { get; set; } = null!;
}

public class TierUpgradeResult
{
    public bool Upgraded { get; set; }
    public MembershipTier? From { get; set; }
    public MembershipTier To { get; set; } = null!;
}

public class RedeemLimits
{
    public decimal MaxPercentOfBill { get; set; }
    public int MinPoints { get; set; }
    public long MaxPoints { get; set; }
    public decimal MaxDiscount { get; set; }
    public decimal PointValue { get; set; }
    public Guid? RuleId { get; set; }
}

/// <summary>
/// The rules in one place: which category a product belongs to, how many points a line earns, which card level a
/// member holds and when they move up, and how much of a bill may be paid with points.
/// </summary>
public class LoyaltyEngine
{
    private readonly AppDbContext _db;
    private readonly LedgerService _ledger;

    public LoyaltyEngine(AppDbContext db, LedgerService ledger)
    {
        _db = db;
        _ledger = ledger;
    }

    // ------------------------------------------------------------------ settings

    public async Task<PointSetting> RequirePointSettingAsync(DateTime at, CancellationToken ct)
    {
        return await _db.PointSettings.AsNoTracking().Where(p => p.EffectiveFrom <= at)
                   .OrderByDescending(p => p.EffectiveFrom).FirstOrDefaultAsync(ct)
               ?? throw new BadRequestException("Point settings are not configured yet. A Super Admin must set them first.");
    }

    public async Task<List<MembershipTier>> ActiveTiersAsync(CancellationToken ct) =>
        await _db.MembershipTiers.AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.Rank).ToListAsync(ct);

    /// <summary>The member's level. Members who have never been evaluated count as the lowest level.</summary>
    public async Task<MembershipTier> TierOfAsync(Member member, CancellationToken ct)
    {
        if (member.MembershipTierId.HasValue)
        {
            var own = await _db.MembershipTiers.AsNoTracking().FirstOrDefaultAsync(t => t.Id == member.MembershipTierId, ct);
            if (own is not null) return own;
        }
        return await _db.MembershipTiers.AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.Rank).FirstOrDefaultAsync(ct)
               ?? throw new BadRequestException("Membership levels are not configured yet.");
    }

    // ------------------------------------------------------------------ earning

    /// <summary>
    /// Turns the lines of a bill into points. Each line is matched by product code to a category, the category's
    /// earn rule gives points per KWD, and the member's level multiplier is applied last.
    /// Rule priority: business + category, then category for every business, then the fallback rule (no category).
    /// </summary>
    public async Task<EarnCalculation> CalculateAsync(Guid? businessId, Member member, IReadOnlyList<EarnLineInput> lines, DateTime at, CancellationToken ct)
    {
        var tier = await TierOfAsync(member, ct);

        var codes = lines.Where(l => !string.IsNullOrWhiteSpace(l.ProductCode)).Select(l => l.ProductCode!.Trim()).Distinct().ToList();
        var products = codes.Count == 0
            ? new List<LoyaltyProduct>()
            : await _db.LoyaltyProducts.AsNoTracking()
                .Where(p => p.IsActive && codes.Contains(p.ProductCode) && (p.BusinessId == null || p.BusinessId == businessId))
                .ToListAsync(ct);
        var categories = await _db.LoyaltyCategories.AsNoTracking().Where(c => c.IsActive).ToListAsync(ct);
        var rules = await _db.EarnRules.AsNoTracking()
            .Where(r => r.IsActive && r.EffectiveFrom <= at && (r.EffectiveTo == null || r.EffectiveTo >= at) &&
                        (r.BusinessId == null || r.BusinessId == businessId))
            .ToListAsync(ct);

        EarnRule? PickRule(Guid? categoryId) => rules
            .Where(r => r.LoyaltyCategoryId == categoryId)
            .OrderByDescending(r => r.BusinessId.HasValue).ThenByDescending(r => r.EffectiveFrom)
            .FirstOrDefault();

        var result = new EarnCalculation { Tier = tier, Multiplier = tier.EarnMultiplier };
        var raws = new List<decimal>();
        foreach (var line in lines)
        {
            var code = line.ProductCode?.Trim();
            LoyaltyProduct? product = null;
            if (!string.IsNullOrEmpty(code))
                product = products.Where(p => string.Equals(p.ProductCode, code, StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(p => p.BusinessId.HasValue).FirstOrDefault();

            LoyaltyCategory? category = product?.LoyaltyCategoryId is Guid pid ? categories.FirstOrDefault(c => c.Id == pid) : null;
            // Not in the product list (or no category yet): use the category's code prefixes and name keywords.
            category ??= CategoryMatcher.Match(code, line.Name ?? product?.Name, categories);
            if (category is null && !string.IsNullOrWhiteSpace(line.CategoryHint))
            {
                var hint = line.CategoryHint.Trim();
                category = categories.FirstOrDefault(c =>
                    string.Equals(c.Code, hint, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(c.NameEn, hint, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(c.NameAr, hint, StringComparison.OrdinalIgnoreCase));
            }

            var rule = (category is null ? null : PickRule(category.Id)) ?? PickRule(null);
            var amount = line.LineAmount > 0 ? line.LineAmount : 0m;
            var rate = rule?.PointsPerCurrencyUnit ?? 0m;
            var raw = rate > 0 && amount > 0 ? amount * rate * tier.EarnMultiplier : 0m;
            var points = (long)Math.Floor(raw);
            raws.Add(raw);

            result.Lines.Add(new EarnLineResult
            {
                ProductCode = code, Name = line.Name ?? product?.Name, LoyaltyCategoryId = category?.Id, CategoryName = category?.NameEn,
                Quantity = line.Quantity, LineAmount = amount, Rate = rate, Points = points, Matched = rule is not null && rate > 0
            });
            if (rate > 0) result.EligibleAmount += amount;
        }

        // Whole points only, but never lose the fractions of every line: the bill earns floor(sum of exact points), and the
        // few points that rounding took from single lines go back to the lines with the biggest fractions.
        var target = (long)Math.Floor(raws.Sum());
        var extra = target - result.Lines.Sum(l => l.Points);
        if (extra > 0)
            foreach (var i in Enumerable.Range(0, raws.Count).Where(i => raws[i] > 0).OrderByDescending(i => raws[i] - Math.Floor(raws[i])).Take((int)extra))
                result.Lines[i].Points += 1;
        result.TotalPoints = result.Lines.Sum(l => l.Points);
        return result;
    }

    // ------------------------------------------------------------------ redeeming

    public async Task<RedeemRule?> GetRedeemRuleAsync(Guid? businessId, DateTime at, CancellationToken ct) =>
        (await _db.RedeemRules.AsNoTracking()
            .Where(r => r.IsActive && r.EffectiveFrom <= at && (r.EffectiveTo == null || r.EffectiveTo >= at) &&
                        (r.BusinessId == null || r.BusinessId == businessId))
            .ToListAsync(ct))
        .OrderByDescending(r => r.BusinessId.HasValue).ThenByDescending(r => r.EffectiveFrom).FirstOrDefault();

    /// <summary>How many points this member may spend on a bill. The level's bonus percent widens the redeem rule's limit.</summary>
    public async Task<RedeemLimits?> GetRedeemLimitsAsync(Guid? businessId, MembershipTier tier, long availablePoints, decimal billAmount, DateTime at, CancellationToken ct)
    {
        var rule = await GetRedeemRuleAsync(businessId, at, ct);
        if (rule is null) return null;
        var setting = await RequirePointSettingAsync(at, ct);

        var percent = Math.Min(100m, rule.MaxPercentOfBill + tier.RedeemBonusPercent);
        var limits = new RedeemLimits { MaxPercentOfBill = percent, MinPoints = rule.MinPoints, PointValue = setting.PointValue, RuleId = rule.Id };
        if (billAmount > 0)
        {
            limits.MaxDiscount = Math.Round(billAmount * percent / 100m, 3, MidpointRounding.ToZero);
            var byBill = (long)Math.Floor(limits.MaxDiscount / setting.PointValue);
            limits.MaxPoints = Math.Max(0, Math.Min(availablePoints, byBill));
        }
        else
        {
            limits.MaxPoints = availablePoints;
            limits.MaxDiscount = Math.Round(availablePoints * setting.PointValue, 3, MidpointRounding.ToZero);
        }
        return limits;
    }

    // ------------------------------------------------------------------ card levels

    /// <summary>Net spend and number of purchases that count towards a level, over its qualification window.</summary>
    public async Task<(decimal Spend, int Count)> QualifyingAsync(Guid memberId, int windowMonths, CancellationToken ct)
    {
        var tx = _db.PosTransactions.AsNoTracking()
            .Where(t => t.MemberId == memberId && t.Status != TransactionStatus.Voided && t.Status != TransactionStatus.Refunded);
        if (windowMonths > 0)
        {
            var since = DateTime.UtcNow.AddMonths(-windowMonths);
            tx = tx.Where(t => t.TransactionTime >= since);
        }
        var spend = await tx.SumAsync(t => (decimal?)t.EligibleAmount, ct) ?? 0m;
        var count = await tx.CountAsync(ct);
        var ids = tx.Select(t => t.Id);
        var refunded = await _db.Refunds.AsNoTracking().Where(r => ids.Contains(r.PosTransactionId)).SumAsync(r => (decimal?)r.Amount, ct) ?? 0m;
        return (Math.Max(0m, spend - refunded), count);
    }

    private static bool Meets(MembershipTier t, decimal spend, int count) =>
        (t.MinQualifyingSpend <= 0 || spend >= t.MinQualifyingSpend) &&
        (t.MinTransactions <= 0 || count >= t.MinTransactions);

    /// <summary>
    /// Moves the member up while they meet the condition of the next level (Blue to Silver to Gold to Platinum).
    /// Never moves a member down. Call after the sale has been saved, inside the same database transaction.
    /// </summary>
    public async Task<TierUpgradeResult> EvaluateTierAsync(Member member, CancellationToken ct)
    {
        var tiers = await ActiveTiersAsync(ct);
        var start = await TierOfAsync(member, ct);
        var current = start;
        var changed = false;

        if (member.MembershipTierId != current.Id)
        {
            member.MembershipTierId = current.Id;
            changed = true;
        }

        while (true)
        {
            var next = tiers.Where(t => t.Rank > current.Rank).OrderBy(t => t.Rank).FirstOrDefault();
            if (next is null) break;
            var (spend, count) = await QualifyingAsync(member.Id, next.QualificationMonths, ct);
            if (!Meets(next, spend, count)) break;

            _db.MemberTierHistories.Add(new MemberTierHistory
            {
                MemberId = member.Id, PreviousTierId = current.Id, MembershipTierId = next.Id,
                QualifyingSpend = spend, QualifyingTransactions = count,
                Reason = $"Reached {next.NameEn}: spend KWD {spend:0.###}, {count} purchases."
            });
            member.MembershipTierId = next.Id;
            member.TierUpgradedAt = DateTime.UtcNow;
            _db.Notifications.Add(new Notification
            {
                MemberId = member.Id, Channel = NotificationChannel.InApp,
                Title = $"Welcome to {next.NameEn}",
                Body = next.UpgradeBonusPoints > 0
                    ? $"You reached the {next.NameEn} level. {next.UpgradeBonusPoints:N0} bonus points were added to your wallet."
                    : $"You reached the {next.NameEn} level."
            });
            changed = true;
            current = next;

            if (next.UpgradeBonusPoints > 0)
            {
                var setting = await RequirePointSettingAsync(DateTime.UtcNow, ct);
                await _ledger.PostAsync(member.Id, LedgerEntryType.AdjustmentCredit, next.UpgradeBonusPoints,
                    referenceType: "TierUpgrade", referenceId: next.Id, description: $"{next.NameEn} level welcome bonus",
                    expiresAt: DateTime.UtcNow.AddMonths(setting.ExpiryMonths), ct: ct);
            }
        }

        if (changed) await _db.SaveChangesAsync(ct);
        return new TierUpgradeResult { Upgraded = current.Id != start.Id, From = start, To = current };
    }

    // ------------------------------------------------------------------ views

    public static TierDto ToDto(MembershipTier t) => new()
    {
        Id = t.Id, Code = t.Code, Rank = t.Rank, NameEn = t.NameEn, NameAr = t.NameAr, ColorHex = t.ColorHex,
        MinQualifyingSpend = t.MinQualifyingSpend, MinTransactions = t.MinTransactions, QualificationMonths = t.QualificationMonths,
        EarnMultiplier = t.EarnMultiplier, RedeemBonusPercent = t.RedeemBonusPercent, UpgradeBonusPoints = t.UpgradeBonusPoints,
        BenefitsEn = t.BenefitsEn, BenefitsAr = t.BenefitsAr, IsActive = t.IsActive
    };

    /// <summary>Current level, what the next level needs, progress, and the history of level changes.</summary>
    public async Task<MemberTierDto> BuildMemberTierAsync(Member member, CancellationToken ct)
    {
        var tiers = await ActiveTiersAsync(ct);
        var current = await TierOfAsync(member, ct);
        var next = tiers.Where(t => t.Rank > current.Rank).OrderBy(t => t.Rank).FirstOrDefault();

        var dto = new MemberTierDto { Current = ToDto(current), Next = next is null ? null : ToDto(next), UpgradedAt = member.TierUpgradedAt };
        dto.Tiers = tiers.Select(ToDto).ToList();

        var window = next?.QualificationMonths ?? current.QualificationMonths;
        var (spend, count) = await QualifyingAsync(member.Id, window, ct);
        dto.QualifyingSpend = spend;
        dto.QualifyingTransactions = count;

        if (next is null)
        {
            dto.ProgressPercent = 100;
        }
        else
        {
            dto.SpendRemaining = Math.Max(0m, next.MinQualifyingSpend - spend);
            dto.TransactionsRemaining = Math.Max(0, next.MinTransactions - count);
            var parts = new List<decimal>();
            if (next.MinQualifyingSpend > 0) parts.Add(Math.Min(1m, spend / next.MinQualifyingSpend));
            if (next.MinTransactions > 0) parts.Add(Math.Min(1m, (decimal)count / next.MinTransactions));
            dto.ProgressPercent = parts.Count == 0 ? 100 : (int)Math.Floor(parts.Min() * 100m);
        }

        var names = await _db.MembershipTiers.AsNoTracking().ToDictionaryAsync(t => t.Id, t => t.NameEn, ct);
        var history = await _db.MemberTierHistories.AsNoTracking().Where(h => h.MemberId == member.Id)
            .OrderByDescending(h => h.CreatedAt).Take(20).ToListAsync(ct);
        dto.History = history.Select(h => new TierHistoryDto
        {
            Id = h.Id, FromTier = h.PreviousTierId.HasValue ? names.GetValueOrDefault(h.PreviousTierId.Value) : null,
            ToTier = names.GetValueOrDefault(h.MembershipTierId, ""), QualifyingSpend = h.QualifyingSpend,
            QualifyingTransactions = h.QualifyingTransactions, Reason = h.Reason, CreatedAt = h.CreatedAt
        }).ToList();
        return dto;
    }
}
