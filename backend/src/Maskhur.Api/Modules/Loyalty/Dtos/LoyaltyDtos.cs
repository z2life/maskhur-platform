// using System.ComponentModel.DataAnnotations;
// using Maskhur.Api.Common;

// namespace Maskhur.Api.Modules.Loyalty.Dtos;

// // ---------------- Earn / redeem rules and point settings ----------------

// public class EarnRuleRequestDto
// {
//     public Guid? BusinessId { get; set; }
//     /// <summary>The category the rule is written for. Leave empty for a fallback rule used when a product has no category.</summary>
//     public Guid? LoyaltyCategoryId { get; set; }
//     /// <summary>Older clients may send the category code or name instead of its id.</summary>
//     public string? Category { get; set; }
//     [Range(0, 100000)]
//     public decimal PointsPerCurrencyUnit { get; set; }
//     public DateTime EffectiveFrom { get; set; }
//     public DateTime? EffectiveTo { get; set; }
//     public bool IsActive { get; set; }
// }

// public class EarnRuleDto
// {
//     public Guid Id { get; set; }
//     public Guid? BusinessId { get; set; }
//     public Guid? LoyaltyCategoryId { get; set; }
//     public string? Category { get; set; }
//     public decimal PointsPerCurrencyUnit { get; set; }
//     public DateTime EffectiveFrom { get; set; }
//     public DateTime? EffectiveTo { get; set; }
//     public bool IsActive { get; set; }
// }

// public class RedeemRuleRequestDto
// {
//     public Guid? BusinessId { get; set; }
//     [Range(0, int.MaxValue)]
//     public int MinPoints { get; set; }
//     [Range(0, 100)]
//     public decimal MaxPercentOfBill { get; set; }
//     public DateTime EffectiveFrom { get; set; }
//     public DateTime? EffectiveTo { get; set; }
//     public bool IsActive { get; set; }
// }

// public class RedeemRuleDto
// {
//     public Guid Id { get; set; }
//     public Guid? BusinessId { get; set; }
//     public int MinPoints { get; set; }
//     public decimal MaxPercentOfBill { get; set; }
//     public DateTime EffectiveFrom { get; set; }
//     public DateTime? EffectiveTo { get; set; }
//     public bool IsActive { get; set; }
// }

// public class PointSettingRequestDto
// {
//     [Range(0.0001, 1000)]
//     public decimal PointValue { get; set; }
//     [Range(0, 365)]
//     public int PendingDays { get; set; }
//     [Range(1, 120)]
//     public int ExpiryMonths { get; set; }
//     public DateTime EffectiveFrom { get; set; }
// }

// public class PointSettingDto
// {
//     public Guid Id { get; set; }
//     public decimal PointValue { get; set; }
//     public int PendingDays { get; set; }
//     public int ExpiryMonths { get; set; }
//     public DateTime EffectiveFrom { get; set; }
// }

// public class LoyaltyRulesDto
// {
//     public List<EarnRuleDto> EarnRules { get; set; } = new();
//     public List<RedeemRuleDto> RedeemRules { get; set; } = new();
//     public PointSettingDto? PointSetting { get; set; }
//     public List<LoyaltyCategoryDto> Categories { get; set; } = new();
//     public List<TierDto> Tiers { get; set; } = new();
// }

// // ---------------- Categories ----------------

// public class LoyaltyCategoryRequestDto
// {
//     [Required, MaxLength(40)]
//     public string Code { get; set; } = string.Empty;
//     [Required, MaxLength(100)]
//     public string NameEn { get; set; } = string.Empty;
//     [Required, MaxLength(100)]
//     public string NameAr { get; set; } = string.Empty;
//     [MaxLength(500)]
//     public string? CodePrefixes { get; set; }
//     [MaxLength(4000)]
//     public string? NameKeywords { get; set; }
//     public int SortOrder { get; set; }
//     public bool IsActive { get; set; } = true;
// }

// public class LoyaltyCategoryDto
// {
//     public Guid Id { get; set; }
//     public string Code { get; set; } = string.Empty;
//     public string NameEn { get; set; } = string.Empty;
//     public string NameAr { get; set; } = string.Empty;
//     public string? CodePrefixes { get; set; }
//     public string? NameKeywords { get; set; }
//     public int SortOrder { get; set; }
//     public bool IsActive { get; set; }
//     public int ProductCount { get; set; }
// }

// public class ApplyRulesResultDto
// {
//     public int Checked { get; set; }
//     public int Assigned { get; set; }
//     public int StillWithoutCategory { get; set; }
//     public Dictionary<string, int> ByCategory { get; set; } = new();
// }

// // ---------------- Tiers (card levels) ----------------

// public class TierRequestDto
// {
//     [Required, MaxLength(100)]
//     public string NameEn { get; set; } = string.Empty;
//     [Required, MaxLength(100)]
//     public string NameAr { get; set; } = string.Empty;
//     [RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = "Colour must look like #1D4ED8.")]
//     public string ColorHex { get; set; } = "#1D4ED8";
//     [Range(0, 100000000)]
//     public decimal MinQualifyingSpend { get; set; }
//     [Range(0, 1000000)]
//     public int MinTransactions { get; set; }
//     [Range(0, 120)]
//     public int QualificationMonths { get; set; }
//     [Range(1, 20)]
//     public decimal EarnMultiplier { get; set; } = 1m;
//     [Range(0, 100)]
//     public decimal RedeemBonusPercent { get; set; }
//     [Range(0, 100000000)]
//     public long UpgradeBonusPoints { get; set; }
//     [MaxLength(4000)]
//     public string? BenefitsEn { get; set; }
//     [MaxLength(4000)]
//     public string? BenefitsAr { get; set; }
//     public bool IsActive { get; set; } = true;
// }

// public class TierDto
// {
//     public Guid Id { get; set; }
//     public string Code { get; set; } = string.Empty;
//     public int Rank { get; set; }
//     public string NameEn { get; set; } = string.Empty;
//     public string NameAr { get; set; } = string.Empty;
//     public string ColorHex { get; set; } = string.Empty;
//     public decimal MinQualifyingSpend { get; set; }
//     public int MinTransactions { get; set; }
//     public int QualificationMonths { get; set; }
//     public decimal EarnMultiplier { get; set; }
//     public decimal RedeemBonusPercent { get; set; }
//     public long UpgradeBonusPoints { get; set; }
//     public string? BenefitsEn { get; set; }
//     public string? BenefitsAr { get; set; }
//     public bool IsActive { get; set; }
// }

// public class TierHistoryDto
// {
//     public Guid Id { get; set; }
//     public string? FromTier { get; set; }
//     public string ToTier { get; set; } = string.Empty;
//     public decimal QualifyingSpend { get; set; }
//     public int QualifyingTransactions { get; set; }
//     public string? Reason { get; set; }
//     public DateTime CreatedAt { get; set; }
// }

// /// <summary>Where a member stands: current level, what the next level needs, and how far along they are.</summary>
// public class MemberTierDto
// {
//     public TierDto Current { get; set; } = new();
//     public TierDto? Next { get; set; }
//     /// <summary>Net spend counted towards the next level (window of the next level).</summary>
//     public decimal QualifyingSpend { get; set; }
//     public int QualifyingTransactions { get; set; }
//     public decimal SpendRemaining { get; set; }
//     public int TransactionsRemaining { get; set; }
//     /// <summary>0-100. The smaller of the spend and transaction progress, so it only reaches 100 when both are met.</summary>
//     public int ProgressPercent { get; set; }
//     public DateTime? UpgradedAt { get; set; }
//     public List<TierDto> Tiers { get; set; } = new();
//     public List<TierHistoryDto> History { get; set; } = new();
// }

// // ---------------- Product code -> category ----------------

// public class ProductRequestDto
// {
//     [Required, MaxLength(100)]
//     public string ProductCode { get; set; } = string.Empty;
//     [MaxLength(200)]
//     public string? Name { get; set; }
//     public Guid? LoyaltyCategoryId { get; set; }
//     public Guid? BusinessId { get; set; }
//     [Range(0, 100000000)]
//     public decimal? SalePrice { get; set; }
//     public bool IsActive { get; set; } = true;
//     /// <summary>Import only: category code or name (English or Arabic) from the sheet. Ignored when LoyaltyCategoryId is set.</summary>
//     [MaxLength(200)]
//     public string? CategoryName { get; set; }
// }

// public class ProductDto
// {
//     public Guid Id { get; set; }
//     public string ProductCode { get; set; } = string.Empty;
//     public string Name { get; set; } = string.Empty;
//     public Guid? LoyaltyCategoryId { get; set; }
//     public string? CategoryName { get; set; }
//     public Guid? BusinessId { get; set; }
//     public string? ExternalCategory { get; set; }
//     public string? Source { get; set; }
//     public decimal? SalePrice { get; set; }
//     public bool IsActive { get; set; }
//     /// <summary>True when this code was sold and the sale was not refunded.</summary>
//     public bool Sold { get; set; }
//     public string? SoldOnReceipt { get; set; }
// }

// /// <summary>What the cashier screen needs when a product code is typed or scanned.</summary>
// public class PosProductDto
// {
//     public string ProductCode { get; set; } = string.Empty;
//     public string Name { get; set; } = string.Empty;
//     public decimal? SalePrice { get; set; }
//     public string? CategoryName { get; set; }
//     /// <summary>False when this code was already sold and not refunded. The POS must not add it to a bill.</summary>
//     public bool Available { get; set; } = true;
//     public string? SoldOnReceipt { get; set; }
// }

// public class ProductQuery : PagedQuery
// {
//     /// <summary>true = only products that still have no category.</summary>
//     public bool? Unmapped { get; set; }
//     public Guid? LoyaltyCategoryId { get; set; }
//     public Guid? BusinessId { get; set; }
// }

// public class BulkProductsRequestDto
// {
//     public List<ProductRequestDto> Items { get; set; } = new();
// }

// public class BulkProductsResultDto
// {
//     public int Created { get; set; }
//     public int Updated { get; set; }
//     /// <summary>Imported rows that matched a category (by sheet column or by code prefix / name words).</summary>
//     public int Mapped { get; set; }
//     public int Unmapped { get; set; }
//     public List<string> Errors { get; set; } = new();
// }

// public class ProductSummaryDto
// {
//     public int Total { get; set; }
//     public int Mapped { get; set; }
//     public int Unmapped { get; set; }
//     public List<ProductCategoryCountDto> ByCategory { get; set; } = new();
// }

// public class ProductCategoryCountDto
// {
//     public Guid? LoyaltyCategoryId { get; set; }
//     public string Name { get; set; } = string.Empty;
//     public int Count { get; set; }
// }

// /// <summary>Public programme facts for the website calculator and FAQ.</summary>
// public class PublicProgrammeDto
// {
//     /// <summary>Money value of one point (e.g. 0.001 = 1,000 points per 1 unit of currency).</summary>
//     public decimal PointValue { get; set; }
//     public int PendingDays { get; set; }
//     public int ExpiryMonths { get; set; }
//     public int MinRedeemPoints { get; set; }
// }


using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Loyalty.Dtos;

// ---------------- Earn / redeem rules and point settings ----------------

public class EarnRuleRequestDto
{
    public Guid? BusinessId { get; set; }
    /// <summary>The category the rule is written for. Leave empty for a fallback rule used when a product has no category.</summary>
    public Guid? LoyaltyCategoryId { get; set; }
    /// <summary>Older clients may send the category code or name instead of its id.</summary>
    public string? Category { get; set; }
    [Range(0, 100000)]
    public decimal PointsPerCurrencyUnit { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public bool IsActive { get; set; }
}

public class EarnRuleDto
{
    public Guid Id { get; set; }
    public Guid? BusinessId { get; set; }
    public Guid? LoyaltyCategoryId { get; set; }
    public string? Category { get; set; }
    public decimal PointsPerCurrencyUnit { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public bool IsActive { get; set; }
}

public class RedeemRuleRequestDto
{
    public Guid? BusinessId { get; set; }
    [Range(0, int.MaxValue)]
    public int MinPoints { get; set; }
    [Range(0, 100)]
    public decimal MaxPercentOfBill { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public bool IsActive { get; set; }
}

public class RedeemRuleDto
{
    public Guid Id { get; set; }
    public Guid? BusinessId { get; set; }
    public int MinPoints { get; set; }
    public decimal MaxPercentOfBill { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public bool IsActive { get; set; }
}

public class PointSettingRequestDto
{
    [Range(0.0001, 1000)]
    public decimal PointValue { get; set; }
    [Range(0, 365)]
    public int PendingDays { get; set; }
    [Range(1, 120)]
    public int ExpiryMonths { get; set; }
    public DateTime EffectiveFrom { get; set; }
}

public class PointSettingDto
{
    public Guid Id { get; set; }
    public decimal PointValue { get; set; }
    public int PendingDays { get; set; }
    public int ExpiryMonths { get; set; }
    public DateTime EffectiveFrom { get; set; }
}

public class LoyaltyRulesDto
{
    public List<EarnRuleDto> EarnRules { get; set; } = new();
    public List<RedeemRuleDto> RedeemRules { get; set; } = new();
    public PointSettingDto? PointSetting { get; set; }
    public List<LoyaltyCategoryDto> Categories { get; set; } = new();
    public List<TierDto> Tiers { get; set; } = new();
}

// ---------------- Categories ----------------

public class LoyaltyCategoryRequestDto
{
    [Required, MaxLength(40)]
    public string Code { get; set; } = string.Empty;
    [Required, MaxLength(100)]
    public string NameEn { get; set; } = string.Empty;
    [Required, MaxLength(100)]
    public string NameAr { get; set; } = string.Empty;
    [MaxLength(500)]
    public string? CodePrefixes { get; set; }
    [MaxLength(4000)]
    public string? NameKeywords { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public class LoyaltyCategoryDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string? CodePrefixes { get; set; }
    public string? NameKeywords { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
    public int ProductCount { get; set; }
}

public class ApplyRulesResultDto
{
    public int Checked { get; set; }
    public int Assigned { get; set; }
    public int StillWithoutCategory { get; set; }
    public Dictionary<string, int> ByCategory { get; set; } = new();
}

// ---------------- Tiers (card levels) ----------------

public class TierRequestDto
{
    [Required, MaxLength(100)]
    public string NameEn { get; set; } = string.Empty;
    [Required, MaxLength(100)]
    public string NameAr { get; set; } = string.Empty;
    [RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = "Colour must look like #1D4ED8.")]
    public string ColorHex { get; set; } = "#1D4ED8";
    [Range(0, 100000000)]
    public decimal MinQualifyingSpend { get; set; }
    [Range(0, 1000000)]
    public int MinTransactions { get; set; }
    [Range(0, 120)]
    public int QualificationMonths { get; set; }
    [Range(1, 20)]
    public decimal EarnMultiplier { get; set; } = 1m;
    [Range(0, 100)]
    public decimal RedeemBonusPercent { get; set; }
    [Range(0, 100000000)]
    public long UpgradeBonusPoints { get; set; }
    [MaxLength(4000)]
    public string? BenefitsEn { get; set; }
    [MaxLength(4000)]
    public string? BenefitsAr { get; set; }
    public bool IsActive { get; set; } = true;
}

public class TierDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public int Rank { get; set; }
    public string NameEn { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string ColorHex { get; set; } = string.Empty;
    public decimal MinQualifyingSpend { get; set; }
    public int MinTransactions { get; set; }
    public int QualificationMonths { get; set; }
    public decimal EarnMultiplier { get; set; }
    public decimal RedeemBonusPercent { get; set; }
    public long UpgradeBonusPoints { get; set; }
    public string? BenefitsEn { get; set; }
    public string? BenefitsAr { get; set; }
    public bool IsActive { get; set; }
}

public class TierHistoryDto
{
    public Guid Id { get; set; }
    public string? FromTier { get; set; }
    public string ToTier { get; set; } = string.Empty;
    public decimal QualifyingSpend { get; set; }
    public int QualifyingTransactions { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>Where a member stands: current level, what the next level needs, and how far along they are.</summary>
public class MemberTierDto
{
    public TierDto Current { get; set; } = new();
    public TierDto? Next { get; set; }
    /// <summary>Net spend counted towards the next level (window of the next level).</summary>
    public decimal QualifyingSpend { get; set; }
    public int QualifyingTransactions { get; set; }
    public decimal SpendRemaining { get; set; }
    public int TransactionsRemaining { get; set; }
    /// <summary>0-100. The smaller of the spend and transaction progress, so it only reaches 100 when both are met.</summary>
    public int ProgressPercent { get; set; }
    public DateTime? UpgradedAt { get; set; }
    public List<TierDto> Tiers { get; set; } = new();
    public List<TierHistoryDto> History { get; set; } = new();
}

// ---------------- Product code -> category ----------------

public class ProductRequestDto
{
    [Required, MaxLength(100)]
    public string ProductCode { get; set; } = string.Empty;
    [MaxLength(200)]
    public string? Name { get; set; }
    public Guid? LoyaltyCategoryId { get; set; }
    public Guid? BusinessId { get; set; }
    [Range(0, 100000000)]
    public decimal? SalePrice { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>Import only: category code or name (English or Arabic) from the sheet. Ignored when LoyaltyCategoryId is set.</summary>
    [MaxLength(200)]
    public string? CategoryName { get; set; }
}

public class ProductDto
{
    public Guid Id { get; set; }
    public string ProductCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Guid? LoyaltyCategoryId { get; set; }
    public string? CategoryName { get; set; }
    public Guid? BusinessId { get; set; }
    public string? ExternalCategory { get; set; }
    public string? Source { get; set; }
    public decimal? SalePrice { get; set; }
    /// <summary>Pieces in stock (null = not known). 0 means sold out.</summary>
    public int? Stock { get; set; }
    public bool IsActive { get; set; }
    /// <summary>True when this code was sold and the sale was not refunded.</summary>
    public bool Sold { get; set; }
    public string? SoldOnReceipt { get; set; }
}

/// <summary>What the cashier screen needs when a product code is typed or scanned.</summary>
public class PosProductDto
{
    public string ProductCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal? SalePrice { get; set; }
    public string? CategoryName { get; set; }
    /// <summary>False when this code was already sold and not refunded. The POS must not add it to a bill.</summary>
    public bool Available { get; set; } = true;
    public string? SoldOnReceipt { get; set; }
}

public class ProductQuery : PagedQuery
{
    /// <summary>true = only products that still have no category.</summary>
    public bool? Unmapped { get; set; }
    public Guid? LoyaltyCategoryId { get; set; }
    public Guid? BusinessId { get; set; }
}

public class BulkProductsRequestDto
{
    public List<ProductRequestDto> Items { get; set; } = new();
}

public class BulkProductsResultDto
{
    public int Created { get; set; }
    public int Updated { get; set; }
    /// <summary>Imported rows that matched a category (by sheet column or by code prefix / name words).</summary>
    public int Mapped { get; set; }
    public int Unmapped { get; set; }
    public List<string> Errors { get; set; } = new();
}

public class ProductSummaryDto
{
    public int Total { get; set; }
    public int Mapped { get; set; }
    public int Unmapped { get; set; }
    public List<ProductCategoryCountDto> ByCategory { get; set; } = new();
}

public class ProductCategoryCountDto
{
    public Guid? LoyaltyCategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Count { get; set; }
}

/// <summary>Public programme facts for the website calculator and FAQ.</summary>
public class PublicProgrammeDto
{
    /// <summary>Money value of one point (e.g. 0.001 = 1,000 points per 1 unit of currency).</summary>
    public decimal PointValue { get; set; }
    public int PendingDays { get; set; }
    public int ExpiryMonths { get; set; }
    public int MinRedeemPoints { get; set; }
}