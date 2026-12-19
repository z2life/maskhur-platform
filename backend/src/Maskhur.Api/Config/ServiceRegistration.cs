// using Maskhur.Api.Authorization;
// using Maskhur.Api.Helpers;
// using Maskhur.Api.Modules.Audit.Services;
// using Maskhur.Api.Modules.Authentication.Services;
// using Maskhur.Api.Modules.Branches.Services;
// using Maskhur.Api.Modules.Businesses.Services;
// using Maskhur.Api.Modules.CardNotifications.Services;
// using Maskhur.Api.Modules.Earning.Services;
// using Maskhur.Api.Modules.Integrations.Services;
// using Maskhur.Api.Modules.Loyalty.Services;
// using Maskhur.Api.Modules.Members.Services;
// using Maskhur.Api.Modules.Offers.Services;
// using Maskhur.Api.Modules.Redemptions.Services;
// using Maskhur.Api.Modules.Refunds.Services;
// using Maskhur.Api.Modules.Reports.Services;
// using Maskhur.Api.Modules.Roles.Services;
// using Maskhur.Api.Modules.Settlements.Services;
// using Maskhur.Api.Modules.Staff.Services;
// using Maskhur.Api.Modules.Support.Services;
// using Maskhur.Api.Modules.Users.Services;
// using Maskhur.Api.Modules.Wallet.Services;


// namespace Maskhur.Api.Config;

// /// <summary>Registers every module service (concrete classes, no interfaces).</summary>
// public static class ServiceRegistration
// {
//     public static IServiceCollection AddMaskhurModules(this IServiceCollection services)
//     {
//         services.AddSingleton<JwtHelper>();
//         services.AddScoped<CurrentUser>();
//         services.AddSingleton<Maskhur.Api.Modules.Uploads.Services.ImageStorage>();

//         services.AddScoped<AuthService>();
//         services.AddScoped<StaffAuthService>();
//         services.AddScoped<UsersService>();
//         services.AddScoped<RolesService>();
//         services.AddScoped<MembersService>();
//         services.AddScoped<BusinessesService>();
//         services.AddScoped<BranchesService>();
//         services.AddScoped<StaffService>();
//         services.AddScoped<LoyaltyService>();
//         services.AddScoped<WalletService>();
//         services.AddScoped<EarningService>();
//         services.AddScoped<RedemptionsService>();
//         services.AddScoped<RefundsService>();
//         services.AddScoped<OffersService>();
//         services.AddScoped<CardService>();
//         services.AddScoped<NotificationsService>();
//         services.AddScoped<SettlementsService>();
//         services.AddScoped<SupportService>();
//         services.AddScoped<ReportsService>();
//         services.AddScoped<AuditService>();
//         services.AddScoped<TokenService>();
//         services.AddScoped<LedgerService>();
//         services.AddScoped<SmsService>();
//         services.AddScoped<OtpService>();
//         services.AddScoped<SetupService>();
//         services.AddScoped<OnlineRedemptionService>();

//         // Loyalty tiers, categories and the Odoo / Shopify integrations
//         services.AddScoped<LoyaltyEngine>();
//         services.AddScoped<IntegrationsService>();
//         services.AddScoped<PosApiService>();
//         services.AddSingleton<SecretProtector>();
//         services.AddScoped<OdooClient>();
//         services.AddScoped<ShopifyClient>();
//         services.AddDataProtection();
//         services.AddHostedService<LoyaltyMaintenanceWorker>();

//         return services;
//     }
// }

using Maskhur.Api.Authorization;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Audit.Services;
using Maskhur.Api.Modules.Authentication.Services;
using Maskhur.Api.Modules.Branches.Services;
using Maskhur.Api.Modules.Businesses.Services;
using Maskhur.Api.Modules.CardNotifications.Services;
using Maskhur.Api.Modules.Earning.Services;
using Maskhur.Api.Modules.Integrations.Services;
using Maskhur.Api.Modules.Loyalty.Services;
using Maskhur.Api.Modules.Members.Services;
using Maskhur.Api.Modules.Offers.Services;
using Maskhur.Api.Modules.Redemptions.Services;
using Maskhur.Api.Modules.Rewards.Services;
using Maskhur.Api.Modules.Refunds.Services;
using Maskhur.Api.Modules.Reports.Services;
using Maskhur.Api.Modules.Roles.Services;
using Maskhur.Api.Modules.Settlements.Services;
using Maskhur.Api.Modules.Staff.Services;
using Maskhur.Api.Modules.Support.Services;
using Maskhur.Api.Modules.Users.Services;
using Maskhur.Api.Modules.Wallet.Services;

namespace Maskhur.Api.Config;

/// <summary>Registers every module service (concrete classes, no interfaces).</summary>
public static class ServiceRegistration
{
    public static IServiceCollection AddMaskhurModules(this IServiceCollection services)
    {
        services.AddSingleton<JwtHelper>();
        services.AddScoped<CurrentUser>();
        services.AddSingleton<Maskhur.Api.Modules.Uploads.Services.ImageStorage>();

        services.AddScoped<AuthService>();
        services.AddScoped<StaffAuthService>();
        services.AddScoped<UsersService>();
        services.AddScoped<RolesService>();
        services.AddScoped<MembersService>();
        services.AddScoped<BusinessesService>();
        services.AddScoped<BranchesService>();
        services.AddScoped<StaffService>();
        services.AddScoped<LoyaltyService>();
        services.AddScoped<WalletService>();
        services.AddScoped<EarningService>();
        services.AddScoped<RedemptionsService>();
        services.AddScoped<OnlineRedemptionService>();
        services.AddScoped<CouponService>();
        services.AddScoped<ShopApiService>();
        services.AddScoped<RefundsService>();
        services.AddScoped<OffersService>();
        services.AddScoped<CardService>();
        services.AddScoped<NotificationsService>();
        services.AddScoped<SettlementsService>();
        services.AddScoped<SupportService>();
        services.AddScoped<ReportsService>();
        services.AddScoped<AuditService>();
        services.AddScoped<TokenService>();
        services.AddScoped<LedgerService>();
        services.AddScoped<SmsService>();
        services.AddScoped<OtpService>();
        services.AddScoped<SetupService>();

        // Loyalty tiers, categories and the Odoo / Shopify integrations
        services.AddScoped<LoyaltyEngine>();
        services.AddScoped<IntegrationsService>();
        services.AddScoped<PosApiService>();
        services.AddSingleton<SecretProtector>();
        services.AddScoped<OdooClient>();
        services.AddScoped<ShopifyClient>();
        services.AddDataProtection();
        services.AddHostedService<LoyaltyMaintenanceWorker>();
        services.AddSingleton<AutoSyncRunner>();
        services.AddHostedService<AutoSyncWorker>();

        return services;
    }
}