using Maskhur.Api.Authorization;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Loyalty.Models;
using Maskhur.Api.Modules.Roles.Models;
using Maskhur.Api.Modules.Users.Models;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // 1. Permissions
        var existing = await db.Permissions.Select(p => p.Code).ToListAsync();
        foreach (var code in Permissions.All.Except(existing))
            db.Permissions.Add(new Permission { Code = code, Description = code });
        await db.SaveChangesAsync();

        // 2. Initial roles (from the spec) and their permission sets
        var definitions = new Dictionary<string, Func<string, bool>>
        {
            ["Super Admin"] = _ => true,
            ["Programme Admin"] = c => !c.StartsWith("settlements.") && !c.StartsWith("roles.") &&
                                       !c.StartsWith("users.") && !c.StartsWith("audit.") && !c.StartsWith("pos.") &&
                                       !Permissions.SuperAdminOnly.Contains(c),
            ["Finance Specialist"] = c => c.StartsWith("settlements.") || c == Permissions.ReportsSettlements || c == Permissions.LoyaltyView,
            ["Customer Support"] = c => c == Permissions.MembersView || c.StartsWith("support.") || c == Permissions.WalletAdminView,
            ["Business Manager"] = c => c.StartsWith("business.") || c == Permissions.OffersCreate || c == Permissions.OffersUpdate,
            ["Branch Manager"] = c => c == Permissions.BusinessTransactionsView || c == Permissions.BusinessReportsView ||
                                      c == Permissions.BusinessStaffView || c.StartsWith("pos."),
            ["Cashier"] = c => c.StartsWith("pos."),
            ["Member"] = _ => false,
        };

        var allPermissions = await db.Permissions.ToListAsync();
        foreach (var (name, rule) in definitions)
        {
            var role = await db.Roles.FirstOrDefaultAsync(r => r.Name == name);
            if (role is null)
            {
                role = new Role { Name = name, IsSystem = true };
                db.Roles.Add(role);
                await db.SaveChangesAsync();
            }
            var have = await db.RolePermissions.Where(rp => rp.RoleId == role.Id).Select(rp => rp.PermissionId).ToListAsync();
            foreach (var p in allPermissions.Where(p => rule(p.Code) && !have.Contains(p.Id)))
                db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = p.Id });

            // Loyalty rules, tiers and integrations belong to the Super Admin only. Databases seeded by an
            // earlier version gave "loyalty.manage" to Programme Admin, so take it away again here.
            if (name != "Super Admin")
            {
                var superOnly = allPermissions.Where(p => Permissions.SuperAdminOnly.Contains(p.Code)).Select(p => p.Id).ToList();
                var revoke = await db.RolePermissions.Where(rp => rp.RoleId == role.Id && superOnly.Contains(rp.PermissionId)).ToListAsync();
                if (role.IsSystem) db.RolePermissions.RemoveRange(revoke);
            }
        }
        await db.SaveChangesAsync();

        // 3. Editable placeholder point setting (values live in the DB, never in code)
        if (!await db.PointSettings.AnyAsync())
        {
            db.PointSettings.Add(new PointSetting { PointValue = 0.010m, PendingDays = 7, ExpiryMonths = 24, EffectiveFrom = DateTime.UtcNow });
            await db.SaveChangesAsync();
        }

        await SeedLoyaltyAsync(db);

        // 4. Bootstrap Super Admin (development only, via configuration)
        var email = config["Seed:SuperAdmin:Email"]?.Trim().ToLowerInvariant();
        var password = config["Seed:SuperAdmin:Password"];
        if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(password) &&
            !await db.StaffUsers.AnyAsync(u => u.Email == email))
        {
            var user = new StaffUser
            {
                Email = email,
                FullName = config["Seed:SuperAdmin:FullName"] ?? "Platform Admin",
                PasswordHash = PasswordHelper.Hash(password),
                IsActive = true
            };
            db.StaffUsers.Add(user);
            var superAdmin = await db.Roles.FirstAsync(r => r.Name == "Super Admin");
            db.UserRoles.Add(new UserRole { StaffUserId = user.Id, RoleId = superAdmin.Id });
            await db.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Starting loyalty set-up: four categories, the four card levels, one earn rule per category and one redeem rule.
    /// Every number here is a placeholder that Super Admin edits in the portal; Finance must approve before launch.
    /// </summary>
    private static async Task SeedLoyaltyAsync(AppDbContext db)
    {
        if (!await db.LoyaltyCategories.AnyAsync())
        {
            db.LoyaltyCategories.AddRange(
                // Name words are checked in Sort order, first category with a hit wins. Edit freely in Loyalty rules > Categories.
                new LoyaltyCategory { Code = "SERVICES", NameEn = "Services", NameAr = "الخدمات", SortOrder = 1,
                    NameKeywords = "warranty, warrnty, repair, installation, insurance, applecare, تركيب, صيانة, ضمان" },
                new LoyaltyCategory { Code = "ACCESSORIES", NameEn = "Accessories", NameAr = "الإكسسوارات", SortOrder = 2,
                    NameKeywords = "case, cover, glass, protector, cable, charger, adapter, adaptor, power bank, powerbank, battery pack, power pack, strap, band, holder, stand, grip, hub, cord, mount, sleeve, skin, pouch, cleaner, sticker, film, wallet, tumbler, flash drive, memory card, micro card, كفر, حماية, شاحن, كيبل" },
                new LoyaltyCategory { Code = "GADGETS", NameEn = "Gadgets", NameAr = "الأدوات الذكية", SortOrder = 3,
                    NameKeywords = "watch, airpods, earbuds, earphone, headphone, headset, speaker, fitbit, tracker, airtag, camera, gimbal, drone, mouse, keyboard, router, controller, playstation, dualsense, dualshock, wireless" },
                new LoyaltyCategory { Code = "DEVICES", NameEn = "Devices", NameAr = "الأجهزة", SortOrder = 4,
                    NameKeywords = "iphone, ipad, galaxy, samsung, macbook, laptop, tablet, smartphone, matepad, pixel, huawei, xiaomi, redmi, infinix, honor, oppo, vivo, realme, tecno, mobile phone" });
            await db.SaveChangesAsync();
        }

        if (!await db.MembershipTiers.AnyAsync())
        {
            db.MembershipTiers.AddRange(
                new MembershipTier
                {
                    Code = "Blue", Rank = 1, NameEn = "Blue", NameAr = "الأزرق", ColorHex = "#1D4ED8",
                    MinQualifyingSpend = 0, MinTransactions = 0, QualificationMonths = 0,
                    EarnMultiplier = 1.00m, RedeemBonusPercent = 0, UpgradeBonusPoints = 0,
                    BenefitsEn = "Earn points on every purchase.", BenefitsAr = "اكسب نقاطاً على كل عملية شراء."
                },
                new MembershipTier
                {
                    Code = "Silver", Rank = 2, NameEn = "Silver", NameAr = "الفضي", ColorHex = "#94A3B8",
                    MinQualifyingSpend = 300, MinTransactions = 3, QualificationMonths = 12,
                    EarnMultiplier = 1.25m, RedeemBonusPercent = 0, UpgradeBonusPoints = 250,
                    BenefitsEn = "25% more points on every purchase.\nWelcome bonus points.", BenefitsAr = "نقاط أكثر بنسبة 25٪ على كل عملية شراء.\nنقاط ترحيبية."
                },
                new MembershipTier
                {
                    Code = "Gold", Rank = 3, NameEn = "Gold", NameAr = "الذهبي", ColorHex = "#C8A04A",
                    MinQualifyingSpend = 1000, MinTransactions = 10, QualificationMonths = 12,
                    EarnMultiplier = 1.50m, RedeemBonusPercent = 10, UpgradeBonusPoints = 500,
                    BenefitsEn = "50% more points on every purchase.\nUse points on a larger share of the bill.\nWelcome bonus points.", BenefitsAr = "نقاط أكثر بنسبة 50٪ على كل عملية شراء.\nاستخدم النقاط على جزء أكبر من الفاتورة.\nنقاط ترحيبية."
                },
                new MembershipTier
                {
                    Code = "Platinum", Rank = 4, NameEn = "Platinum", NameAr = "البلاتيني", ColorHex = "#334155",
                    MinQualifyingSpend = 2500, MinTransactions = 20, QualificationMonths = 12,
                    EarnMultiplier = 2.00m, RedeemBonusPercent = 20, UpgradeBonusPoints = 1000,
                    BenefitsEn = "Double points on every purchase.\nUse points on a much larger share of the bill.\nWelcome bonus points.", BenefitsAr = "نقاط مضاعفة على كل عملية شراء.\nاستخدم النقاط على جزء أكبر بكثير من الفاتورة.\nنقاط ترحيبية."
                });
            await db.SaveChangesAsync();
        }

        if (!await db.EarnRules.AnyAsync())
        {
            var rates = new Dictionary<string, decimal> { ["ACCESSORIES"] = 15m, ["DEVICES"] = 5m, ["SERVICES"] = 10m, ["GADGETS"] = 10m };
            foreach (var c in await db.LoyaltyCategories.ToListAsync())
                db.EarnRules.Add(new EarnRule
                {
                    LoyaltyCategoryId = c.Id, Category = c.NameEn, PointsPerCurrencyUnit = rates.GetValueOrDefault(c.Code, 10m),
                    EffectiveFrom = DateTime.UtcNow, IsActive = true
                });
            await db.SaveChangesAsync();
        }

        if (!await db.RedeemRules.AnyAsync())
        {
            db.RedeemRules.Add(new RedeemRule { MinPoints = 1000, MaxPercentOfBill = 50, EffectiveFrom = DateTime.UtcNow, IsActive = true });
            await db.SaveChangesAsync();
        }
    }
}
