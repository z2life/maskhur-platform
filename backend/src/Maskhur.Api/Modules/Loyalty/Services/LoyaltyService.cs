// // using Maskhur.Api.Authorization;
// // using Maskhur.Api.Common;
// // using Maskhur.Api.Data;
// // using Maskhur.Api.Helpers;
// // using Maskhur.Api.Modules.Audit.Services;
// // using Maskhur.Api.Modules.Loyalty.Dtos;
// // using Maskhur.Api.Modules.Loyalty.Models;
// // using Microsoft.EntityFrameworkCore;

// // namespace Maskhur.Api.Modules.Loyalty.Services;

// // /// <summary>
// // /// Loyalty configuration: categories, earn and redeem rules, point values, card levels and the product list.
// // /// Writing is Super Admin only (the controller requires loyalty.manage, which only that role holds).
// // /// </summary>
// // public class LoyaltyService
// // {
// //     private readonly AppDbContext _db;
// //     private readonly CurrentUser _currentUser;
// //     private readonly AuditService _audit;
// //     private readonly LoyaltyEngine _engine;

// //     public LoyaltyService(AppDbContext db, CurrentUser currentUser, AuditService audit, LoyaltyEngine engine)
// //     {
// //         _db = db;
// //         _currentUser = currentUser;
// //         _audit = audit;
// //         _engine = engine;
// //     }

// //     // ------------------------------------------------------------------ rules overview

// //     // GET /api/v1/admin/loyalty/rules
// //     public async Task<LoyaltyRulesDto> GetRules(CancellationToken ct)
// //     {
// //         var categories = await ListCategories(ct);
// //         var names = categories.ToDictionary(c => c.Id, c => c.NameEn);
// //         var earn = await _db.EarnRules.AsNoTracking().OrderByDescending(r => r.EffectiveFrom).ToListAsync(ct);
// //         var dto = new LoyaltyRulesDto
// //         {
// //             Categories = categories,
// //             EarnRules = earn.Select(r => ToDto(r, names)).ToList(),
// //             RedeemRules = await GetRedeemRules(ct),
// //             Tiers = await ListTiers(ct)
// //         };
// //         var now = DateTime.UtcNow;
// //         var setting = await _db.PointSettings.AsNoTracking().Where(p => p.EffectiveFrom <= now)
// //                           .OrderByDescending(p => p.EffectiveFrom).FirstOrDefaultAsync(ct)
// //                       ?? await _db.PointSettings.AsNoTracking().OrderBy(p => p.EffectiveFrom).FirstOrDefaultAsync(ct);
// //         dto.PointSetting = setting is null ? null : SettingDto(setting);
// //         return dto;
// //     }

// //     private static EarnRuleDto ToDto(EarnRule r, IDictionary<Guid, string> categoryNames) => new()
// //     {
// //         Id = r.Id, BusinessId = r.BusinessId, LoyaltyCategoryId = r.LoyaltyCategoryId,
// //         Category = r.LoyaltyCategoryId.HasValue && categoryNames.TryGetValue(r.LoyaltyCategoryId.Value, out var n) ? n : r.Category,
// //         PointsPerCurrencyUnit = r.PointsPerCurrencyUnit, EffectiveFrom = r.EffectiveFrom, EffectiveTo = r.EffectiveTo, IsActive = r.IsActive
// //     };

// //     private static PointSettingDto SettingDto(PointSetting s) => new()
// //     {
// //         Id = s.Id, PointValue = s.PointValue, PendingDays = s.PendingDays, ExpiryMonths = s.ExpiryMonths, EffectiveFrom = s.EffectiveFrom
// //     };

// //     private static RedeemRuleDto RedeemDto(RedeemRule r) => new()
// //     {
// //         Id = r.Id, BusinessId = r.BusinessId, MinPoints = r.MinPoints, MaxPercentOfBill = r.MaxPercentOfBill,
// //         EffectiveFrom = r.EffectiveFrom, EffectiveTo = r.EffectiveTo, IsActive = r.IsActive
// //     };

// //     // ------------------------------------------------------------------ earn rules

// //     // POST /api/v1/admin/loyalty/earn-rules
// //     public async Task<EarnRuleDto> CreateEarnRule(EarnRuleRequestDto request, CancellationToken ct)
// //     {
// //         var rule = new EarnRule();
// //         await Apply(rule, request, ct);
// //         _db.EarnRules.Add(rule);
// //         await _db.SaveChangesAsync(ct);
// //         await _audit.LogAsync("loyalty.earn_rule_created", nameof(EarnRule), rule.Id, null, request, ct);
// //         return await EarnDto(rule, ct);
// //     }

// //     // PUT /api/v1/admin/loyalty/earn-rules/{id}
// //     public async Task<EarnRuleDto> UpdateEarnRule(Guid id, EarnRuleRequestDto request, CancellationToken ct)
// //     {
// //         var rule = await _db.EarnRules.FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundException("Earn rule not found.");
// //         var before = new { rule.LoyaltyCategoryId, rule.PointsPerCurrencyUnit, rule.IsActive, rule.EffectiveFrom, rule.EffectiveTo };
// //         await Apply(rule, request, ct);
// //         await _db.SaveChangesAsync(ct);
// //         await _audit.LogAsync("loyalty.earn_rule_updated", nameof(EarnRule), rule.Id, before, request, ct);
// //         return await EarnDto(rule, ct);
// //     }

// //     private async Task<EarnRuleDto> EarnDto(EarnRule rule, CancellationToken ct)
// //     {
// //         var names = await _db.LoyaltyCategories.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.NameEn, ct);
// //         return ToDto(rule, names);
// //     }

// //     private async Task Apply(EarnRule rule, EarnRuleRequestDto r, CancellationToken ct)
// //     {
// //         if (r.EffectiveTo.HasValue && r.EffectiveTo < r.EffectiveFrom) throw new BadRequestException("The end date must be after the start date.");
// //         if (r.BusinessId.HasValue && !await _db.Businesses.AnyAsync(b => b.Id == r.BusinessId, ct)) throw new BadRequestException("Business not found.");

// //         LoyaltyCategory? category = null;
// //         if (r.LoyaltyCategoryId.HasValue)
// //         {
// //             category = await _db.LoyaltyCategories.FirstOrDefaultAsync(c => c.Id == r.LoyaltyCategoryId, ct)
// //                        ?? throw new BadRequestException("Category not found.");
// //         }
// //         else if (!string.IsNullOrWhiteSpace(r.Category))
// //         {
// //             var key = r.Category.Trim();
// //             category = await _db.LoyaltyCategories.FirstOrDefaultAsync(c => c.Code == key || c.NameEn == key || c.NameAr == key, ct)
// //                        ?? throw new BadRequestException($"Category '{key}' does not exist. Create it first.");
// //         }

// //         rule.BusinessId = r.BusinessId;
// //         rule.LoyaltyCategoryId = category?.Id;
// //         rule.Category = category?.NameEn;
// //         rule.PointsPerCurrencyUnit = r.PointsPerCurrencyUnit;
// //         rule.EffectiveFrom = r.EffectiveFrom == default ? DateTime.UtcNow : r.EffectiveFrom;
// //         rule.EffectiveTo = r.EffectiveTo;
// //         rule.IsActive = r.IsActive;
// //     }

// //     // ------------------------------------------------------------------ redeem rules

// //     // GET /api/v1/admin/loyalty/redeem-rules
// //     public async Task<List<RedeemRuleDto>> GetRedeemRules(CancellationToken ct) =>
// //         (await _db.RedeemRules.AsNoTracking().OrderByDescending(r => r.EffectiveFrom).ToListAsync(ct)).Select(RedeemDto).ToList();

// //     // POST /api/v1/admin/loyalty/redeem-rules
// //     public async Task<RedeemRuleDto> CreateRedeemRule(RedeemRuleRequestDto request, CancellationToken ct)
// //     {
// //         var rule = new RedeemRule();
// //         await Apply(rule, request, ct);
// //         _db.RedeemRules.Add(rule);
// //         await _db.SaveChangesAsync(ct);
// //         await _audit.LogAsync("loyalty.redeem_rule_created", nameof(RedeemRule), rule.Id, null, request, ct);
// //         return RedeemDto(rule);
// //     }

// //     // PUT /api/v1/admin/loyalty/redeem-rules/{id}
// //     public async Task<RedeemRuleDto> UpdateRedeemRule(Guid id, RedeemRuleRequestDto request, CancellationToken ct)
// //     {
// //         var rule = await _db.RedeemRules.FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundException("Redeem rule not found.");
// //         var before = RedeemDto(rule);
// //         await Apply(rule, request, ct);
// //         await _db.SaveChangesAsync(ct);
// //         await _audit.LogAsync("loyalty.redeem_rule_updated", nameof(RedeemRule), rule.Id, before, request, ct);
// //         return RedeemDto(rule);
// //     }

// //     private async Task Apply(RedeemRule rule, RedeemRuleRequestDto r, CancellationToken ct)
// //     {
// //         if (r.EffectiveTo.HasValue && r.EffectiveTo < r.EffectiveFrom) throw new BadRequestException("The end date must be after the start date.");
// //         if (r.BusinessId.HasValue && !await _db.Businesses.AnyAsync(b => b.Id == r.BusinessId, ct)) throw new BadRequestException("Business not found.");
// //         rule.BusinessId = r.BusinessId;
// //         rule.MinPoints = r.MinPoints;
// //         rule.MaxPercentOfBill = r.MaxPercentOfBill;
// //         rule.EffectiveFrom = r.EffectiveFrom == default ? DateTime.UtcNow : r.EffectiveFrom;
// //         rule.EffectiveTo = r.EffectiveTo;
// //         rule.IsActive = r.IsActive;
// //     }

// //     // ------------------------------------------------------------------ point settings

// //     // GET /api/v1/admin/loyalty/point-settings
// //     public async Task<PointSettingDto> GetPointSettings(CancellationToken ct)
// //     {
// //         var now = DateTime.UtcNow;
// //         var s = await _db.PointSettings.AsNoTracking().Where(p => p.EffectiveFrom <= now).OrderByDescending(p => p.EffectiveFrom).FirstOrDefaultAsync(ct)
// //                 ?? await _db.PointSettings.AsNoTracking().OrderBy(p => p.EffectiveFrom).FirstOrDefaultAsync(ct)
// //                 ?? throw new NotFoundException("Point settings have not been created yet.");
// //         return SettingDto(s);
// //     }

// //     // PUT /api/v1/admin/loyalty/point-settings
// //     // Each change is a new row, so points earned or redeemed under an older value keep that value in the records.
// //     public async Task<PointSettingDto> UpdatePointSettings(PointSettingRequestDto request, CancellationToken ct)
// //     {
// //         var before = await _db.PointSettings.AsNoTracking().OrderByDescending(p => p.EffectiveFrom).FirstOrDefaultAsync(ct);
// //         var from = request.EffectiveFrom == default || request.EffectiveFrom < DateTime.UtcNow ? DateTime.UtcNow : request.EffectiveFrom;
// //         var s = new PointSetting { PointValue = request.PointValue, PendingDays = request.PendingDays, ExpiryMonths = request.ExpiryMonths, EffectiveFrom = from };
// //         _db.PointSettings.Add(s);
// //         await _db.SaveChangesAsync(ct);
// //         await _audit.LogAsync("loyalty.point_settings_changed", nameof(PointSetting), s.Id, before, request, ct);
// //         return SettingDto(s);
// //     }

// //     // ------------------------------------------------------------------ categories

// //     // GET /api/v1/admin/loyalty/categories
// //     public async Task<List<LoyaltyCategoryDto>> ListCategories(CancellationToken ct)
// //     {
// //         var counts = await _db.LoyaltyProducts.AsNoTracking().Where(p => p.LoyaltyCategoryId != null)
// //             .GroupBy(p => p.LoyaltyCategoryId!.Value).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
// //         var items = await _db.LoyaltyCategories.AsNoTracking().OrderBy(c => c.SortOrder).ThenBy(c => c.NameEn).ToListAsync(ct);
// //         return items.Select(c => new LoyaltyCategoryDto
// //         {
// //             Id = c.Id, Code = c.Code, NameEn = c.NameEn, NameAr = c.NameAr, CodePrefixes = c.CodePrefixes, NameKeywords = c.NameKeywords, SortOrder = c.SortOrder, IsActive = c.IsActive,
// //             ProductCount = counts.GetValueOrDefault(c.Id)
// //         }).ToList();
// //     }

// //     /// <summary>Category names must be unique, and one code prefix may belong to only one category (otherwise the product category would be a guess).</summary>
// //     private async Task CheckCategoryDuplicates(LoyaltyCategoryRequestDto request, Guid? selfId, CancellationToken ct)
// //     {
// //         var en = request.NameEn.Trim(); var ar = request.NameAr.Trim();
// //         if (await _db.LoyaltyCategories.AnyAsync(c => c.NameEn == en && c.Id != selfId, ct)) throw new ConflictException("A category with this English name already exists.");
// //         if (ar.Length > 0 && await _db.LoyaltyCategories.AnyAsync(c => c.NameAr == ar && c.Id != selfId, ct)) throw new ConflictException("A category with this Arabic name already exists.");
// //         var mine = CategoryMatcher.Split(request.CodePrefixes ?? string.Empty).Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
// //         var dupInside = mine.GroupBy(x => x, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
// //         if (dupInside is not null) throw new ConflictException($"The code prefix {dupInside.Key} is written twice in this category.");
// //         if (mine.Count == 0) return;
// //         var others = await _db.LoyaltyCategories.AsNoTracking().Where(c => c.Id != selfId && c.CodePrefixes != null).Select(c => new { c.NameEn, c.CodePrefixes }).ToListAsync(ct);
// //         foreach (var o in others)
// //             foreach (var pfx in CategoryMatcher.Split(o.CodePrefixes!))
// //                 if (mine.Contains(pfx.Trim(), StringComparer.OrdinalIgnoreCase))
// //                     throw new ConflictException($"The code prefix {pfx.Trim()} already belongs to category {o.NameEn}. A prefix can be in only one category.");
// //     }

// //     // POST /api/v1/admin/loyalty/categories
// //     public async Task<LoyaltyCategoryDto> CreateCategory(LoyaltyCategoryRequestDto request, CancellationToken ct)
// //     {
// //         var code = request.Code.Trim().ToUpperInvariant();
// //         if (await _db.LoyaltyCategories.AnyAsync(c => c.Code == code, ct)) throw new ConflictException("A category with this code already exists.");
// //         await CheckCategoryDuplicates(request, null, ct);
// //         var c = new LoyaltyCategory { Code = code, NameEn = request.NameEn.Trim(), NameAr = request.NameAr.Trim(), CodePrefixes = Clean(request.CodePrefixes), NameKeywords = Clean(request.NameKeywords), SortOrder = request.SortOrder, IsActive = request.IsActive };
// //         _db.LoyaltyCategories.Add(c);
// //         await _db.SaveChangesAsync(ct);
// //         await _audit.LogAsync("loyalty.category_created", nameof(LoyaltyCategory), c.Id, null, request, ct);
// //         return new LoyaltyCategoryDto { Id = c.Id, Code = c.Code, NameEn = c.NameEn, NameAr = c.NameAr, CodePrefixes = c.CodePrefixes, NameKeywords = c.NameKeywords, SortOrder = c.SortOrder, IsActive = c.IsActive };
// //     }

// //     // PUT /api/v1/admin/loyalty/categories/{id}
// //     public async Task<LoyaltyCategoryDto> UpdateCategory(Guid id, LoyaltyCategoryRequestDto request, CancellationToken ct)
// //     {
// //         var c = await _db.LoyaltyCategories.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Category not found.");
// //         var code = request.Code.Trim().ToUpperInvariant();
// //         if (await _db.LoyaltyCategories.AnyAsync(x => x.Code == code && x.Id != id, ct)) throw new ConflictException("A category with this code already exists.");
// //         await CheckCategoryDuplicates(request, id, ct);
// //         var before = new { c.Code, c.NameEn, c.NameAr, c.IsActive };
// //         c.Code = code; c.NameEn = request.NameEn.Trim(); c.NameAr = request.NameAr.Trim(); c.CodePrefixes = Clean(request.CodePrefixes); c.NameKeywords = Clean(request.NameKeywords); c.SortOrder = request.SortOrder; c.IsActive = request.IsActive;
// //         // Keep the name copied onto earn rules in step with the category.
// //         foreach (var r in await _db.EarnRules.Where(r => r.LoyaltyCategoryId == id).ToListAsync(ct)) r.Category = c.NameEn;
// //         await _db.SaveChangesAsync(ct);
// //         await _audit.LogAsync("loyalty.category_updated", nameof(LoyaltyCategory), c.Id, before, request, ct);
// //         return new LoyaltyCategoryDto
// //         {
// //             Id = c.Id, Code = c.Code, NameEn = c.NameEn, NameAr = c.NameAr, CodePrefixes = c.CodePrefixes, NameKeywords = c.NameKeywords, SortOrder = c.SortOrder, IsActive = c.IsActive,
// //             ProductCount = await _db.LoyaltyProducts.CountAsync(p => p.LoyaltyCategoryId == id, ct)
// //         };
// //     }

// //     // ------------------------------------------------------------------ card levels

// //     // GET /api/v1/admin/loyalty/tiers
// //     public async Task<List<TierDto>> ListTiers(CancellationToken ct) =>
// //         (await _db.MembershipTiers.AsNoTracking().OrderBy(t => t.Rank).ToListAsync(ct)).Select(LoyaltyEngine.ToDto).ToList();

// //     // GET /api/v1/loyalty/tiers  (public)
// //     public async Task<List<TierDto>> ListPublicTiers(CancellationToken ct) =>
// //         (await _engine.ActiveTiersAsync(ct)).Select(LoyaltyEngine.ToDto).ToList();

// //     // GET /api/v1/loyalty/programme (anonymous)
// //     public async Task<PublicProgrammeDto> GetPublicProgramme(CancellationToken ct)
// //     {
// //         var now = DateTime.UtcNow;
// //         var setting = await _db.PointSettings.AsNoTracking().Where(p => p.EffectiveFrom <= now).OrderByDescending(p => p.EffectiveFrom).FirstOrDefaultAsync(ct)
// //                       ?? await _db.PointSettings.AsNoTracking().OrderBy(p => p.EffectiveFrom).FirstOrDefaultAsync(ct);
// //         var rule = await _db.RedeemRules.AsNoTracking().Where(r => r.IsActive && r.BusinessId == null && r.EffectiveFrom <= now && (r.EffectiveTo == null || r.EffectiveTo >= now))
// //             .OrderByDescending(r => r.EffectiveFrom).FirstOrDefaultAsync(ct);
// //         return new PublicProgrammeDto { PointValue = setting?.PointValue ?? 0, PendingDays = setting?.PendingDays ?? 0, ExpiryMonths = setting?.ExpiryMonths ?? 0, MinRedeemPoints = rule?.MinPoints ?? 0 };
// //     }

// //     // PUT /api/v1/admin/loyalty/tiers/{id}
// //     public async Task<TierDto> UpdateTier(Guid id, TierRequestDto request, CancellationToken ct)
// //     {
// //         var tiers = await _db.MembershipTiers.OrderBy(t => t.Rank).ToListAsync(ct);
// //         var tier = tiers.FirstOrDefault(t => t.Id == id) ?? throw new NotFoundException("Level not found.");
// //         var prev = tiers.LastOrDefault(t => t.Rank < tier.Rank);
// //         var next = tiers.FirstOrDefault(t => t.Rank > tier.Rank);

// //         if (tier.Rank == 1)
// //         {
// //             if (!request.IsActive) throw new BadRequestException("The first level cannot be switched off: every new member starts on it.");
// //             request.MinQualifyingSpend = 0; request.MinTransactions = 0; request.QualificationMonths = 0;
// //         }
// //         else
// //         {
// //             if (request.MinQualifyingSpend <= 0 && request.MinTransactions <= 0)
// //                 throw new BadRequestException($"{tier.Code} needs at least one condition (spend or purchases), otherwise every member would move up straight away.");
// //             if (prev is not null && (request.MinQualifyingSpend < prev.MinQualifyingSpend || request.MinTransactions < prev.MinTransactions))
// //                 throw new BadRequestException($"{tier.Code} cannot ask for less than {prev.Code}.");
// //             if (next is not null && (next.MinQualifyingSpend > 0 && request.MinQualifyingSpend > next.MinQualifyingSpend ||
// //                                      next.MinTransactions > 0 && request.MinTransactions > next.MinTransactions))
// //                 throw new BadRequestException($"{tier.Code} cannot ask for more than {next.Code}.");
// //         }
// //         if (prev is not null && request.EarnMultiplier < prev.EarnMultiplier)
// //             throw new BadRequestException($"{tier.Code} must earn at least as many points as {prev.Code}.");

// //         var tn = request.NameEn.Trim();
// //         if (tiers.Any(t => t.Id != id && string.Equals(t.NameEn, tn, StringComparison.OrdinalIgnoreCase))) throw new ConflictException("Another level already has this name.");
// //         var before = ToTierSnapshot(tier);
// //         tier.NameEn = request.NameEn.Trim(); tier.NameAr = request.NameAr.Trim(); tier.ColorHex = request.ColorHex;
// //         tier.MinQualifyingSpend = request.MinQualifyingSpend; tier.MinTransactions = request.MinTransactions; tier.QualificationMonths = request.QualificationMonths;
// //         tier.EarnMultiplier = request.EarnMultiplier; tier.RedeemBonusPercent = request.RedeemBonusPercent; tier.UpgradeBonusPoints = request.UpgradeBonusPoints;
// //         tier.BenefitsEn = request.BenefitsEn; tier.BenefitsAr = request.BenefitsAr; tier.IsActive = request.IsActive;
// //         await _db.SaveChangesAsync(ct);
// //         await _audit.LogAsync("loyalty.tier_updated", nameof(MembershipTier), tier.Id, before, request, ct);
// //         return LoyaltyEngine.ToDto(tier);
// //     }

// //     private static object ToTierSnapshot(MembershipTier t) => new
// //     {
// //         t.Code, t.MinQualifyingSpend, t.MinTransactions, t.QualificationMonths, t.EarnMultiplier, t.RedeemBonusPercent, t.UpgradeBonusPoints, t.IsActive
// //     };

// //     // POST /api/v1/admin/loyalty/tiers/reevaluate
// //     /// <summary>Run after changing the conditions: moves up everyone who already meets the new ones. Returns how many moved.</summary>
// //     public async Task<int> ReevaluateAllMembers(CancellationToken ct)
// //     {
// //         var ids = await _db.Members.AsNoTracking().Where(m => m.Status == MemberStatus.Active).Select(m => m.Id).ToListAsync(ct);
// //         var moved = 0;
// //         foreach (var id in ids)
// //         {
// //             await using var tx = await _db.Database.BeginTransactionAsync(ct);
// //             var member = await _db.Members.FirstAsync(m => m.Id == id, ct);
// //             var result = await _engine.EvaluateTierAsync(member, ct);
// //             await tx.CommitAsync(ct);
// //             if (result.Upgraded) moved++;
// //             _db.ChangeTracker.Clear();
// //         }
// //         await _audit.LogAsync("loyalty.tiers_reevaluated", nameof(MembershipTier), null, null, new { checkedMembers = ids.Count, moved }, ct);
// //         return moved;
// //     }

// //     // GET /api/v1/me/tier
// //     public async Task<MemberTierDto> GetMyTier(CancellationToken ct)
// //     {
// //         var member = await _db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == _currentUser.UserId, ct) ?? throw new NotFoundException("Member not found.");
// //         return await _engine.BuildMemberTierAsync(member, ct);
// //     }

// //     // GET /api/v1/admin/members/{id}/tier
// //     public async Task<MemberTierDto> GetMemberTier(Guid memberId, CancellationToken ct)
// //     {
// //         var member = await _db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == memberId, ct) ?? throw new NotFoundException("Member not found.");
// //         return await _engine.BuildMemberTierAsync(member, ct);
// //     }

// //     // ------------------------------------------------------------------ products (code -> category)

// //     // GET /api/v1/admin/loyalty/products
// //     public async Task<PagedResult<ProductDto>> ListProducts(ProductQuery query, CancellationToken ct)
// //     {
// //         var q = _db.LoyaltyProducts.AsNoTracking().AsQueryable();
// //         if (!string.IsNullOrWhiteSpace(query.Search))
// //         {
// //             var s = query.Search.Trim();
// //             q = q.Where(p => p.ProductCode.Contains(s) || p.Name.Contains(s));
// //         }
// //         if (query.Unmapped == true) q = q.Where(p => p.LoyaltyCategoryId == null);
// //         if (query.LoyaltyCategoryId.HasValue) q = q.Where(p => p.LoyaltyCategoryId == query.LoyaltyCategoryId);
// //         if (query.BusinessId.HasValue) q = q.Where(p => p.BusinessId == query.BusinessId);

// //         var page = await q.OrderBy(p => p.ProductCode).ToPagedAsync(query, ct);
// //         var names = await _db.LoyaltyCategories.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.NameEn, ct);
// //         var sold = await SoldReceipts(page.Items.Select(p => p.ProductCode), query.BusinessId, ct);
// //         return new PagedResult<ProductDto>
// //         {
// //             Page = page.Page, PageSize = page.PageSize, TotalCount = page.TotalCount,
// //             Items = page.Items.Select(p => { var d = ToDto(p, names); d.Sold = sold.ContainsKey(p.ProductCode); d.SoldOnReceipt = sold.GetValueOrDefault(p.ProductCode); return d; }).ToList()
// //         };
// //     }

// //     private static ProductDto ToDto(LoyaltyProduct p, IDictionary<Guid, string> names) => new()
// //     {
// //         Id = p.Id, ProductCode = p.ProductCode, Name = p.Name, LoyaltyCategoryId = p.LoyaltyCategoryId,
// //         CategoryName = p.LoyaltyCategoryId.HasValue && names.TryGetValue(p.LoyaltyCategoryId.Value, out var n) ? n : null,
// //         BusinessId = p.BusinessId, ExternalCategory = p.ExternalCategory, Source = p.Source?.ToString(), SalePrice = p.SalePrice, IsActive = p.IsActive
// //     };

// //     // POST /api/v1/admin/loyalty/products
// //     public async Task<ProductDto> CreateProduct(ProductRequestDto request, CancellationToken ct)
// //     {
// //         await ValidateProduct(request, ct);
// //         var code = request.ProductCode.Trim();
// //         if (await _db.LoyaltyProducts.AnyAsync(p => p.ProductCode == code && p.BusinessId == request.BusinessId, ct))
// //             throw new ConflictException("This product code is already in the list.");
// //         var p = new LoyaltyProduct
// //         {
// //             ProductCode = code, Name = request.Name?.Trim() ?? code, LoyaltyCategoryId = request.LoyaltyCategoryId,
// //             BusinessId = request.BusinessId, SalePrice = request.SalePrice, IsActive = request.IsActive
// //         };
// //         _db.LoyaltyProducts.Add(p);
// //         await _db.SaveChangesAsync(ct);
// //         await _audit.LogAsync("loyalty.product_created", nameof(LoyaltyProduct), p.Id, null, request, ct);
// //         return ToDto(p, await CategoryNames(ct));
// //     }

// //     // PUT /api/v1/admin/loyalty/products/{id}
// //     public async Task<ProductDto> UpdateProduct(Guid id, ProductRequestDto request, CancellationToken ct)
// //     {
// //         var p = await _db.LoyaltyProducts.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Product not found.");
// //         await ValidateProduct(request, ct);
// //         var code = request.ProductCode.Trim();
// //         if (await _db.LoyaltyProducts.AnyAsync(x => x.ProductCode == code && x.BusinessId == request.BusinessId && x.Id != id, ct))
// //             throw new ConflictException("This product code is already in the list.");
// //         var before = new { p.ProductCode, p.LoyaltyCategoryId, p.BusinessId, p.IsActive };
// //         p.ProductCode = code; p.Name = request.Name?.Trim() ?? p.Name; p.LoyaltyCategoryId = request.LoyaltyCategoryId;
// //         p.BusinessId = request.BusinessId; p.SalePrice = request.SalePrice; p.IsActive = request.IsActive;
// //         await _db.SaveChangesAsync(ct);
// //         await _audit.LogAsync("loyalty.product_updated", nameof(LoyaltyProduct), p.Id, before, request, ct);
// //         return ToDto(p, await CategoryNames(ct));
// //     }

// //     // GET /api/v1/pos/products/{code}
// //     /// <summary>Cashier screen: type or scan a product code and get its name, price and category. A product that belongs to the cashier's business wins over a shared one.</summary>
// //     public async Task<PosProductDto> PosProduct(string code, CancellationToken ct)
// //     {
// //         var c = (code ?? string.Empty).Trim();
// //         if (c.Length == 0) throw new BadRequestException("Enter a product code.");
// //         var business = _currentUser.BusinessId;
// //         var matches = await _db.LoyaltyProducts.AsNoTracking()
// //             .Where(p => p.IsActive && p.ProductCode == c && (p.BusinessId == null || p.BusinessId == business)).ToListAsync(ct);
// //         var p = matches.FirstOrDefault(x => x.BusinessId == business && business != null) ?? matches.FirstOrDefault()
// //                 ?? throw new NotFoundException("This product code is not in the product list.");
// //         var names = await CategoryNames(ct);
// //         var soldOn = await SoldReceipts(new[] { p.ProductCode }, p.BusinessId ?? business, ct);
// //         return new PosProductDto
// //         {
// //             ProductCode = p.ProductCode, Name = p.Name, SalePrice = p.SalePrice,
// //             CategoryName = p.LoyaltyCategoryId.HasValue && names.TryGetValue(p.LoyaltyCategoryId.Value, out var n) ? n : null,
// //             Available = !soldOn.ContainsKey(p.ProductCode), SoldOnReceipt = soldOn.GetValueOrDefault(p.ProductCode)
// //         };
// //     }

// //     /// <summary>Product codes (from the list given) that are sold and not refunded, with the bill they were sold on.</summary>
// //     private async Task<Dictionary<string, string>> SoldReceipts(IEnumerable<string> codes, Guid? businessId, CancellationToken ct)
// //     {
// //         var list = codes.ToList();
// //         if (list.Count == 0) return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
// //         var rows = await (from l in _db.PosTransactionLines.AsNoTracking()
// //                           join t in _db.PosTransactions.AsNoTracking() on l.PosTransactionId equals t.Id
// //                           where l.RefundedAt == null && t.Status != Maskhur.Api.Common.TransactionStatus.Voided && l.ProductCode != null && list.Contains(l.ProductCode)
// //                                 && (businessId == null || t.BusinessId == businessId)
// //                           select new { l.ProductCode, t.ReceiptNumber }).ToListAsync(ct);
// //         var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
// //         foreach (var r in rows) d[r.ProductCode!] = r.ReceiptNumber;
// //         return d;
// //     }

// //     // POST /api/v1/admin/loyalty/products/apply-rules
// //     /// <summary>Gives every product that has no category one, using each category's code prefixes and name keywords. Choices made by hand are never changed.</summary>
// //     public async Task<ApplyRulesResultDto> ApplyCategoryRules(CancellationToken ct)
// //     {
// //         var categories = await _db.LoyaltyCategories.AsNoTracking().Where(c => c.IsActive).ToListAsync(ct);
// //         var products = await _db.LoyaltyProducts.Where(p => p.LoyaltyCategoryId == null).ToListAsync(ct);
// //         var result = new ApplyRulesResultDto { Checked = products.Count };
// //         foreach (var p in products)
// //         {
// //             var c = CategoryMatcher.Match(p.ProductCode, p.Name, categories);
// //             if (c is null) continue;
// //             p.LoyaltyCategoryId = c.Id;
// //             result.Assigned++;
// //             result.ByCategory[c.NameEn] = result.ByCategory.GetValueOrDefault(c.NameEn) + 1;
// //         }
// //         result.StillWithoutCategory = result.Checked - result.Assigned;
// //         await _db.SaveChangesAsync(ct);
// //         await _audit.LogAsync("loyalty.category_rules_applied", nameof(LoyaltyProduct), null, null, new { result.Checked, result.Assigned }, ct);
// //         return result;
// //     }

// //     private static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) ? null : string.Join("\n", CategoryMatcher.Split(v));

// //     // POST /api/v1/admin/loyalty/products/bulk
// //     public async Task<BulkProductsResultDto> BulkProducts(BulkProductsRequestDto request, CancellationToken ct)
// //     {
// //         if (request.Items.Count == 0) throw new BadRequestException("Nothing to import.");
// //         if (request.Items.Count > 2000) throw new BadRequestException("Import at most 2,000 products at a time.");
// //         var result = new BulkProductsResultDto();
// //         var activeCategories = await _db.LoyaltyCategories.AsNoTracking().Where(c => c.IsActive).ToListAsync(ct);
// //         var categoryIds = activeCategories.Select(c => c.Id).ToList();
// //         var existing = await _db.LoyaltyProducts.ToListAsync(ct);
// //         var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

// //         for (var i = 0; i < request.Items.Count; i++)
// //         {
// //             var item = request.Items[i];
// //             var code = item.ProductCode?.Trim();
// //             if (string.IsNullOrEmpty(code)) { result.Errors.Add($"Row {i + 1}: product code is empty."); continue; }
// //             if (item.LoyaltyCategoryId.HasValue && !categoryIds.Contains(item.LoyaltyCategoryId.Value)) { result.Errors.Add($"Row {i + 1} ({code}): category not found."); continue; }
// //             if (!seen.Add($"{item.BusinessId}|{code}")) { result.Errors.Add($"Row {i + 1} ({code}): duplicate in this file."); continue; }

// //             if (code.Length > 100) { result.Errors.Add($"Row {i + 1}: product code is longer than 100 characters."); continue; }
// //             Guid? sheetCategory = null;
// //             if (!item.LoyaltyCategoryId.HasValue && !string.IsNullOrWhiteSpace(item.CategoryName))
// //             {
// //                 var cn = item.CategoryName.Trim();
// //                 sheetCategory = activeCategories.FirstOrDefault(c => string.Equals(c.Code, cn, StringComparison.OrdinalIgnoreCase) || string.Equals(c.NameEn, cn, StringComparison.OrdinalIgnoreCase) || c.NameAr == cn)?.Id;
// //             }
// //             var wantedCategory = item.LoyaltyCategoryId ?? sheetCategory;
// //             var found = existing.FirstOrDefault(p => p.BusinessId == item.BusinessId && string.Equals(p.ProductCode, code, StringComparison.OrdinalIgnoreCase));
// //             if (found is null)
// //             {
// //                 var name = item.Name?.Trim();
// //                 if (string.IsNullOrEmpty(name)) name = code;
// //                 if (name.Length > 200) name = name[..200];
// //                 var p = new LoyaltyProduct { ProductCode = code, Name = name, LoyaltyCategoryId = wantedCategory ?? CategoryMatcher.Match(code, item.Name, activeCategories)?.Id, BusinessId = item.BusinessId, ExternalCategory = item.CategoryName?.Trim(), SalePrice = item.SalePrice, IsActive = item.IsActive };
// //                 _db.LoyaltyProducts.Add(p);
// //                 existing.Add(p);
// //                 result.Created++;
// //                 if (p.LoyaltyCategoryId.HasValue) result.Mapped++; else result.Unmapped++;
// //             }
// //             else
// //             {
// //                 found.LoyaltyCategoryId = wantedCategory ?? found.LoyaltyCategoryId ?? CategoryMatcher.Match(code, item.Name ?? found.Name, activeCategories)?.Id;
// //                 if (!string.IsNullOrWhiteSpace(item.Name)) found.Name = item.Name.Trim().Length > 200 ? item.Name.Trim()[..200] : item.Name.Trim();
// //                 if (!string.IsNullOrWhiteSpace(item.CategoryName)) found.ExternalCategory = item.CategoryName.Trim();
// //                 if (item.SalePrice.HasValue) found.SalePrice = item.SalePrice;
// //                 found.IsActive = item.IsActive;
// //                 result.Updated++;
// //                 if (found.LoyaltyCategoryId.HasValue) result.Mapped++; else result.Unmapped++;
// //             }
// //         }
// //         await _db.SaveChangesAsync(ct);
// //         await _audit.LogAsync("loyalty.products_imported", nameof(LoyaltyProduct), null, null, new { result.Created, result.Updated, errors = result.Errors.Count }, ct);
// //         return result;
// //     }

// //     // GET /api/v1/admin/loyalty/products/summary
// //     public async Task<ProductSummaryDto> ProductSummary(CancellationToken ct)
// //     {
// //         var names = await CategoryNames(ct);
// //         var groups = await _db.LoyaltyProducts.AsNoTracking().GroupBy(p => p.LoyaltyCategoryId).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
// //         var dto = new ProductSummaryDto();
// //         foreach (var g in groups)
// //         {
// //             dto.Total += g.Count;
// //             if (g.Key.HasValue) { dto.Mapped += g.Count; dto.ByCategory.Add(new ProductCategoryCountDto { LoyaltyCategoryId = g.Key, Name = names.TryGetValue(g.Key.Value, out var n) ? n : "?", Count = g.Count }); }
// //             else dto.Unmapped += g.Count;
// //         }
// //         dto.ByCategory = dto.ByCategory.OrderByDescending(x => x.Count).ToList();
// //         return dto;
// //     }

// //     private async Task ValidateProduct(ProductRequestDto r, CancellationToken ct)
// //     {
// //         if (string.IsNullOrWhiteSpace(r.ProductCode)) throw new BadRequestException("Product code is required.");
// //         if (r.LoyaltyCategoryId.HasValue && !await _db.LoyaltyCategories.AnyAsync(c => c.Id == r.LoyaltyCategoryId, ct)) throw new BadRequestException("Category not found.");
// //         if (r.BusinessId.HasValue && !await _db.Businesses.AnyAsync(b => b.Id == r.BusinessId, ct)) throw new BadRequestException("Business not found.");
// //     }

// //     private Task<Dictionary<Guid, string>> CategoryNames(CancellationToken ct) =>
// //         _db.LoyaltyCategories.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.NameEn, ct);
// // }


// using Maskhur.Api.Authorization;
// using Maskhur.Api.Common;
// using Maskhur.Api.Data;
// using Maskhur.Api.Helpers;
// using Maskhur.Api.Modules.Audit.Services;
// using Maskhur.Api.Modules.Loyalty.Dtos;
// using Maskhur.Api.Modules.Loyalty.Models;
// using Microsoft.EntityFrameworkCore;

// namespace Maskhur.Api.Modules.Loyalty.Services;

// /// <summary>
// /// Loyalty configuration: categories, earn and redeem rules, point values, card levels and the product list.
// /// Writing is Super Admin only (the controller requires loyalty.manage, which only that role holds).
// /// </summary>
// public class LoyaltyService
// {
//     private readonly AppDbContext _db;
//     private readonly CurrentUser _currentUser;
//     private readonly AuditService _audit;
//     private readonly LoyaltyEngine _engine;

//     public LoyaltyService(AppDbContext db, CurrentUser currentUser, AuditService audit, LoyaltyEngine engine)
//     {
//         _db = db;
//         _currentUser = currentUser;
//         _audit = audit;
//         _engine = engine;
//     }

//     // ------------------------------------------------------------------ rules overview

//     // GET /api/v1/admin/loyalty/rules
//     public async Task<LoyaltyRulesDto> GetRules(CancellationToken ct)
//     {
//         var categories = await ListCategories(ct);
//         var names = categories.ToDictionary(c => c.Id, c => c.NameEn);
//         var earn = await _db.EarnRules.AsNoTracking().OrderByDescending(r => r.EffectiveFrom).ToListAsync(ct);
//         var dto = new LoyaltyRulesDto
//         {
//             Categories = categories,
//             EarnRules = earn.Select(r => ToDto(r, names)).ToList(),
//             RedeemRules = await GetRedeemRules(ct),
//             Tiers = await ListTiers(ct)
//         };
//         var now = DateTime.UtcNow;
//         var setting = await _db.PointSettings.AsNoTracking().Where(p => p.EffectiveFrom <= now)
//                           .OrderByDescending(p => p.EffectiveFrom).FirstOrDefaultAsync(ct)
//                       ?? await _db.PointSettings.AsNoTracking().OrderBy(p => p.EffectiveFrom).FirstOrDefaultAsync(ct);
//         dto.PointSetting = setting is null ? null : SettingDto(setting);
//         return dto;
//     }

//     private static EarnRuleDto ToDto(EarnRule r, IDictionary<Guid, string> categoryNames) => new()
//     {
//         Id = r.Id, BusinessId = r.BusinessId, LoyaltyCategoryId = r.LoyaltyCategoryId,
//         Category = r.LoyaltyCategoryId.HasValue && categoryNames.TryGetValue(r.LoyaltyCategoryId.Value, out var n) ? n : r.Category,
//         PointsPerCurrencyUnit = r.PointsPerCurrencyUnit, EffectiveFrom = r.EffectiveFrom, EffectiveTo = r.EffectiveTo, IsActive = r.IsActive
//     };

//     private static PointSettingDto SettingDto(PointSetting s) => new()
//     {
//         Id = s.Id, PointValue = s.PointValue, PendingDays = s.PendingDays, ExpiryMonths = s.ExpiryMonths, EffectiveFrom = s.EffectiveFrom
//     };

//     private static RedeemRuleDto RedeemDto(RedeemRule r) => new()
//     {
//         Id = r.Id, BusinessId = r.BusinessId, MinPoints = r.MinPoints, MaxPercentOfBill = r.MaxPercentOfBill,
//         EffectiveFrom = r.EffectiveFrom, EffectiveTo = r.EffectiveTo, IsActive = r.IsActive
//     };

//     // ------------------------------------------------------------------ earn rules

//     // POST /api/v1/admin/loyalty/earn-rules
//     public async Task<EarnRuleDto> CreateEarnRule(EarnRuleRequestDto request, CancellationToken ct)
//     {
//         var rule = new EarnRule();
//         await Apply(rule, request, ct);
//         _db.EarnRules.Add(rule);
//         await _db.SaveChangesAsync(ct);
//         await _audit.LogAsync("loyalty.earn_rule_created", nameof(EarnRule), rule.Id, null, request, ct);
//         return await EarnDto(rule, ct);
//     }

//     // PUT /api/v1/admin/loyalty/earn-rules/{id}
//     public async Task<EarnRuleDto> UpdateEarnRule(Guid id, EarnRuleRequestDto request, CancellationToken ct)
//     {
//         var rule = await _db.EarnRules.FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundException("Earn rule not found.");
//         var before = new { rule.LoyaltyCategoryId, rule.PointsPerCurrencyUnit, rule.IsActive, rule.EffectiveFrom, rule.EffectiveTo };
//         await Apply(rule, request, ct);
//         await _db.SaveChangesAsync(ct);
//         await _audit.LogAsync("loyalty.earn_rule_updated", nameof(EarnRule), rule.Id, before, request, ct);
//         return await EarnDto(rule, ct);
//     }

//     private async Task<EarnRuleDto> EarnDto(EarnRule rule, CancellationToken ct)
//     {
//         var names = await _db.LoyaltyCategories.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.NameEn, ct);
//         return ToDto(rule, names);
//     }

//     private async Task Apply(EarnRule rule, EarnRuleRequestDto r, CancellationToken ct)
//     {
//         if (r.EffectiveTo.HasValue && r.EffectiveTo < r.EffectiveFrom) throw new BadRequestException("The end date must be after the start date.");
//         if (r.BusinessId.HasValue && !await _db.Businesses.AnyAsync(b => b.Id == r.BusinessId, ct)) throw new BadRequestException("Business not found.");

//         LoyaltyCategory? category = null;
//         if (r.LoyaltyCategoryId.HasValue)
//         {
//             category = await _db.LoyaltyCategories.FirstOrDefaultAsync(c => c.Id == r.LoyaltyCategoryId, ct)
//                        ?? throw new BadRequestException("Category not found.");
//         }
//         else if (!string.IsNullOrWhiteSpace(r.Category))
//         {
//             var key = r.Category.Trim();
//             category = await _db.LoyaltyCategories.FirstOrDefaultAsync(c => c.Code == key || c.NameEn == key || c.NameAr == key, ct)
//                        ?? throw new BadRequestException($"Category '{key}' does not exist. Create it first.");
//         }

//         rule.BusinessId = r.BusinessId;
//         rule.LoyaltyCategoryId = category?.Id;
//         rule.Category = category?.NameEn;
//         rule.PointsPerCurrencyUnit = r.PointsPerCurrencyUnit;
//         rule.EffectiveFrom = r.EffectiveFrom == default ? DateTime.UtcNow : r.EffectiveFrom;
//         rule.EffectiveTo = r.EffectiveTo;
//         rule.IsActive = r.IsActive;
//     }

//     // ------------------------------------------------------------------ redeem rules

//     // GET /api/v1/admin/loyalty/redeem-rules
//     public async Task<List<RedeemRuleDto>> GetRedeemRules(CancellationToken ct) =>
//         (await _db.RedeemRules.AsNoTracking().OrderByDescending(r => r.EffectiveFrom).ToListAsync(ct)).Select(RedeemDto).ToList();

//     // POST /api/v1/admin/loyalty/redeem-rules
//     public async Task<RedeemRuleDto> CreateRedeemRule(RedeemRuleRequestDto request, CancellationToken ct)
//     {
//         var rule = new RedeemRule();
//         await Apply(rule, request, ct);
//         _db.RedeemRules.Add(rule);
//         await _db.SaveChangesAsync(ct);
//         await _audit.LogAsync("loyalty.redeem_rule_created", nameof(RedeemRule), rule.Id, null, request, ct);
//         return RedeemDto(rule);
//     }

//     // PUT /api/v1/admin/loyalty/redeem-rules/{id}
//     public async Task<RedeemRuleDto> UpdateRedeemRule(Guid id, RedeemRuleRequestDto request, CancellationToken ct)
//     {
//         var rule = await _db.RedeemRules.FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundException("Redeem rule not found.");
//         var before = RedeemDto(rule);
//         await Apply(rule, request, ct);
//         await _db.SaveChangesAsync(ct);
//         await _audit.LogAsync("loyalty.redeem_rule_updated", nameof(RedeemRule), rule.Id, before, request, ct);
//         return RedeemDto(rule);
//     }

//     private async Task Apply(RedeemRule rule, RedeemRuleRequestDto r, CancellationToken ct)
//     {
//         if (r.EffectiveTo.HasValue && r.EffectiveTo < r.EffectiveFrom) throw new BadRequestException("The end date must be after the start date.");
//         if (r.BusinessId.HasValue && !await _db.Businesses.AnyAsync(b => b.Id == r.BusinessId, ct)) throw new BadRequestException("Business not found.");
//         rule.BusinessId = r.BusinessId;
//         rule.MinPoints = r.MinPoints;
//         rule.MaxPercentOfBill = r.MaxPercentOfBill;
//         rule.EffectiveFrom = r.EffectiveFrom == default ? DateTime.UtcNow : r.EffectiveFrom;
//         rule.EffectiveTo = r.EffectiveTo;
//         rule.IsActive = r.IsActive;
//     }

//     // ------------------------------------------------------------------ point settings

//     // GET /api/v1/admin/loyalty/point-settings
//     public async Task<PointSettingDto> GetPointSettings(CancellationToken ct)
//     {
//         var now = DateTime.UtcNow;
//         var s = await _db.PointSettings.AsNoTracking().Where(p => p.EffectiveFrom <= now).OrderByDescending(p => p.EffectiveFrom).FirstOrDefaultAsync(ct)
//                 ?? await _db.PointSettings.AsNoTracking().OrderBy(p => p.EffectiveFrom).FirstOrDefaultAsync(ct)
//                 ?? throw new NotFoundException("Point settings have not been created yet.");
//         return SettingDto(s);
//     }

//     // PUT /api/v1/admin/loyalty/point-settings
//     // Each change is a new row, so points earned or redeemed under an older value keep that value in the records.
//     public async Task<PointSettingDto> UpdatePointSettings(PointSettingRequestDto request, CancellationToken ct)
//     {
//         var before = await _db.PointSettings.AsNoTracking().OrderByDescending(p => p.EffectiveFrom).FirstOrDefaultAsync(ct);
//         var from = request.EffectiveFrom == default || request.EffectiveFrom < DateTime.UtcNow ? DateTime.UtcNow : request.EffectiveFrom;
//         var s = new PointSetting { PointValue = request.PointValue, PendingDays = request.PendingDays, ExpiryMonths = request.ExpiryMonths, EffectiveFrom = from };
//         _db.PointSettings.Add(s);
//         await _db.SaveChangesAsync(ct);
//         await _audit.LogAsync("loyalty.point_settings_changed", nameof(PointSetting), s.Id, before, request, ct);
//         return SettingDto(s);
//     }

//     // ------------------------------------------------------------------ categories

//     // GET /api/v1/admin/loyalty/categories
//     public async Task<List<LoyaltyCategoryDto>> ListCategories(CancellationToken ct)
//     {
//         var counts = await _db.LoyaltyProducts.AsNoTracking().Where(p => p.LoyaltyCategoryId != null)
//             .GroupBy(p => p.LoyaltyCategoryId!.Value).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
//         var items = await _db.LoyaltyCategories.AsNoTracking().OrderBy(c => c.SortOrder).ThenBy(c => c.NameEn).ToListAsync(ct);
//         return items.Select(c => new LoyaltyCategoryDto
//         {
//             Id = c.Id, Code = c.Code, NameEn = c.NameEn, NameAr = c.NameAr, CodePrefixes = c.CodePrefixes, NameKeywords = c.NameKeywords, SortOrder = c.SortOrder, IsActive = c.IsActive,
//             ProductCount = counts.GetValueOrDefault(c.Id)
//         }).ToList();
//     }

//     /// <summary>Category names must be unique, and one code prefix may belong to only one category (otherwise the product category would be a guess).</summary>
//     private async Task CheckCategoryDuplicates(LoyaltyCategoryRequestDto request, Guid? selfId, CancellationToken ct)
//     {
//         var en = request.NameEn.Trim(); var ar = request.NameAr.Trim();
//         if (await _db.LoyaltyCategories.AnyAsync(c => c.NameEn == en && c.Id != selfId, ct)) throw new ConflictException("A category with this English name already exists.");
//         if (ar.Length > 0 && await _db.LoyaltyCategories.AnyAsync(c => c.NameAr == ar && c.Id != selfId, ct)) throw new ConflictException("A category with this Arabic name already exists.");
//         var mine = CategoryMatcher.Split(request.CodePrefixes ?? string.Empty).Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
//         var dupInside = mine.GroupBy(x => x, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
//         if (dupInside is not null) throw new ConflictException($"The code prefix {dupInside.Key} is written twice in this category.");
//         if (mine.Count == 0) return;
//         var others = await _db.LoyaltyCategories.AsNoTracking().Where(c => c.Id != selfId && c.CodePrefixes != null).Select(c => new { c.NameEn, c.CodePrefixes }).ToListAsync(ct);
//         foreach (var o in others)
//             foreach (var pfx in CategoryMatcher.Split(o.CodePrefixes!))
//                 if (mine.Contains(pfx.Trim(), StringComparer.OrdinalIgnoreCase))
//                     throw new ConflictException($"The code prefix {pfx.Trim()} already belongs to category {o.NameEn}. A prefix can be in only one category.");
//     }

//     // POST /api/v1/admin/loyalty/categories
//     public async Task<LoyaltyCategoryDto> CreateCategory(LoyaltyCategoryRequestDto request, CancellationToken ct)
//     {
//         var code = request.Code.Trim().ToUpperInvariant();
//         if (await _db.LoyaltyCategories.AnyAsync(c => c.Code == code, ct)) throw new ConflictException("A category with this code already exists.");
//         await CheckCategoryDuplicates(request, null, ct);
//         var c = new LoyaltyCategory { Code = code, NameEn = request.NameEn.Trim(), NameAr = request.NameAr.Trim(), CodePrefixes = Clean(request.CodePrefixes), NameKeywords = Clean(request.NameKeywords), SortOrder = request.SortOrder, IsActive = request.IsActive };
//         _db.LoyaltyCategories.Add(c);
//         await _db.SaveChangesAsync(ct);
//         await _audit.LogAsync("loyalty.category_created", nameof(LoyaltyCategory), c.Id, null, request, ct);
//         return new LoyaltyCategoryDto { Id = c.Id, Code = c.Code, NameEn = c.NameEn, NameAr = c.NameAr, CodePrefixes = c.CodePrefixes, NameKeywords = c.NameKeywords, SortOrder = c.SortOrder, IsActive = c.IsActive };
//     }

//     // PUT /api/v1/admin/loyalty/categories/{id}
//     public async Task<LoyaltyCategoryDto> UpdateCategory(Guid id, LoyaltyCategoryRequestDto request, CancellationToken ct)
//     {
//         var c = await _db.LoyaltyCategories.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Category not found.");
//         var code = request.Code.Trim().ToUpperInvariant();
//         if (await _db.LoyaltyCategories.AnyAsync(x => x.Code == code && x.Id != id, ct)) throw new ConflictException("A category with this code already exists.");
//         await CheckCategoryDuplicates(request, id, ct);
//         var before = new { c.Code, c.NameEn, c.NameAr, c.IsActive };
//         c.Code = code; c.NameEn = request.NameEn.Trim(); c.NameAr = request.NameAr.Trim(); c.CodePrefixes = Clean(request.CodePrefixes); c.NameKeywords = Clean(request.NameKeywords); c.SortOrder = request.SortOrder; c.IsActive = request.IsActive;
//         // Keep the name copied onto earn rules in step with the category.
//         foreach (var r in await _db.EarnRules.Where(r => r.LoyaltyCategoryId == id).ToListAsync(ct)) r.Category = c.NameEn;
//         await _db.SaveChangesAsync(ct);
//         await _audit.LogAsync("loyalty.category_updated", nameof(LoyaltyCategory), c.Id, before, request, ct);
//         return new LoyaltyCategoryDto
//         {
//             Id = c.Id, Code = c.Code, NameEn = c.NameEn, NameAr = c.NameAr, CodePrefixes = c.CodePrefixes, NameKeywords = c.NameKeywords, SortOrder = c.SortOrder, IsActive = c.IsActive,
//             ProductCount = await _db.LoyaltyProducts.CountAsync(p => p.LoyaltyCategoryId == id, ct)
//         };
//     }

//     // ------------------------------------------------------------------ card levels

//     // GET /api/v1/admin/loyalty/tiers
//     public async Task<List<TierDto>> ListTiers(CancellationToken ct) =>
//         (await _db.MembershipTiers.AsNoTracking().OrderBy(t => t.Rank).ToListAsync(ct)).Select(LoyaltyEngine.ToDto).ToList();

//     // GET /api/v1/loyalty/tiers  (public)
//     public async Task<List<TierDto>> ListPublicTiers(CancellationToken ct) =>
//         (await _engine.ActiveTiersAsync(ct)).Select(LoyaltyEngine.ToDto).ToList();

//     // GET /api/v1/loyalty/programme (anonymous)
//     public async Task<PublicProgrammeDto> GetPublicProgramme(CancellationToken ct)
//     {
//         var now = DateTime.UtcNow;
//         var setting = await _db.PointSettings.AsNoTracking().Where(p => p.EffectiveFrom <= now).OrderByDescending(p => p.EffectiveFrom).FirstOrDefaultAsync(ct)
//                       ?? await _db.PointSettings.AsNoTracking().OrderBy(p => p.EffectiveFrom).FirstOrDefaultAsync(ct);
//         var rule = await _db.RedeemRules.AsNoTracking().Where(r => r.IsActive && r.BusinessId == null && r.EffectiveFrom <= now && (r.EffectiveTo == null || r.EffectiveTo >= now))
//             .OrderByDescending(r => r.EffectiveFrom).FirstOrDefaultAsync(ct);
//         return new PublicProgrammeDto { PointValue = setting?.PointValue ?? 0, PendingDays = setting?.PendingDays ?? 0, ExpiryMonths = setting?.ExpiryMonths ?? 0, MinRedeemPoints = rule?.MinPoints ?? 0 };
//     }

//     // PUT /api/v1/admin/loyalty/tiers/{id}
//     public async Task<TierDto> UpdateTier(Guid id, TierRequestDto request, CancellationToken ct)
//     {
//         var tiers = await _db.MembershipTiers.OrderBy(t => t.Rank).ToListAsync(ct);
//         var tier = tiers.FirstOrDefault(t => t.Id == id) ?? throw new NotFoundException("Level not found.");
//         var prev = tiers.LastOrDefault(t => t.Rank < tier.Rank);
//         var next = tiers.FirstOrDefault(t => t.Rank > tier.Rank);

//         if (tier.Rank == 1)
//         {
//             if (!request.IsActive) throw new BadRequestException("The first level cannot be switched off: every new member starts on it.");
//             request.MinQualifyingSpend = 0; request.MinTransactions = 0; request.QualificationMonths = 0;
//         }
//         else
//         {
//             if (request.MinQualifyingSpend <= 0 && request.MinTransactions <= 0)
//                 throw new BadRequestException($"{tier.Code} needs at least one condition (spend or purchases), otherwise every member would move up straight away.");
//             if (prev is not null && (request.MinQualifyingSpend < prev.MinQualifyingSpend || request.MinTransactions < prev.MinTransactions))
//                 throw new BadRequestException($"{tier.Code} cannot ask for less than {prev.Code}.");
//             if (next is not null && (next.MinQualifyingSpend > 0 && request.MinQualifyingSpend > next.MinQualifyingSpend ||
//                                      next.MinTransactions > 0 && request.MinTransactions > next.MinTransactions))
//                 throw new BadRequestException($"{tier.Code} cannot ask for more than {next.Code}.");
//         }
//         if (prev is not null && request.EarnMultiplier < prev.EarnMultiplier)
//             throw new BadRequestException($"{tier.Code} must earn at least as many points as {prev.Code}.");

//         var tn = request.NameEn.Trim();
//         if (tiers.Any(t => t.Id != id && string.Equals(t.NameEn, tn, StringComparison.OrdinalIgnoreCase))) throw new ConflictException("Another level already has this name.");
//         var before = ToTierSnapshot(tier);
//         tier.NameEn = request.NameEn.Trim(); tier.NameAr = request.NameAr.Trim(); tier.ColorHex = request.ColorHex;
//         tier.MinQualifyingSpend = request.MinQualifyingSpend; tier.MinTransactions = request.MinTransactions; tier.QualificationMonths = request.QualificationMonths;
//         tier.EarnMultiplier = request.EarnMultiplier; tier.RedeemBonusPercent = request.RedeemBonusPercent; tier.UpgradeBonusPoints = request.UpgradeBonusPoints;
//         tier.BenefitsEn = request.BenefitsEn; tier.BenefitsAr = request.BenefitsAr; tier.IsActive = request.IsActive;
//         await _db.SaveChangesAsync(ct);
//         await _audit.LogAsync("loyalty.tier_updated", nameof(MembershipTier), tier.Id, before, request, ct);
//         return LoyaltyEngine.ToDto(tier);
//     }

//     private static object ToTierSnapshot(MembershipTier t) => new
//     {
//         t.Code, t.MinQualifyingSpend, t.MinTransactions, t.QualificationMonths, t.EarnMultiplier, t.RedeemBonusPercent, t.UpgradeBonusPoints, t.IsActive
//     };

//     // POST /api/v1/admin/loyalty/tiers/reevaluate
//     /// <summary>Run after changing the conditions: moves up everyone who already meets the new ones. Returns how many moved.</summary>
//     public async Task<int> ReevaluateAllMembers(CancellationToken ct)
//     {
//         var ids = await _db.Members.AsNoTracking().Where(m => m.Status == MemberStatus.Active).Select(m => m.Id).ToListAsync(ct);
//         var moved = 0;
//         foreach (var id in ids)
//         {
//             await using var tx = await _db.Database.BeginTransactionAsync(ct);
//             var member = await _db.Members.FirstAsync(m => m.Id == id, ct);
//             var result = await _engine.EvaluateTierAsync(member, ct);
//             await tx.CommitAsync(ct);
//             if (result.Upgraded) moved++;
//             _db.ChangeTracker.Clear();
//         }
//         await _audit.LogAsync("loyalty.tiers_reevaluated", nameof(MembershipTier), null, null, new { checkedMembers = ids.Count, moved }, ct);
//         return moved;
//     }

//     // GET /api/v1/me/tier
//     public async Task<MemberTierDto> GetMyTier(CancellationToken ct)
//     {
//         var member = await _db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == _currentUser.UserId, ct) ?? throw new NotFoundException("Member not found.");
//         return await _engine.BuildMemberTierAsync(member, ct);
//     }

//     // GET /api/v1/admin/members/{id}/tier
//     public async Task<MemberTierDto> GetMemberTier(Guid memberId, CancellationToken ct)
//     {
//         var member = await _db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == memberId, ct) ?? throw new NotFoundException("Member not found.");
//         return await _engine.BuildMemberTierAsync(member, ct);
//     }

//     // ------------------------------------------------------------------ products (code -> category)

//     // GET /api/v1/admin/loyalty/products
//     public async Task<PagedResult<ProductDto>> ListProducts(ProductQuery query, CancellationToken ct)
//     {
//         var q = _db.LoyaltyProducts.AsNoTracking().AsQueryable();
//         if (!string.IsNullOrWhiteSpace(query.Search))
//         {
//             var s = query.Search.Trim();
//             q = q.Where(p => p.ProductCode.Contains(s) || p.Name.Contains(s));
//         }
//         if (query.Unmapped == true) q = q.Where(p => p.LoyaltyCategoryId == null);
//         if (query.LoyaltyCategoryId.HasValue) q = q.Where(p => p.LoyaltyCategoryId == query.LoyaltyCategoryId);
//         if (query.BusinessId.HasValue) q = q.Where(p => p.BusinessId == query.BusinessId);

//         var page = await q.OrderBy(p => p.ProductCode).ToPagedAsync(query, ct);
//         var names = await _db.LoyaltyCategories.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.NameEn, ct);
//         var sold = await SoldReceipts(page.Items.Select(p => p.ProductCode), query.BusinessId, ct);
//         return new PagedResult<ProductDto>
//         {
//             Page = page.Page, PageSize = page.PageSize, TotalCount = page.TotalCount,
//             Items = page.Items.Select(p => { var d = ToDto(p, names); d.Sold = sold.ContainsKey(p.ProductCode); d.SoldOnReceipt = sold.GetValueOrDefault(p.ProductCode); return d; }).ToList()
//         };
//     }

//     private static ProductDto ToDto(LoyaltyProduct p, IDictionary<Guid, string> names) => new()
//     {
//         Id = p.Id, ProductCode = p.ProductCode, Name = p.Name, LoyaltyCategoryId = p.LoyaltyCategoryId,
//         CategoryName = p.LoyaltyCategoryId.HasValue && names.TryGetValue(p.LoyaltyCategoryId.Value, out var n) ? n : null,
//         BusinessId = p.BusinessId, ExternalCategory = p.ExternalCategory, Source = p.Source?.ToString(), SalePrice = p.SalePrice, IsActive = p.IsActive
//     };

//     // POST /api/v1/admin/loyalty/products
//     public async Task<ProductDto> CreateProduct(ProductRequestDto request, CancellationToken ct)
//     {
//         await ValidateProduct(request, ct);
//         var code = request.ProductCode.Trim();
//         if (await _db.LoyaltyProducts.AnyAsync(p => p.ProductCode == code && p.BusinessId == request.BusinessId, ct))
//             throw new ConflictException("This product code is already in the list.");
//         var p = new LoyaltyProduct
//         {
//             ProductCode = code, Name = request.Name?.Trim() ?? code, LoyaltyCategoryId = request.LoyaltyCategoryId,
//             BusinessId = request.BusinessId, SalePrice = request.SalePrice, IsActive = request.IsActive
//         };
//         _db.LoyaltyProducts.Add(p);
//         await _db.SaveChangesAsync(ct);
//         await _audit.LogAsync("loyalty.product_created", nameof(LoyaltyProduct), p.Id, null, request, ct);
//         return ToDto(p, await CategoryNames(ct));
//     }

//     // PUT /api/v1/admin/loyalty/products/{id}
//     public async Task<ProductDto> UpdateProduct(Guid id, ProductRequestDto request, CancellationToken ct)
//     {
//         var p = await _db.LoyaltyProducts.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Product not found.");
//         await ValidateProduct(request, ct);
//         var code = request.ProductCode.Trim();
//         if (await _db.LoyaltyProducts.AnyAsync(x => x.ProductCode == code && x.BusinessId == request.BusinessId && x.Id != id, ct))
//             throw new ConflictException("This product code is already in the list.");
//         var before = new { p.ProductCode, p.LoyaltyCategoryId, p.BusinessId, p.IsActive };
//         p.ProductCode = code; p.Name = request.Name?.Trim() ?? p.Name; p.LoyaltyCategoryId = request.LoyaltyCategoryId;
//         p.BusinessId = request.BusinessId; p.SalePrice = request.SalePrice; p.IsActive = request.IsActive;
//         await _db.SaveChangesAsync(ct);
//         await _audit.LogAsync("loyalty.product_updated", nameof(LoyaltyProduct), p.Id, before, request, ct);
//         return ToDto(p, await CategoryNames(ct));
//     }

//     // GET /api/v1/pos/products/{code}
//     /// <summary>Cashier screen: type or scan a product code and get its name, price and category. A product that belongs to the cashier's business wins over a shared one.</summary>
//     public async Task<PosProductDto> PosProduct(string code, CancellationToken ct)
//     {
//         var c = (code ?? string.Empty).Trim();
//         if (c.Length == 0) throw new BadRequestException("Enter a product code.");
//         var business = _currentUser.BusinessId;
//         var matches = await _db.LoyaltyProducts.AsNoTracking()
//             .Where(p => p.IsActive && p.ProductCode == c && (p.BusinessId == null || p.BusinessId == business)).ToListAsync(ct);
//         var p = matches.FirstOrDefault(x => x.BusinessId == business && business != null) ?? matches.FirstOrDefault()
//                 ?? throw new NotFoundException("This product code is not in the product list.");
//         var names = await CategoryNames(ct);
//         var soldOn = await SoldReceipts(new[] { p.ProductCode }, p.BusinessId ?? business, ct);
//         return new PosProductDto
//         {
//             ProductCode = p.ProductCode, Name = p.Name, SalePrice = p.SalePrice,
//             CategoryName = p.LoyaltyCategoryId.HasValue && names.TryGetValue(p.LoyaltyCategoryId.Value, out var n) ? n : null,
//             Available = !soldOn.ContainsKey(p.ProductCode), SoldOnReceipt = soldOn.GetValueOrDefault(p.ProductCode)
//         };
//     }

//     /// <summary>Product codes (from the list given) that are sold and not refunded, with the bill they were sold on.</summary>
//     private async Task<Dictionary<string, string>> SoldReceipts(IEnumerable<string> codes, Guid? businessId, CancellationToken ct)
//     {
//         var list = codes.ToList();
//         if (list.Count == 0) return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
//         // The "sold" marker is only extra information: if it cannot be read, the product list must still load.
//         try {
//         var rows = await (from l in _db.PosTransactionLines.AsNoTracking()
//                           join t in _db.PosTransactions.AsNoTracking() on l.PosTransactionId equals t.Id
//                           where l.RefundedAt == null && t.Status != Maskhur.Api.Common.TransactionStatus.Voided && l.ProductCode != null && list.Contains(l.ProductCode)
//                                 && (businessId == null || t.BusinessId == businessId)
//                           select new { l.ProductCode, t.ReceiptNumber }).ToListAsync(ct);
//         var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
//         foreach (var r in rows) d[r.ProductCode!] = r.ReceiptNumber;
//         return d;
//         } catch (Exception) { return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); }
//     }

//     // POST /api/v1/admin/loyalty/products/apply-rules
//     /// <summary>Gives every product that has no category one, using each category's code prefixes and name keywords. Choices made by hand are never changed.</summary>
//     public async Task<ApplyRulesResultDto> ApplyCategoryRules(CancellationToken ct)
//     {
//         var categories = await _db.LoyaltyCategories.AsNoTracking().Where(c => c.IsActive).ToListAsync(ct);
//         var products = await _db.LoyaltyProducts.Where(p => p.LoyaltyCategoryId == null).ToListAsync(ct);
//         var result = new ApplyRulesResultDto { Checked = products.Count };
//         foreach (var p in products)
//         {
//             var c = CategoryMatcher.Match(p.ProductCode, p.Name, categories);
//             if (c is null) continue;
//             p.LoyaltyCategoryId = c.Id;
//             result.Assigned++;
//             result.ByCategory[c.NameEn] = result.ByCategory.GetValueOrDefault(c.NameEn) + 1;
//         }
//         result.StillWithoutCategory = result.Checked - result.Assigned;
//         await _db.SaveChangesAsync(ct);
//         await _audit.LogAsync("loyalty.category_rules_applied", nameof(LoyaltyProduct), null, null, new { result.Checked, result.Assigned }, ct);
//         return result;
//     }

//     private static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) ? null : string.Join("\n", CategoryMatcher.Split(v));

//     // POST /api/v1/admin/loyalty/products/bulk
//     public async Task<BulkProductsResultDto> BulkProducts(BulkProductsRequestDto request, CancellationToken ct)
//     {
//         if (request.Items.Count == 0) throw new BadRequestException("Nothing to import.");
//         if (request.Items.Count > 2000) throw new BadRequestException("Import at most 2,000 products at a time.");
//         var result = new BulkProductsResultDto();
//         var activeCategories = await _db.LoyaltyCategories.AsNoTracking().Where(c => c.IsActive).ToListAsync(ct);
//         var categoryIds = activeCategories.Select(c => c.Id).ToList();
//         var existing = await _db.LoyaltyProducts.ToListAsync(ct);
//         var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

//         for (var i = 0; i < request.Items.Count; i++)
//         {
//             var item = request.Items[i];
//             var code = item.ProductCode?.Trim();
//             if (string.IsNullOrEmpty(code)) { result.Errors.Add($"Row {i + 1}: product code is empty."); continue; }
//             if (item.LoyaltyCategoryId.HasValue && !categoryIds.Contains(item.LoyaltyCategoryId.Value)) { result.Errors.Add($"Row {i + 1} ({code}): category not found."); continue; }
//             if (!seen.Add($"{item.BusinessId}|{code}")) { result.Errors.Add($"Row {i + 1} ({code}): duplicate in this file."); continue; }

//             if (code.Length > 100) { result.Errors.Add($"Row {i + 1}: product code is longer than 100 characters."); continue; }
//             Guid? sheetCategory = null;
//             if (!item.LoyaltyCategoryId.HasValue && !string.IsNullOrWhiteSpace(item.CategoryName))
//             {
//                 var cn = item.CategoryName.Trim();
//                 sheetCategory = activeCategories.FirstOrDefault(c => string.Equals(c.Code, cn, StringComparison.OrdinalIgnoreCase) || string.Equals(c.NameEn, cn, StringComparison.OrdinalIgnoreCase) || c.NameAr == cn)?.Id;
//             }
//             var wantedCategory = item.LoyaltyCategoryId ?? sheetCategory;
//             var found = existing.FirstOrDefault(p => p.BusinessId == item.BusinessId && string.Equals(p.ProductCode, code, StringComparison.OrdinalIgnoreCase));
//             if (found is null)
//             {
//                 var name = item.Name?.Trim();
//                 if (string.IsNullOrEmpty(name)) name = code;
//                 if (name.Length > 200) name = name[..200];
//                 var p = new LoyaltyProduct { ProductCode = code, Name = name, LoyaltyCategoryId = wantedCategory ?? CategoryMatcher.Match(code, item.Name, activeCategories)?.Id, BusinessId = item.BusinessId, ExternalCategory = item.CategoryName?.Trim(), SalePrice = item.SalePrice, IsActive = item.IsActive };
//                 _db.LoyaltyProducts.Add(p);
//                 existing.Add(p);
//                 result.Created++;
//                 if (p.LoyaltyCategoryId.HasValue) result.Mapped++; else result.Unmapped++;
//             }
//             else
//             {
//                 found.LoyaltyCategoryId = wantedCategory ?? found.LoyaltyCategoryId ?? CategoryMatcher.Match(code, item.Name ?? found.Name, activeCategories)?.Id;
//                 if (!string.IsNullOrWhiteSpace(item.Name)) found.Name = item.Name.Trim().Length > 200 ? item.Name.Trim()[..200] : item.Name.Trim();
//                 if (!string.IsNullOrWhiteSpace(item.CategoryName)) found.ExternalCategory = item.CategoryName.Trim();
//                 if (item.SalePrice.HasValue) found.SalePrice = item.SalePrice;
//                 found.IsActive = item.IsActive;
//                 result.Updated++;
//                 if (found.LoyaltyCategoryId.HasValue) result.Mapped++; else result.Unmapped++;
//             }
//         }
//         await _db.SaveChangesAsync(ct);
//         await _audit.LogAsync("loyalty.products_imported", nameof(LoyaltyProduct), null, null, new { result.Created, result.Updated, errors = result.Errors.Count }, ct);
//         return result;
//     }

//     // GET /api/v1/admin/loyalty/products/summary
//     public async Task<ProductSummaryDto> ProductSummary(CancellationToken ct)
//     {
//         var names = await CategoryNames(ct);
//         var groups = await _db.LoyaltyProducts.AsNoTracking().GroupBy(p => p.LoyaltyCategoryId).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
//         var dto = new ProductSummaryDto();
//         foreach (var g in groups)
//         {
//             dto.Total += g.Count;
//             if (g.Key.HasValue) { dto.Mapped += g.Count; dto.ByCategory.Add(new ProductCategoryCountDto { LoyaltyCategoryId = g.Key, Name = names.TryGetValue(g.Key.Value, out var n) ? n : "?", Count = g.Count }); }
//             else dto.Unmapped += g.Count;
//         }
//         dto.ByCategory = dto.ByCategory.OrderByDescending(x => x.Count).ToList();
//         return dto;
//     }

//     private async Task ValidateProduct(ProductRequestDto r, CancellationToken ct)
//     {
//         if (string.IsNullOrWhiteSpace(r.ProductCode)) throw new BadRequestException("Product code is required.");
//         if (r.LoyaltyCategoryId.HasValue && !await _db.LoyaltyCategories.AnyAsync(c => c.Id == r.LoyaltyCategoryId, ct)) throw new BadRequestException("Category not found.");
//         if (r.BusinessId.HasValue && !await _db.Businesses.AnyAsync(b => b.Id == r.BusinessId, ct)) throw new BadRequestException("Business not found.");
//     }

//     private Task<Dictionary<Guid, string>> CategoryNames(CancellationToken ct) =>
//         _db.LoyaltyCategories.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.NameEn, ct);
// }

using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Audit.Services;
using Maskhur.Api.Modules.Loyalty.Dtos;
using Maskhur.Api.Modules.Loyalty.Models;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.Loyalty.Services;

/// <summary>
/// Loyalty configuration: categories, earn and redeem rules, point values, card levels and the product list.
/// Writing is Super Admin only (the controller requires loyalty.manage, which only that role holds).
/// </summary>
public class LoyaltyService
{
    private readonly AppDbContext _db;
    private readonly CurrentUser _currentUser;
    private readonly AuditService _audit;
    private readonly LoyaltyEngine _engine;

    public LoyaltyService(AppDbContext db, CurrentUser currentUser, AuditService audit, LoyaltyEngine engine)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
        _engine = engine;
    }

    // ------------------------------------------------------------------ rules overview

    // GET /api/v1/admin/loyalty/rules
    public async Task<LoyaltyRulesDto> GetRules(CancellationToken ct)
    {
        var categories = await ListCategories(ct);
        var names = categories.ToDictionary(c => c.Id, c => c.NameEn);
        var earn = await _db.EarnRules.AsNoTracking().OrderByDescending(r => r.EffectiveFrom).ToListAsync(ct);
        var dto = new LoyaltyRulesDto
        {
            Categories = categories,
            EarnRules = earn.Select(r => ToDto(r, names)).ToList(),
            RedeemRules = await GetRedeemRules(ct),
            Tiers = await ListTiers(ct)
        };
        var now = DateTime.UtcNow;
        var setting = await _db.PointSettings.AsNoTracking().Where(p => p.EffectiveFrom <= now)
                          .OrderByDescending(p => p.EffectiveFrom).FirstOrDefaultAsync(ct)
                      ?? await _db.PointSettings.AsNoTracking().OrderBy(p => p.EffectiveFrom).FirstOrDefaultAsync(ct);
        dto.PointSetting = setting is null ? null : SettingDto(setting);
        return dto;
    }

    private static EarnRuleDto ToDto(EarnRule r, IDictionary<Guid, string> categoryNames) => new()
    {
        Id = r.Id, BusinessId = r.BusinessId, LoyaltyCategoryId = r.LoyaltyCategoryId,
        Category = r.LoyaltyCategoryId.HasValue && categoryNames.TryGetValue(r.LoyaltyCategoryId.Value, out var n) ? n : r.Category,
        PointsPerCurrencyUnit = r.PointsPerCurrencyUnit, EffectiveFrom = r.EffectiveFrom, EffectiveTo = r.EffectiveTo, IsActive = r.IsActive
    };

    private static PointSettingDto SettingDto(PointSetting s) => new()
    {
        Id = s.Id, PointValue = s.PointValue, PendingDays = s.PendingDays, ExpiryMonths = s.ExpiryMonths, EffectiveFrom = s.EffectiveFrom
    };

    private static RedeemRuleDto RedeemDto(RedeemRule r) => new()
    {
        Id = r.Id, BusinessId = r.BusinessId, MinPoints = r.MinPoints, MaxPercentOfBill = r.MaxPercentOfBill,
        EffectiveFrom = r.EffectiveFrom, EffectiveTo = r.EffectiveTo, IsActive = r.IsActive
    };

    // ------------------------------------------------------------------ earn rules

    // POST /api/v1/admin/loyalty/earn-rules
    public async Task<EarnRuleDto> CreateEarnRule(EarnRuleRequestDto request, CancellationToken ct)
    {
        var rule = new EarnRule();
        await Apply(rule, request, ct);
        _db.EarnRules.Add(rule);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("loyalty.earn_rule_created", nameof(EarnRule), rule.Id, null, request, ct);
        return await EarnDto(rule, ct);
    }

    // PUT /api/v1/admin/loyalty/earn-rules/{id}
    public async Task<EarnRuleDto> UpdateEarnRule(Guid id, EarnRuleRequestDto request, CancellationToken ct)
    {
        var rule = await _db.EarnRules.FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundException("Earn rule not found.");
        var before = new { rule.LoyaltyCategoryId, rule.PointsPerCurrencyUnit, rule.IsActive, rule.EffectiveFrom, rule.EffectiveTo };
        await Apply(rule, request, ct);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("loyalty.earn_rule_updated", nameof(EarnRule), rule.Id, before, request, ct);
        return await EarnDto(rule, ct);
    }

    private async Task<EarnRuleDto> EarnDto(EarnRule rule, CancellationToken ct)
    {
        var names = await _db.LoyaltyCategories.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.NameEn, ct);
        return ToDto(rule, names);
    }

    private async Task Apply(EarnRule rule, EarnRuleRequestDto r, CancellationToken ct)
    {
        if (r.EffectiveTo.HasValue && r.EffectiveTo < r.EffectiveFrom) throw new BadRequestException("The end date must be after the start date.");
        if (r.BusinessId.HasValue && !await _db.Businesses.AnyAsync(b => b.Id == r.BusinessId, ct)) throw new BadRequestException("Business not found.");

        LoyaltyCategory? category = null;
        if (r.LoyaltyCategoryId.HasValue)
        {
            category = await _db.LoyaltyCategories.FirstOrDefaultAsync(c => c.Id == r.LoyaltyCategoryId, ct)
                       ?? throw new BadRequestException("Category not found.");
        }
        else if (!string.IsNullOrWhiteSpace(r.Category))
        {
            var key = r.Category.Trim();
            category = await _db.LoyaltyCategories.FirstOrDefaultAsync(c => c.Code == key || c.NameEn == key || c.NameAr == key, ct)
                       ?? throw new BadRequestException($"Category '{key}' does not exist. Create it first.");
        }

        rule.BusinessId = r.BusinessId;
        rule.LoyaltyCategoryId = category?.Id;
        rule.Category = category?.NameEn;
        rule.PointsPerCurrencyUnit = r.PointsPerCurrencyUnit;
        rule.EffectiveFrom = r.EffectiveFrom == default ? DateTime.UtcNow : r.EffectiveFrom;
        rule.EffectiveTo = r.EffectiveTo;
        rule.IsActive = r.IsActive;
    }

    // ------------------------------------------------------------------ redeem rules

    // GET /api/v1/admin/loyalty/redeem-rules
    public async Task<List<RedeemRuleDto>> GetRedeemRules(CancellationToken ct) =>
        (await _db.RedeemRules.AsNoTracking().OrderByDescending(r => r.EffectiveFrom).ToListAsync(ct)).Select(RedeemDto).ToList();

    // POST /api/v1/admin/loyalty/redeem-rules
    public async Task<RedeemRuleDto> CreateRedeemRule(RedeemRuleRequestDto request, CancellationToken ct)
    {
        var rule = new RedeemRule();
        await Apply(rule, request, ct);
        _db.RedeemRules.Add(rule);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("loyalty.redeem_rule_created", nameof(RedeemRule), rule.Id, null, request, ct);
        return RedeemDto(rule);
    }

    // PUT /api/v1/admin/loyalty/redeem-rules/{id}
    public async Task<RedeemRuleDto> UpdateRedeemRule(Guid id, RedeemRuleRequestDto request, CancellationToken ct)
    {
        var rule = await _db.RedeemRules.FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundException("Redeem rule not found.");
        var before = RedeemDto(rule);
        await Apply(rule, request, ct);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("loyalty.redeem_rule_updated", nameof(RedeemRule), rule.Id, before, request, ct);
        return RedeemDto(rule);
    }

    private async Task Apply(RedeemRule rule, RedeemRuleRequestDto r, CancellationToken ct)
    {
        if (r.EffectiveTo.HasValue && r.EffectiveTo < r.EffectiveFrom) throw new BadRequestException("The end date must be after the start date.");
        if (r.BusinessId.HasValue && !await _db.Businesses.AnyAsync(b => b.Id == r.BusinessId, ct)) throw new BadRequestException("Business not found.");
        rule.BusinessId = r.BusinessId;
        rule.MinPoints = r.MinPoints;
        rule.MaxPercentOfBill = r.MaxPercentOfBill;
        rule.EffectiveFrom = r.EffectiveFrom == default ? DateTime.UtcNow : r.EffectiveFrom;
        rule.EffectiveTo = r.EffectiveTo;
        rule.IsActive = r.IsActive;
    }

    // ------------------------------------------------------------------ point settings

    // GET /api/v1/admin/loyalty/point-settings
    public async Task<PointSettingDto> GetPointSettings(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var s = await _db.PointSettings.AsNoTracking().Where(p => p.EffectiveFrom <= now).OrderByDescending(p => p.EffectiveFrom).FirstOrDefaultAsync(ct)
                ?? await _db.PointSettings.AsNoTracking().OrderBy(p => p.EffectiveFrom).FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException("Point settings have not been created yet.");
        return SettingDto(s);
    }

    // PUT /api/v1/admin/loyalty/point-settings
    // Each change is a new row, so points earned or redeemed under an older value keep that value in the records.
    public async Task<PointSettingDto> UpdatePointSettings(PointSettingRequestDto request, CancellationToken ct)
    {
        var before = await _db.PointSettings.AsNoTracking().OrderByDescending(p => p.EffectiveFrom).FirstOrDefaultAsync(ct);
        var from = request.EffectiveFrom == default || request.EffectiveFrom < DateTime.UtcNow ? DateTime.UtcNow : request.EffectiveFrom;
        var s = new PointSetting { PointValue = request.PointValue, PendingDays = request.PendingDays, ExpiryMonths = request.ExpiryMonths, EffectiveFrom = from };
        _db.PointSettings.Add(s);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("loyalty.point_settings_changed", nameof(PointSetting), s.Id, before, request, ct);
        return SettingDto(s);
    }

    // ------------------------------------------------------------------ categories

    // GET /api/v1/admin/loyalty/categories
    public async Task<List<LoyaltyCategoryDto>> ListCategories(CancellationToken ct)
    {
        var counts = await _db.LoyaltyProducts.AsNoTracking().Where(p => p.LoyaltyCategoryId != null)
            .GroupBy(p => p.LoyaltyCategoryId!.Value).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        var items = await _db.LoyaltyCategories.AsNoTracking().OrderBy(c => c.SortOrder).ThenBy(c => c.NameEn).ToListAsync(ct);
        return items.Select(c => new LoyaltyCategoryDto
        {
            Id = c.Id, Code = c.Code, NameEn = c.NameEn, NameAr = c.NameAr, CodePrefixes = c.CodePrefixes, NameKeywords = c.NameKeywords, SortOrder = c.SortOrder, IsActive = c.IsActive,
            ProductCount = counts.GetValueOrDefault(c.Id)
        }).ToList();
    }

    /// <summary>Category names must be unique, and one code prefix may belong to only one category (otherwise the product category would be a guess).</summary>
    private async Task CheckCategoryDuplicates(LoyaltyCategoryRequestDto request, Guid? selfId, CancellationToken ct)
    {
        var en = request.NameEn.Trim(); var ar = request.NameAr.Trim();
        if (await _db.LoyaltyCategories.AnyAsync(c => c.NameEn == en && c.Id != selfId, ct)) throw new ConflictException("A category with this English name already exists.");
        if (ar.Length > 0 && await _db.LoyaltyCategories.AnyAsync(c => c.NameAr == ar && c.Id != selfId, ct)) throw new ConflictException("A category with this Arabic name already exists.");
        var mine = CategoryMatcher.Split(request.CodePrefixes ?? string.Empty).Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
        var dupInside = mine.GroupBy(x => x, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (dupInside is not null) throw new ConflictException($"The code prefix {dupInside.Key} is written twice in this category.");
        if (mine.Count == 0) return;
        var others = await _db.LoyaltyCategories.AsNoTracking().Where(c => c.Id != selfId && c.CodePrefixes != null).Select(c => new { c.NameEn, c.CodePrefixes }).ToListAsync(ct);
        foreach (var o in others)
            foreach (var pfx in CategoryMatcher.Split(o.CodePrefixes!))
                if (mine.Contains(pfx.Trim(), StringComparer.OrdinalIgnoreCase))
                    throw new ConflictException($"The code prefix {pfx.Trim()} already belongs to category {o.NameEn}. A prefix can be in only one category.");
    }

    // POST /api/v1/admin/loyalty/categories
    public async Task<LoyaltyCategoryDto> CreateCategory(LoyaltyCategoryRequestDto request, CancellationToken ct)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.LoyaltyCategories.AnyAsync(c => c.Code == code, ct)) throw new ConflictException("A category with this code already exists.");
        await CheckCategoryDuplicates(request, null, ct);
        var c = new LoyaltyCategory { Code = code, NameEn = request.NameEn.Trim(), NameAr = request.NameAr.Trim(), CodePrefixes = Clean(request.CodePrefixes), NameKeywords = Clean(request.NameKeywords), SortOrder = request.SortOrder, IsActive = request.IsActive };
        _db.LoyaltyCategories.Add(c);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("loyalty.category_created", nameof(LoyaltyCategory), c.Id, null, request, ct);
        return new LoyaltyCategoryDto { Id = c.Id, Code = c.Code, NameEn = c.NameEn, NameAr = c.NameAr, CodePrefixes = c.CodePrefixes, NameKeywords = c.NameKeywords, SortOrder = c.SortOrder, IsActive = c.IsActive };
    }

    // PUT /api/v1/admin/loyalty/categories/{id}
    public async Task<LoyaltyCategoryDto> UpdateCategory(Guid id, LoyaltyCategoryRequestDto request, CancellationToken ct)
    {
        var c = await _db.LoyaltyCategories.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Category not found.");
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.LoyaltyCategories.AnyAsync(x => x.Code == code && x.Id != id, ct)) throw new ConflictException("A category with this code already exists.");
        await CheckCategoryDuplicates(request, id, ct);
        var before = new { c.Code, c.NameEn, c.NameAr, c.IsActive };
        c.Code = code; c.NameEn = request.NameEn.Trim(); c.NameAr = request.NameAr.Trim(); c.CodePrefixes = Clean(request.CodePrefixes); c.NameKeywords = Clean(request.NameKeywords); c.SortOrder = request.SortOrder; c.IsActive = request.IsActive;
        // Keep the name copied onto earn rules in step with the category.
        foreach (var r in await _db.EarnRules.Where(r => r.LoyaltyCategoryId == id).ToListAsync(ct)) r.Category = c.NameEn;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("loyalty.category_updated", nameof(LoyaltyCategory), c.Id, before, request, ct);
        return new LoyaltyCategoryDto
        {
            Id = c.Id, Code = c.Code, NameEn = c.NameEn, NameAr = c.NameAr, CodePrefixes = c.CodePrefixes, NameKeywords = c.NameKeywords, SortOrder = c.SortOrder, IsActive = c.IsActive,
            ProductCount = await _db.LoyaltyProducts.CountAsync(p => p.LoyaltyCategoryId == id, ct)
        };
    }

    // ------------------------------------------------------------------ card levels

    // GET /api/v1/admin/loyalty/tiers
    public async Task<List<TierDto>> ListTiers(CancellationToken ct) =>
        (await _db.MembershipTiers.AsNoTracking().OrderBy(t => t.Rank).ToListAsync(ct)).Select(LoyaltyEngine.ToDto).ToList();

    // GET /api/v1/loyalty/tiers  (public)
    public async Task<List<TierDto>> ListPublicTiers(CancellationToken ct) =>
        (await _engine.ActiveTiersAsync(ct)).Select(LoyaltyEngine.ToDto).ToList();

    // GET /api/v1/loyalty/programme (anonymous)
    public async Task<PublicProgrammeDto> GetPublicProgramme(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var setting = await _db.PointSettings.AsNoTracking().Where(p => p.EffectiveFrom <= now).OrderByDescending(p => p.EffectiveFrom).FirstOrDefaultAsync(ct)
                      ?? await _db.PointSettings.AsNoTracking().OrderBy(p => p.EffectiveFrom).FirstOrDefaultAsync(ct);
        var rule = await _db.RedeemRules.AsNoTracking().Where(r => r.IsActive && r.BusinessId == null && r.EffectiveFrom <= now && (r.EffectiveTo == null || r.EffectiveTo >= now))
            .OrderByDescending(r => r.EffectiveFrom).FirstOrDefaultAsync(ct);
        return new PublicProgrammeDto { PointValue = setting?.PointValue ?? 0, PendingDays = setting?.PendingDays ?? 0, ExpiryMonths = setting?.ExpiryMonths ?? 0, MinRedeemPoints = rule?.MinPoints ?? 0 };
    }

    // PUT /api/v1/admin/loyalty/tiers/{id}
    public async Task<TierDto> UpdateTier(Guid id, TierRequestDto request, CancellationToken ct)
    {
        var tiers = await _db.MembershipTiers.OrderBy(t => t.Rank).ToListAsync(ct);
        var tier = tiers.FirstOrDefault(t => t.Id == id) ?? throw new NotFoundException("Level not found.");
        var prev = tiers.LastOrDefault(t => t.Rank < tier.Rank);
        var next = tiers.FirstOrDefault(t => t.Rank > tier.Rank);

        if (tier.Rank == 1)
        {
            if (!request.IsActive) throw new BadRequestException("The first level cannot be switched off: every new member starts on it.");
            request.MinQualifyingSpend = 0; request.MinTransactions = 0; request.QualificationMonths = 0;
        }
        else
        {
            if (request.MinQualifyingSpend <= 0 && request.MinTransactions <= 0)
                throw new BadRequestException($"{tier.Code} needs at least one condition (spend or purchases), otherwise every member would move up straight away.");
            if (prev is not null && (request.MinQualifyingSpend < prev.MinQualifyingSpend || request.MinTransactions < prev.MinTransactions))
                throw new BadRequestException($"{tier.Code} cannot ask for less than {prev.Code}.");
            if (next is not null && (next.MinQualifyingSpend > 0 && request.MinQualifyingSpend > next.MinQualifyingSpend ||
                                     next.MinTransactions > 0 && request.MinTransactions > next.MinTransactions))
                throw new BadRequestException($"{tier.Code} cannot ask for more than {next.Code}.");
        }
        if (prev is not null && request.EarnMultiplier < prev.EarnMultiplier)
            throw new BadRequestException($"{tier.Code} must earn at least as many points as {prev.Code}.");

        var tn = request.NameEn.Trim();
        if (tiers.Any(t => t.Id != id && string.Equals(t.NameEn, tn, StringComparison.OrdinalIgnoreCase))) throw new ConflictException("Another level already has this name.");
        var before = ToTierSnapshot(tier);
        tier.NameEn = request.NameEn.Trim(); tier.NameAr = request.NameAr.Trim(); tier.ColorHex = request.ColorHex;
        tier.MinQualifyingSpend = request.MinQualifyingSpend; tier.MinTransactions = request.MinTransactions; tier.QualificationMonths = request.QualificationMonths;
        tier.EarnMultiplier = request.EarnMultiplier; tier.RedeemBonusPercent = request.RedeemBonusPercent; tier.UpgradeBonusPoints = request.UpgradeBonusPoints;
        tier.BenefitsEn = request.BenefitsEn; tier.BenefitsAr = request.BenefitsAr; tier.IsActive = request.IsActive;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("loyalty.tier_updated", nameof(MembershipTier), tier.Id, before, request, ct);
        return LoyaltyEngine.ToDto(tier);
    }

    private static object ToTierSnapshot(MembershipTier t) => new
    {
        t.Code, t.MinQualifyingSpend, t.MinTransactions, t.QualificationMonths, t.EarnMultiplier, t.RedeemBonusPercent, t.UpgradeBonusPoints, t.IsActive
    };

    // POST /api/v1/admin/loyalty/tiers/reevaluate
    /// <summary>Run after changing the conditions: moves up everyone who already meets the new ones. Returns how many moved.</summary>
    public async Task<int> ReevaluateAllMembers(CancellationToken ct)
    {
        var ids = await _db.Members.AsNoTracking().Where(m => m.Status == MemberStatus.Active).Select(m => m.Id).ToListAsync(ct);
        var moved = 0;
        foreach (var id in ids)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            var member = await _db.Members.FirstAsync(m => m.Id == id, ct);
            var result = await _engine.EvaluateTierAsync(member, ct);
            await tx.CommitAsync(ct);
            if (result.Upgraded) moved++;
            _db.ChangeTracker.Clear();
        }
        await _audit.LogAsync("loyalty.tiers_reevaluated", nameof(MembershipTier), null, null, new { checkedMembers = ids.Count, moved }, ct);
        return moved;
    }

    // GET /api/v1/me/tier
    public async Task<MemberTierDto> GetMyTier(CancellationToken ct)
    {
        var member = await _db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == _currentUser.UserId, ct) ?? throw new NotFoundException("Member not found.");
        return await _engine.BuildMemberTierAsync(member, ct);
    }

    // GET /api/v1/admin/members/{id}/tier
    public async Task<MemberTierDto> GetMemberTier(Guid memberId, CancellationToken ct)
    {
        var member = await _db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.Id == memberId, ct) ?? throw new NotFoundException("Member not found.");
        return await _engine.BuildMemberTierAsync(member, ct);
    }

    // ------------------------------------------------------------------ products (code -> category)

    // GET /api/v1/admin/loyalty/products
    public async Task<PagedResult<ProductDto>> ListProducts(ProductQuery query, CancellationToken ct)
    {
        var q = _db.LoyaltyProducts.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim();
            q = q.Where(p => p.ProductCode.Contains(s) || p.Name.Contains(s));
        }
        if (query.Unmapped == true) q = q.Where(p => p.LoyaltyCategoryId == null);
        if (query.LoyaltyCategoryId.HasValue) q = q.Where(p => p.LoyaltyCategoryId == query.LoyaltyCategoryId);
        if (query.BusinessId.HasValue) q = q.Where(p => p.BusinessId == query.BusinessId);

        var page = await q.OrderBy(p => p.ProductCode).ToPagedAsync(query, ct);
        var names = await _db.LoyaltyCategories.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.NameEn, ct);
        var sold = await SoldReceipts(page.Items.Select(p => p.ProductCode), query.BusinessId, ct);
        return new PagedResult<ProductDto>
        {
            Page = page.Page, PageSize = page.PageSize, TotalCount = page.TotalCount,
            Items = page.Items.Select(p => { var d = ToDto(p, names); d.Sold = sold.ContainsKey(p.ProductCode); d.SoldOnReceipt = sold.GetValueOrDefault(p.ProductCode); return d; }).ToList()
        };
    }

    private static ProductDto ToDto(LoyaltyProduct p, IDictionary<Guid, string> names) => new()
    {
        Id = p.Id, ProductCode = p.ProductCode, Name = p.Name, LoyaltyCategoryId = p.LoyaltyCategoryId,
        CategoryName = p.LoyaltyCategoryId.HasValue && names.TryGetValue(p.LoyaltyCategoryId.Value, out var n) ? n : null,
        BusinessId = p.BusinessId, ExternalCategory = p.ExternalCategory, Source = p.Source?.ToString(), SalePrice = p.SalePrice, Stock = p.StockQuantity, IsActive = p.IsActive
    };

    // POST /api/v1/admin/loyalty/products
    public async Task<ProductDto> CreateProduct(ProductRequestDto request, CancellationToken ct)
    {
        await ValidateProduct(request, ct);
        var code = request.ProductCode.Trim();
        if (await _db.LoyaltyProducts.AnyAsync(p => p.ProductCode == code && p.BusinessId == request.BusinessId, ct))
            throw new ConflictException("This product code is already in the list.");
        var p = new LoyaltyProduct
        {
            ProductCode = code, Name = request.Name?.Trim() ?? code, LoyaltyCategoryId = request.LoyaltyCategoryId,
            BusinessId = request.BusinessId, SalePrice = request.SalePrice, IsActive = request.IsActive
        };
        _db.LoyaltyProducts.Add(p);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("loyalty.product_created", nameof(LoyaltyProduct), p.Id, null, request, ct);
        return ToDto(p, await CategoryNames(ct));
    }

    // PUT /api/v1/admin/loyalty/products/{id}
    public async Task<ProductDto> UpdateProduct(Guid id, ProductRequestDto request, CancellationToken ct)
    {
        var p = await _db.LoyaltyProducts.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Product not found.");
        await ValidateProduct(request, ct);
        var code = request.ProductCode.Trim();
        if (await _db.LoyaltyProducts.AnyAsync(x => x.ProductCode == code && x.BusinessId == request.BusinessId && x.Id != id, ct))
            throw new ConflictException("This product code is already in the list.");
        var before = new { p.ProductCode, p.LoyaltyCategoryId, p.BusinessId, p.IsActive };
        p.ProductCode = code; p.Name = request.Name?.Trim() ?? p.Name; p.LoyaltyCategoryId = request.LoyaltyCategoryId;
        p.BusinessId = request.BusinessId; p.SalePrice = request.SalePrice; p.IsActive = request.IsActive;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("loyalty.product_updated", nameof(LoyaltyProduct), p.Id, before, request, ct);
        return ToDto(p, await CategoryNames(ct));
    }

    // GET /api/v1/pos/products/{code}
    /// <summary>Cashier screen: type or scan a product code and get its name, price and category. A product that belongs to the cashier's business wins over a shared one.</summary>
    public async Task<PosProductDto> PosProduct(string code, CancellationToken ct)
    {
        var c = (code ?? string.Empty).Trim();
        if (c.Length == 0) throw new BadRequestException("Enter a product code.");
        var business = _currentUser.BusinessId;
        var matches = await _db.LoyaltyProducts.AsNoTracking()
            .Where(p => p.IsActive && p.ProductCode == c && (p.BusinessId == null || p.BusinessId == business)).ToListAsync(ct);
        var p = matches.FirstOrDefault(x => x.BusinessId == business && business != null) ?? matches.FirstOrDefault()
                ?? throw new NotFoundException("This product code is not in the product list.");
        var names = await CategoryNames(ct);
        var soldOn = await SoldReceipts(new[] { p.ProductCode }, p.BusinessId ?? business, ct);
        return new PosProductDto
        {
            ProductCode = p.ProductCode, Name = p.Name, SalePrice = p.SalePrice,
            CategoryName = p.LoyaltyCategoryId.HasValue && names.TryGetValue(p.LoyaltyCategoryId.Value, out var n) ? n : null,
            Available = !soldOn.ContainsKey(p.ProductCode), SoldOnReceipt = soldOn.GetValueOrDefault(p.ProductCode)
        };
    }

    /// <summary>Product codes (from the list given) that are sold and not refunded, with the bill they were sold on.</summary>
    private async Task<Dictionary<string, string>> SoldReceipts(IEnumerable<string> codes, Guid? businessId, CancellationToken ct)
    {
        var list = codes.ToList();
        if (list.Count == 0) return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        // The "sold" marker is only extra information: if it cannot be read, the product list must still load.
        try {
        var rows = await (from l in _db.PosTransactionLines.AsNoTracking()
                          join t in _db.PosTransactions.AsNoTracking() on l.PosTransactionId equals t.Id
                          where l.RefundedAt == null && t.Status != Maskhur.Api.Common.TransactionStatus.Voided && l.ProductCode != null && list.Contains(l.ProductCode)
                                && (businessId == null || t.BusinessId == businessId)
                          select new { l.ProductCode, t.ReceiptNumber }).ToListAsync(ct);
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in rows) d[r.ProductCode!] = r.ReceiptNumber;
        return d;
        } catch (Exception) { return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); }
    }

    // POST /api/v1/admin/loyalty/products/apply-rules
    /// <summary>Gives every product that has no category one, using each category's code prefixes and name keywords. Choices made by hand are never changed.</summary>
    public async Task<ApplyRulesResultDto> ApplyCategoryRules(CancellationToken ct)
    {
        var categories = await _db.LoyaltyCategories.AsNoTracking().Where(c => c.IsActive).ToListAsync(ct);
        var products = await _db.LoyaltyProducts.Where(p => p.LoyaltyCategoryId == null).ToListAsync(ct);
        var result = new ApplyRulesResultDto { Checked = products.Count };
        foreach (var p in products)
        {
            var c = CategoryMatcher.Match(p.ProductCode, p.Name, categories);
            if (c is null) continue;
            p.LoyaltyCategoryId = c.Id;
            result.Assigned++;
            result.ByCategory[c.NameEn] = result.ByCategory.GetValueOrDefault(c.NameEn) + 1;
        }
        result.StillWithoutCategory = result.Checked - result.Assigned;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("loyalty.category_rules_applied", nameof(LoyaltyProduct), null, null, new { result.Checked, result.Assigned }, ct);
        return result;
    }

    private static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) ? null : string.Join("\n", CategoryMatcher.Split(v));

    // POST /api/v1/admin/loyalty/products/bulk
    public async Task<BulkProductsResultDto> BulkProducts(BulkProductsRequestDto request, CancellationToken ct)
    {
        if (request.Items.Count == 0) throw new BadRequestException("Nothing to import.");
        if (request.Items.Count > 2000) throw new BadRequestException("Import at most 2,000 products at a time.");
        var result = new BulkProductsResultDto();
        var activeCategories = await _db.LoyaltyCategories.AsNoTracking().Where(c => c.IsActive).ToListAsync(ct);
        var categoryIds = activeCategories.Select(c => c.Id).ToList();
        var existing = await _db.LoyaltyProducts.ToListAsync(ct);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < request.Items.Count; i++)
        {
            var item = request.Items[i];
            var code = item.ProductCode?.Trim();
            if (string.IsNullOrEmpty(code)) { result.Errors.Add($"Row {i + 1}: product code is empty."); continue; }
            if (item.LoyaltyCategoryId.HasValue && !categoryIds.Contains(item.LoyaltyCategoryId.Value)) { result.Errors.Add($"Row {i + 1} ({code}): category not found."); continue; }
            if (!seen.Add($"{item.BusinessId}|{code}")) { result.Errors.Add($"Row {i + 1} ({code}): duplicate in this file."); continue; }

            if (code.Length > 100) { result.Errors.Add($"Row {i + 1}: product code is longer than 100 characters."); continue; }
            Guid? sheetCategory = null;
            if (!item.LoyaltyCategoryId.HasValue && !string.IsNullOrWhiteSpace(item.CategoryName))
            {
                var cn = item.CategoryName.Trim();
                sheetCategory = activeCategories.FirstOrDefault(c => string.Equals(c.Code, cn, StringComparison.OrdinalIgnoreCase) || string.Equals(c.NameEn, cn, StringComparison.OrdinalIgnoreCase) || c.NameAr == cn)?.Id;
            }
            var wantedCategory = item.LoyaltyCategoryId ?? sheetCategory;
            var found = existing.FirstOrDefault(p => p.BusinessId == item.BusinessId && string.Equals(p.ProductCode, code, StringComparison.OrdinalIgnoreCase));
            if (found is null)
            {
                var name = item.Name?.Trim();
                if (string.IsNullOrEmpty(name)) name = code;
                if (name.Length > 200) name = name[..200];
                var p = new LoyaltyProduct { ProductCode = code, Name = name, LoyaltyCategoryId = wantedCategory ?? CategoryMatcher.Match(code, item.Name, activeCategories)?.Id, BusinessId = item.BusinessId, ExternalCategory = item.CategoryName?.Trim(), SalePrice = item.SalePrice, IsActive = item.IsActive };
                _db.LoyaltyProducts.Add(p);
                existing.Add(p);
                result.Created++;
                if (p.LoyaltyCategoryId.HasValue) result.Mapped++; else result.Unmapped++;
            }
            else
            {
                found.LoyaltyCategoryId = wantedCategory ?? found.LoyaltyCategoryId ?? CategoryMatcher.Match(code, item.Name ?? found.Name, activeCategories)?.Id;
                if (!string.IsNullOrWhiteSpace(item.Name)) found.Name = item.Name.Trim().Length > 200 ? item.Name.Trim()[..200] : item.Name.Trim();
                if (!string.IsNullOrWhiteSpace(item.CategoryName)) found.ExternalCategory = item.CategoryName.Trim();
                if (item.SalePrice.HasValue) found.SalePrice = item.SalePrice;
                found.IsActive = item.IsActive;
                result.Updated++;
                if (found.LoyaltyCategoryId.HasValue) result.Mapped++; else result.Unmapped++;
            }
        }
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("loyalty.products_imported", nameof(LoyaltyProduct), null, null, new { result.Created, result.Updated, errors = result.Errors.Count }, ct);
        return result;
    }

    // GET /api/v1/admin/loyalty/products/summary
    public async Task<ProductSummaryDto> ProductSummary(CancellationToken ct)
    {
        var names = await CategoryNames(ct);
        var groups = await _db.LoyaltyProducts.AsNoTracking().GroupBy(p => p.LoyaltyCategoryId).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
        var dto = new ProductSummaryDto();
        foreach (var g in groups)
        {
            dto.Total += g.Count;
            if (g.Key.HasValue) { dto.Mapped += g.Count; dto.ByCategory.Add(new ProductCategoryCountDto { LoyaltyCategoryId = g.Key, Name = names.TryGetValue(g.Key.Value, out var n) ? n : "?", Count = g.Count }); }
            else dto.Unmapped += g.Count;
        }
        dto.ByCategory = dto.ByCategory.OrderByDescending(x => x.Count).ToList();
        return dto;
    }

    private async Task ValidateProduct(ProductRequestDto r, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(r.ProductCode)) throw new BadRequestException("Product code is required.");
        if (r.LoyaltyCategoryId.HasValue && !await _db.LoyaltyCategories.AnyAsync(c => c.Id == r.LoyaltyCategoryId, ct)) throw new BadRequestException("Category not found.");
        if (r.BusinessId.HasValue && !await _db.Businesses.AnyAsync(b => b.Id == r.BusinessId, ct)) throw new BadRequestException("Business not found.");
    }

    private Task<Dictionary<Guid, string>> CategoryNames(CancellationToken ct) =>
        _db.LoyaltyCategories.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.NameEn, ct);
}