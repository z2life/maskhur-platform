namespace Maskhur.Api.Authorization;

/// <summary>Generated from the endpoint inventory. One code per protected capability.</summary>
public static class Permissions
{
    /// <summary>Only the Super Admin role receives these. The seeder also removes them from every other system role.</summary>
    public static readonly string[] SuperAdminOnly = { "loyalty.manage", "integrations.manage", "integrations.view" };

    public const string UsersCreate = "users.create";
    public const string UsersView = "users.view";
    public const string UsersUpdate = "users.update";
    public const string UsersStatus = "users.status";
    public const string UsersResetPassword = "users.reset-password";
    public const string RolesCreate = "roles.create";
    public const string RolesView = "roles.view";
    public const string RolesUpdate = "roles.update";
    public const string RolesDelete = "roles.delete";
    public const string RolesAssign = "roles.assign";
    public const string MembersView = "members.view";
    public const string MembersStatus = "members.status";
    public const string BusinessesCreate = "businesses.create";
    public const string BusinessesView = "businesses.view";
    public const string BusinessesUpdate = "businesses.update";
    public const string BusinessesStatus = "businesses.status";
    public const string BranchesCreate = "branches.create";
    public const string BranchesUpdate = "branches.update";
    public const string BranchesStatus = "branches.status";
    public const string BusinessStaffCreate = "business.staff.create";
    public const string BusinessStaffView = "business.staff.view";
    public const string BusinessStaffUpdate = "business.staff.update";
    public const string LoyaltyView = "loyalty.view";
    /// <summary>Super Admin only: categories, earn rules, redeem rules, point values, tiers and the product list.</summary>
    public const string LoyaltyManage = "loyalty.manage";
    /// <summary>Super Admin only: connect Odoo / Shopify and create API keys.</summary>
    public const string IntegrationsManage = "integrations.manage";
    public const string IntegrationsView = "integrations.view";
    public const string WalletAdminView = "wallet.admin.view";
    public const string PosLookup = "pos.lookup";
    public const string PosTransactionsCreate = "pos.transactions.create";
    public const string PosTransactionsView = "pos.transactions.view";
    public const string BusinessTransactionsView = "business.transactions.view";
    public const string PointsRelease = "points.release";
    public const string PosRedemptionsCreate = "pos.redemptions.create";
    public const string PosRedemptionsView = "pos.redemptions.view";
    public const string PosRedemptionsConfirm = "pos.redemptions.confirm";
    public const string PosRefundsCreate = "pos.refunds.create";
    public const string PosRefundsView = "pos.refunds.view";
    public const string PointsAdjust = "points.adjust";
    public const string PointsAdjustApprove = "points.adjust.approve";
    public const string OffersCreate = "offers.create";
    public const string OffersUpdate = "offers.update";
    public const string OffersApprove = "offers.approve";
    public const string BannersManage = "banners.manage";
    public const string SettlementsView = "settlements.view";
    public const string SettlementsGenerate = "settlements.generate";
    public const string SettlementsApprove = "settlements.approve";
    public const string SettlementsPay = "settlements.pay";
    public const string SupportManage = "support.manage";
    public const string BusinessReportsView = "business.reports.view";
    public const string ReportsMembers = "reports.members";
    public const string ReportsPoints = "reports.points";
    public const string ReportsSettlements = "reports.settlements";
    public const string AuditView = "audit.view";

    public static readonly string[] All =
    {
        UsersCreate,
        UsersView,
        UsersUpdate,
        UsersStatus,
        UsersResetPassword,
        RolesCreate,
        RolesView,
        RolesUpdate,
        RolesDelete,
        RolesAssign,
        MembersView,
        MembersStatus,
        BusinessesCreate,
        BusinessesView,
        BusinessesUpdate,
        BusinessesStatus,
        BranchesCreate,
        BranchesUpdate,
        BranchesStatus,
        BusinessStaffCreate,
        BusinessStaffView,
        BusinessStaffUpdate,
        LoyaltyView,
        LoyaltyManage,
        IntegrationsManage,
        IntegrationsView,
        WalletAdminView,
        PosLookup,
        PosTransactionsCreate,
        PosTransactionsView,
        BusinessTransactionsView,
        PointsRelease,
        PosRedemptionsCreate,
        PosRedemptionsView,
        PosRedemptionsConfirm,
        PosRefundsCreate,
        PosRefundsView,
        PointsAdjust,
        PointsAdjustApprove,
        OffersCreate,
        OffersUpdate,
        OffersApprove,
        BannersManage,
        SettlementsView,
        SettlementsGenerate,
        SettlementsApprove,
        SettlementsPay,
        SupportManage,
        BusinessReportsView,
        ReportsMembers,
        ReportsPoints,
        ReportsSettlements,
        AuditView,
    };
}
