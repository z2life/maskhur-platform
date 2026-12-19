// // using Maskhur.Api.Common;
// // using Maskhur.Api.Modules.Authentication.Models;
// // using Maskhur.Api.Modules.Users.Models;
// // using Maskhur.Api.Modules.Roles.Models;
// // using Maskhur.Api.Modules.Members.Models;
// // using Maskhur.Api.Modules.Businesses.Models;
// // using Maskhur.Api.Modules.Branches.Models;
// // using Maskhur.Api.Modules.Staff.Models;
// // using Maskhur.Api.Modules.Loyalty.Models;
// // using Maskhur.Api.Modules.Wallet.Models;
// // using Maskhur.Api.Modules.Earning.Models;
// // using Maskhur.Api.Modules.Redemptions.Models;
// // using Maskhur.Api.Modules.Refunds.Models;
// // using Maskhur.Api.Modules.Offers.Models;
// // using Maskhur.Api.Modules.CardNotifications.Models;
// // using Maskhur.Api.Modules.Settlements.Models;
// // using Maskhur.Api.Modules.Support.Models;
// // using Maskhur.Api.Modules.Audit.Models;
// // using Maskhur.Api.Modules.Integrations.Models;
// // using Microsoft.EntityFrameworkCore;

// // namespace Maskhur.Api.Data;

// // public class AppDbContext : DbContext
// // {
// //     public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

// //     public DbSet<OtpRequest> OtpRequests => Set<OtpRequest>();
// //     public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
// //     public DbSet<StaffUser> StaffUsers => Set<StaffUser>();
// //     public DbSet<Role> Roles => Set<Role>();
// //     public DbSet<Permission> Permissions => Set<Permission>();
// //     public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
// //     public DbSet<UserRole> UserRoles => Set<UserRole>();
// //     public DbSet<Member> Members => Set<Member>();
// //     public DbSet<ConsentRecord> ConsentRecords => Set<ConsentRecord>();
// //     public DbSet<AccountDeletionRequest> AccountDeletionRequests => Set<AccountDeletionRequest>();
// //     public DbSet<Business> Businesses => Set<Business>();
// //     public DbSet<Branch> Branches => Set<Branch>();
// //     public DbSet<StaffBranchAssignment> StaffBranchAssignments => Set<StaffBranchAssignment>();
// //     public DbSet<EarnRule> EarnRules => Set<EarnRule>();
// //     public DbSet<RedeemRule> RedeemRules => Set<RedeemRule>();
// //     public DbSet<PointSetting> PointSettings => Set<PointSetting>();
// //     public DbSet<LoyaltyCategory> LoyaltyCategories => Set<LoyaltyCategory>();
// //     public DbSet<MembershipTier> MembershipTiers => Set<MembershipTier>();
// //     public DbSet<MemberTierHistory> MemberTierHistories => Set<MemberTierHistory>();
// //     public DbSet<LoyaltyProduct> LoyaltyProducts => Set<LoyaltyProduct>();
// //     public DbSet<PosIntegration> PosIntegrations => Set<PosIntegration>();
// //     public DbSet<PosTransactionLine> PosTransactionLines => Set<PosTransactionLine>();
// //     public DbSet<PointsWallet> PointsWallets => Set<PointsWallet>();
// //     public DbSet<PointsLedgerEntry> PointsLedgerEntries => Set<PointsLedgerEntry>();
// //     public DbSet<PosTransaction> PosTransactions => Set<PosTransaction>();
// //     public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
// //     public DbSet<PendingPointRelease> PendingPointReleases => Set<PendingPointRelease>();
// //     public DbSet<Redemption> Redemptions => Set<Redemption>();
// //     public DbSet<Refund> Refunds => Set<Refund>();
// //     public DbSet<PointAdjustment> PointAdjustments => Set<PointAdjustment>();
// //     public DbSet<Offer> Offers => Set<Offer>();
// //     public DbSet<Banner> Banners => Set<Banner>();
// //     public DbSet<CardToken> CardTokens => Set<CardToken>();
// //     public DbSet<DeviceRegistration> DeviceRegistrations => Set<DeviceRegistration>();
// //     public DbSet<Notification> Notifications => Set<Notification>();
// //     public DbSet<Settlement> Settlements => Set<Settlement>();
// //     public DbSet<SettlementPayment> SettlementPayments => Set<SettlementPayment>();
// //     public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
// //     public DbSet<SupportTicketMessage> SupportTicketMessages => Set<SupportTicketMessage>();
// //     public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

// //     protected override void ConfigureConventions(ModelConfigurationBuilder builder)
// //     {
// //         builder.Properties<decimal>().HavePrecision(18, 4);
// //         builder.Properties<string>().HaveMaxLength(256);   // override with [MaxLength] where needed
// //         // Postgres compares text case-sensitively; "citext" makes it behave like SQL Server (email, names, search ignore case).
// //         if (IsPostgres) builder.Properties<string>().HaveColumnType("citext");
// //     }

// //     private bool IsPostgres => Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true;

// //     protected override void OnModelCreating(ModelBuilder mb)
// //     {
// //         base.OnModelCreating(mb);
// //         if (IsPostgres) mb.HasPostgresExtension("citext");
// //         var bigText = IsPostgres ? "text" : "nvarchar(max)";

// //         // The global 256 default (ConfigureConventions) must never win over a [MaxLength]/[StringLength] written on a model.
// //         foreach (var entity in mb.Model.GetEntityTypes())
// //             foreach (var prop in entity.GetProperties().Where(x => x.ClrType == typeof(string)))
// //             {
// //                 var info = prop.PropertyInfo;
// //                 if (info is null) continue;
// //                 var max = info.GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.MaxLengthAttribute), true).Cast<System.ComponentModel.DataAnnotations.MaxLengthAttribute>().FirstOrDefault();
// //                 var str = info.GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.StringLengthAttribute), true).Cast<System.ComponentModel.DataAnnotations.StringLengthAttribute>().FirstOrDefault();
// //                 if (max is { Length: > 0 }) prop.SetMaxLength(max.Length);
// //                 else if (str is not null) prop.SetMaxLength(str.MaximumLength);
// //             }

// //         // Explicit sizes beat the global 256 default above (a data annotation alone was not enough in some builds).
// //         mb.Entity<Maskhur.Api.Modules.Loyalty.Models.LoyaltyCategory>(e =>
// //         {
// //             e.Property(x => x.CodePrefixes).HasMaxLength(4000);
// //             e.Property(x => x.NameKeywords).HasMaxLength(4000);
// //         });
// //         mb.Entity<Maskhur.Api.Modules.Offers.Models.Offer>().Property(x => x.ImageUrl).HasMaxLength(2000);
// //         mb.Entity<Maskhur.Api.Modules.Offers.Models.Banner>(e =>
// //         {
// //             e.Property(x => x.ImageUrl).HasMaxLength(2000);
// //             e.Property(x => x.LinkUrl).HasMaxLength(2000);
// //         });

// //         // Audit snapshots are whole JSON objects: they must never be cut at 256 characters.
// //         mb.Entity<Maskhur.Api.Modules.Audit.Models.AuditLog>(e =>
// //         {
// //             e.Property(x => x.OldValues).HasColumnType(bigText);
// //             e.Property(x => x.NewValues).HasColumnType(bigText);
// //         });
// //         mb.Entity<Maskhur.Api.Modules.Earning.Models.IdempotencyRecord>().Property(x => x.ResponseBody).HasColumnType(bigText);

// //         // Convention: a property named XxxId points to entity Xxx (restrict deletes, keeps ACID integrity).
// //         var entityTypes = mb.Model.GetEntityTypes().ToList();
// //         foreach (var entity in entityTypes)
// //         {
// //             foreach (var prop in entity.ClrType.GetProperties().Where(p => p.Name.EndsWith("Id") && p.Name != "Id"))
// //             {
// //                 var target = entityTypes.FirstOrDefault(t => t.ClrType.Name == prop.Name[..^2]);
// //                 if (target is null || target == entity) continue;
// //                 mb.Entity(entity.ClrType).HasOne(target.ClrType).WithMany()
// //                     .HasForeignKey(prop.Name).OnDelete(DeleteBehavior.Restrict);
// //             }
// //         }

// //         // Postgres has no automatic row-version column. The wallet row is locked (FOR UPDATE) when it is changed, so none is needed.
// //         if (IsPostgres)
// //             mb.Entity<Maskhur.Api.Modules.Wallet.Models.PointsWallet>().Property(x => x.RowVersion).IsConcurrencyToken(false).ValueGeneratedNever();

// //         // Unique constraints
// //         mb.Entity<Member>().HasIndex(x => x.PhoneNumber).IsUnique();
// //         mb.Entity<Member>().HasIndex(x => x.MembershipNumber).IsUnique();
// //         mb.Entity<StaffUser>().HasIndex(x => x.Email).IsUnique();
// //         mb.Entity<Role>().HasIndex(x => x.Name).IsUnique();
// //         mb.Entity<Permission>().HasIndex(x => x.Code).IsUnique();
// //         mb.Entity<PointsWallet>().HasIndex(x => x.MemberId).IsUnique();
// //         mb.Entity<RefreshToken>().HasIndex(x => x.TokenHash).IsUnique();
// //         mb.Entity<OtpRequest>().HasIndex(x => new { x.PhoneNumber, x.CreatedAt });
// //         mb.Entity<StaffBranchAssignment>().HasIndex(x => new { x.StaffUserId, x.BranchId }).IsUnique();
// //         mb.Entity<UserRole>().HasIndex(x => new { x.StaffUserId, x.RoleId, x.BusinessId, x.BranchId }).IsUnique();
// //         mb.Entity<RolePermission>().HasIndex(x => new { x.RoleId, x.PermissionId }).IsUnique();
// //         // Idempotency: the same key can never award points twice.
// //         mb.Entity<PosTransaction>().HasIndex(x => new { x.BusinessId, x.IdempotencyKey }).IsUnique();
// //         mb.Entity<Redemption>().HasIndex(x => new { x.BusinessId, x.IdempotencyKey }).IsUnique();
// //         mb.Entity<Refund>().HasIndex(x => new { x.PosTransactionId, x.IdempotencyKey }).IsUnique();
// //         mb.Entity<IdempotencyRecord>().HasIndex(x => new { x.Endpoint, x.IdempotencyKey }).IsUnique();
// //         mb.Entity<PointsLedgerEntry>().HasIndex(x => new { x.MemberId, x.CreatedAt });
// //         // Loyalty configuration
// //         mb.Entity<LoyaltyCategory>().HasIndex(x => x.Code).IsUnique();
// //         mb.Entity<MembershipTier>().HasIndex(x => x.Code).IsUnique();
// //         mb.Entity<MembershipTier>().HasIndex(x => x.Rank).IsUnique();
// //         mb.Entity<LoyaltyProduct>().HasIndex(x => new { x.BusinessId, x.ProductCode }).IsUnique();
// //         mb.Entity<PosIntegration>().HasIndex(x => x.ApiKeyHash).IsUnique();
// //         // A webhook that is delivered twice (Shopify and Odoo both retry) can never award points twice.
// //         mb.Entity<PosTransaction>().HasIndex(x => new { x.BusinessId, x.Source, x.ExternalReference })
// //             .IsUnique().HasFilter(IsPostgres ? "\"ExternalReference\" IS NOT NULL" : "[ExternalReference] IS NOT NULL");
// //         mb.Entity<MemberTierHistory>().HasIndex(x => new { x.MemberId, x.CreatedAt });
// //     }

// //     public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
// //     {
// //         ApplyRules();
// //         return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
// //     }

// //     public override int SaveChanges(bool acceptAllChangesOnSuccess)
// //     {
// //         ApplyRules();
// //         return base.SaveChanges(acceptAllChangesOnSuccess);
// //     }

// //     private void ApplyRules()
// //     {
// //         foreach (var entry in ChangeTracker.Entries())
// //         {
// //             // Ledger + audit trail are append-only: corrections are new reversing entries, never edits.
// //             if ((entry.Entity is PointsLedgerEntry || entry.Entity is AuditLog || entry.Entity is MemberTierHistory) &&
// //                 (entry.State == EntityState.Modified || entry.State == EntityState.Deleted))
// //                 throw new InvalidOperationException($"{entry.Entity.GetType().Name} is immutable.");

// //             if (entry.Entity is BaseEntity b && entry.State == EntityState.Modified)
// //                 b.UpdatedAt = DateTime.UtcNow;
// //         }
// //     }
// // }

// using Maskhur.Api.Common;
// using Maskhur.Api.Modules.Authentication.Models;
// using Maskhur.Api.Modules.Users.Models;
// using Maskhur.Api.Modules.Roles.Models;
// using Maskhur.Api.Modules.Members.Models;
// using Maskhur.Api.Modules.Businesses.Models;
// using Maskhur.Api.Modules.Branches.Models;
// using Maskhur.Api.Modules.Staff.Models;
// using Maskhur.Api.Modules.Loyalty.Models;
// using Maskhur.Api.Modules.Wallet.Models;
// using Maskhur.Api.Modules.Earning.Models;
// using Maskhur.Api.Modules.Redemptions.Models;
// using Maskhur.Api.Modules.Refunds.Models;
// using Maskhur.Api.Modules.Offers.Models;
// using Maskhur.Api.Modules.CardNotifications.Models;
// using Maskhur.Api.Modules.Settlements.Models;
// using Maskhur.Api.Modules.Support.Models;
// using Maskhur.Api.Modules.Audit.Models;
// using Maskhur.Api.Modules.Integrations.Models;
// using Microsoft.EntityFrameworkCore;

// namespace Maskhur.Api.Data;

// public class AppDbContext : DbContext
// {
//     public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

//     public DbSet<OtpRequest> OtpRequests => Set<OtpRequest>();
//     public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
//     public DbSet<StaffUser> StaffUsers => Set<StaffUser>();
//     public DbSet<Role> Roles => Set<Role>();
//     public DbSet<Permission> Permissions => Set<Permission>();
//     public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
//     public DbSet<UserRole> UserRoles => Set<UserRole>();
//     public DbSet<Member> Members => Set<Member>();
//     public DbSet<ConsentRecord> ConsentRecords => Set<ConsentRecord>();
//     public DbSet<AccountDeletionRequest> AccountDeletionRequests => Set<AccountDeletionRequest>();
//     public DbSet<Business> Businesses => Set<Business>();
//     public DbSet<Branch> Branches => Set<Branch>();
//     public DbSet<StaffBranchAssignment> StaffBranchAssignments => Set<StaffBranchAssignment>();
//     public DbSet<EarnRule> EarnRules => Set<EarnRule>();
//     public DbSet<RedeemRule> RedeemRules => Set<RedeemRule>();
//     public DbSet<PointSetting> PointSettings => Set<PointSetting>();
//     public DbSet<LoyaltyCategory> LoyaltyCategories => Set<LoyaltyCategory>();
//     public DbSet<MembershipTier> MembershipTiers => Set<MembershipTier>();
//     public DbSet<MemberTierHistory> MemberTierHistories => Set<MemberTierHistory>();
//     public DbSet<LoyaltyProduct> LoyaltyProducts => Set<LoyaltyProduct>();
//     public DbSet<PosIntegration> PosIntegrations => Set<PosIntegration>();
//     public DbSet<PosShop> PosShops => Set<PosShop>();
//     public DbSet<PosTransactionLine> PosTransactionLines => Set<PosTransactionLine>();
//     public DbSet<PointsWallet> PointsWallets => Set<PointsWallet>();
//     public DbSet<PointsLedgerEntry> PointsLedgerEntries => Set<PointsLedgerEntry>();
//     public DbSet<PosTransaction> PosTransactions => Set<PosTransaction>();
//     public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
//     public DbSet<PendingPointRelease> PendingPointReleases => Set<PendingPointRelease>();
//     public DbSet<Redemption> Redemptions => Set<Redemption>();
//     public DbSet<Refund> Refunds => Set<Refund>();
//     public DbSet<PointAdjustment> PointAdjustments => Set<PointAdjustment>();
//     public DbSet<Offer> Offers => Set<Offer>();
//     public DbSet<Banner> Banners => Set<Banner>();
//     public DbSet<CardToken> CardTokens => Set<CardToken>();
//     public DbSet<DeviceRegistration> DeviceRegistrations => Set<DeviceRegistration>();
//     public DbSet<Notification> Notifications => Set<Notification>();
//     public DbSet<Settlement> Settlements => Set<Settlement>();
//     public DbSet<SettlementPayment> SettlementPayments => Set<SettlementPayment>();
//     public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
//     public DbSet<SupportTicketMessage> SupportTicketMessages => Set<SupportTicketMessage>();
//     public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

//     protected override void ConfigureConventions(ModelConfigurationBuilder builder)
//     {
//         builder.Properties<decimal>().HavePrecision(18, 4);
//         builder.Properties<string>().HaveMaxLength(256);   // override with [MaxLength] where needed
//         // Postgres compares text case-sensitively; "citext" makes it behave like SQL Server (email, names, search ignore case).
//         if (IsPostgres) builder.Properties<string>().HaveColumnType("citext");
//     }

//     private bool IsPostgres => Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true;

//     protected override void OnModelCreating(ModelBuilder mb)
//     {
//         base.OnModelCreating(mb);
//         if (IsPostgres) mb.HasPostgresExtension("citext");
//         var bigText = IsPostgres ? "text" : "nvarchar(max)";

//         // The global 256 default (ConfigureConventions) must never win over a [MaxLength]/[StringLength] written on a model.
//         foreach (var entity in mb.Model.GetEntityTypes())
//             foreach (var prop in entity.GetProperties().Where(x => x.ClrType == typeof(string)))
//             {
//                 var info = prop.PropertyInfo;
//                 if (info is null) continue;
//                 var max = info.GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.MaxLengthAttribute), true).Cast<System.ComponentModel.DataAnnotations.MaxLengthAttribute>().FirstOrDefault();
//                 var str = info.GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.StringLengthAttribute), true).Cast<System.ComponentModel.DataAnnotations.StringLengthAttribute>().FirstOrDefault();
//                 if (max is { Length: > 0 }) prop.SetMaxLength(max.Length);
//                 else if (str is not null) prop.SetMaxLength(str.MaximumLength);
//             }

//         // Explicit sizes beat the global 256 default above (a data annotation alone was not enough in some builds).
//         mb.Entity<Maskhur.Api.Modules.Loyalty.Models.LoyaltyCategory>(e =>
//         {
//             e.Property(x => x.CodePrefixes).HasMaxLength(4000);
//             e.Property(x => x.NameKeywords).HasMaxLength(4000);
//         });
//         mb.Entity<Maskhur.Api.Modules.Offers.Models.Offer>().Property(x => x.ImageUrl).HasMaxLength(2000);
//         mb.Entity<Maskhur.Api.Modules.Offers.Models.Banner>(e =>
//         {
//             e.Property(x => x.ImageUrl).HasMaxLength(2000);
//             e.Property(x => x.LinkUrl).HasMaxLength(2000);
//         });

//         // Audit snapshots are whole JSON objects: they must never be cut at 256 characters.
//         mb.Entity<Maskhur.Api.Modules.Audit.Models.AuditLog>(e =>
//         {
//             e.Property(x => x.OldValues).HasColumnType(bigText);
//             e.Property(x => x.NewValues).HasColumnType(bigText);
//         });
//         mb.Entity<Maskhur.Api.Modules.Earning.Models.IdempotencyRecord>().Property(x => x.ResponseBody).HasColumnType(bigText);

//         // Convention: a property named XxxId points to entity Xxx (restrict deletes, keeps ACID integrity).
//         var entityTypes = mb.Model.GetEntityTypes().ToList();
//         foreach (var entity in entityTypes)
//         {
//             foreach (var prop in entity.ClrType.GetProperties().Where(p => p.Name.EndsWith("Id") && p.Name != "Id"))
//             {
//                 var target = entityTypes.FirstOrDefault(t => t.ClrType.Name == prop.Name[..^2]);
//                 if (target is null || target == entity) continue;
//                 mb.Entity(entity.ClrType).HasOne(target.ClrType).WithMany()
//                     .HasForeignKey(prop.Name).OnDelete(DeleteBehavior.Restrict);
//             }
//         }

//         // Postgres has no automatic row-version column. The wallet row is locked (FOR UPDATE) when it is changed, so none is needed.
//         if (IsPostgres)
//             mb.Entity<Maskhur.Api.Modules.Wallet.Models.PointsWallet>().Property(x => x.RowVersion).IsConcurrencyToken(false).ValueGeneratedNever();

//         // Unique constraints
//         mb.Entity<Member>().HasIndex(x => x.PhoneNumber).IsUnique();
//         mb.Entity<Member>().HasIndex(x => x.MembershipNumber).IsUnique();
//         mb.Entity<StaffUser>().HasIndex(x => x.Email).IsUnique();
//         mb.Entity<Role>().HasIndex(x => x.Name).IsUnique();
//         mb.Entity<Permission>().HasIndex(x => x.Code).IsUnique();
//         mb.Entity<PointsWallet>().HasIndex(x => x.MemberId).IsUnique();
//         mb.Entity<RefreshToken>().HasIndex(x => x.TokenHash).IsUnique();
//         mb.Entity<OtpRequest>().HasIndex(x => new { x.PhoneNumber, x.CreatedAt });
//         mb.Entity<StaffBranchAssignment>().HasIndex(x => new { x.StaffUserId, x.BranchId }).IsUnique();
//         mb.Entity<UserRole>().HasIndex(x => new { x.StaffUserId, x.RoleId, x.BusinessId, x.BranchId }).IsUnique();
//         mb.Entity<RolePermission>().HasIndex(x => new { x.RoleId, x.PermissionId }).IsUnique();
//         // Idempotency: the same key can never award points twice.
//         mb.Entity<PosTransaction>().HasIndex(x => new { x.BusinessId, x.IdempotencyKey }).IsUnique();
//         mb.Entity<Redemption>().HasIndex(x => new { x.BusinessId, x.IdempotencyKey }).IsUnique();
//         mb.Entity<Refund>().HasIndex(x => new { x.PosTransactionId, x.IdempotencyKey }).IsUnique();
//         mb.Entity<IdempotencyRecord>().HasIndex(x => new { x.Endpoint, x.IdempotencyKey }).IsUnique();
//         mb.Entity<PointsLedgerEntry>().HasIndex(x => new { x.MemberId, x.CreatedAt });
//         // Loyalty configuration
//         mb.Entity<LoyaltyCategory>().HasIndex(x => x.Code).IsUnique();
//         mb.Entity<MembershipTier>().HasIndex(x => x.Code).IsUnique();
//         mb.Entity<MembershipTier>().HasIndex(x => x.Rank).IsUnique();
//         mb.Entity<LoyaltyProduct>().HasIndex(x => new { x.BusinessId, x.ProductCode }).IsUnique();
//         mb.Entity<PosIntegration>().HasIndex(x => x.ApiKeyHash).IsUnique();
//         mb.Entity<PosShop>().HasIndex(x => new { x.PosIntegrationId, x.ExternalId }).IsUnique();
//         // A webhook that is delivered twice (Shopify and Odoo both retry) can never award points twice.
//         mb.Entity<PosTransaction>().HasIndex(x => new { x.BusinessId, x.Source, x.ExternalReference })
//             .IsUnique().HasFilter(IsPostgres ? "\"ExternalReference\" IS NOT NULL" : "[ExternalReference] IS NOT NULL");
//         mb.Entity<MemberTierHistory>().HasIndex(x => new { x.MemberId, x.CreatedAt });
//     }

//     public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
//     {
//         ApplyRules();
//         return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
//     }

//     public override int SaveChanges(bool acceptAllChangesOnSuccess)
//     {
//         ApplyRules();
//         return base.SaveChanges(acceptAllChangesOnSuccess);
//     }

//     private void ApplyRules()
//     {
//         foreach (var entry in ChangeTracker.Entries())
//         {
//             // Ledger + audit trail are append-only: corrections are new reversing entries, never edits.
//             if ((entry.Entity is PointsLedgerEntry || entry.Entity is AuditLog || entry.Entity is MemberTierHistory) &&
//                 (entry.State == EntityState.Modified || entry.State == EntityState.Deleted))
//                 throw new InvalidOperationException($"{entry.Entity.GetType().Name} is immutable.");

//             if (entry.Entity is BaseEntity b && entry.State == EntityState.Modified)
//                 b.UpdatedAt = DateTime.UtcNow;
//         }
//     }
// }

using Maskhur.Api.Common;
using Maskhur.Api.Modules.Authentication.Models;
using Maskhur.Api.Modules.Users.Models;
using Maskhur.Api.Modules.Roles.Models;
using Maskhur.Api.Modules.Members.Models;
using Maskhur.Api.Modules.Businesses.Models;
using Maskhur.Api.Modules.Branches.Models;
using Maskhur.Api.Modules.Staff.Models;
using Maskhur.Api.Modules.Loyalty.Models;
using Maskhur.Api.Modules.Wallet.Models;
using Maskhur.Api.Modules.Earning.Models;
using Maskhur.Api.Modules.Redemptions.Models;
using Maskhur.Api.Modules.Refunds.Models;
using Maskhur.Api.Modules.Offers.Models;
using Maskhur.Api.Modules.CardNotifications.Models;
using Maskhur.Api.Modules.Settlements.Models;
using Maskhur.Api.Modules.Support.Models;
using Maskhur.Api.Modules.Audit.Models;
using Maskhur.Api.Modules.Integrations.Models;
using Maskhur.Api.Modules.Rewards.Models;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<OtpRequest> OtpRequests => Set<OtpRequest>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<StaffUser> StaffUsers => Set<StaffUser>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<ConsentRecord> ConsentRecords => Set<ConsentRecord>();
    public DbSet<AccountDeletionRequest> AccountDeletionRequests => Set<AccountDeletionRequest>();
    public DbSet<Business> Businesses => Set<Business>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<StaffBranchAssignment> StaffBranchAssignments => Set<StaffBranchAssignment>();
    public DbSet<EarnRule> EarnRules => Set<EarnRule>();
    public DbSet<RedeemRule> RedeemRules => Set<RedeemRule>();
    public DbSet<PointSetting> PointSettings => Set<PointSetting>();
    public DbSet<LoyaltyCategory> LoyaltyCategories => Set<LoyaltyCategory>();
    public DbSet<MembershipTier> MembershipTiers => Set<MembershipTier>();
    public DbSet<MemberTierHistory> MemberTierHistories => Set<MemberTierHistory>();
    public DbSet<LoyaltyProduct> LoyaltyProducts => Set<LoyaltyProduct>();
    public DbSet<PosIntegration> PosIntegrations => Set<PosIntegration>();
    public DbSet<PosShop> PosShops => Set<PosShop>();
    public DbSet<Reward> Rewards => Set<Reward>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<PosTransactionLine> PosTransactionLines => Set<PosTransactionLine>();
    public DbSet<PointsWallet> PointsWallets => Set<PointsWallet>();
    public DbSet<PointsLedgerEntry> PointsLedgerEntries => Set<PointsLedgerEntry>();
    public DbSet<PosTransaction> PosTransactions => Set<PosTransaction>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
    public DbSet<PendingPointRelease> PendingPointReleases => Set<PendingPointRelease>();
    public DbSet<Redemption> Redemptions => Set<Redemption>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<PointAdjustment> PointAdjustments => Set<PointAdjustment>();
    public DbSet<Offer> Offers => Set<Offer>();
    public DbSet<Banner> Banners => Set<Banner>();
    public DbSet<CardToken> CardTokens => Set<CardToken>();
    public DbSet<DeviceRegistration> DeviceRegistrations => Set<DeviceRegistration>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Settlement> Settlements => Set<Settlement>();
    public DbSet<SettlementPayment> SettlementPayments => Set<SettlementPayment>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<SupportTicketMessage> SupportTicketMessages => Set<SupportTicketMessage>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<decimal>().HavePrecision(18, 4);
        builder.Properties<string>().HaveMaxLength(256);   // override with [MaxLength] where needed
        // Postgres compares text case-sensitively; "citext" makes it behave like SQL Server (email, names, search ignore case).
        if (IsPostgres) builder.Properties<string>().HaveColumnType("citext");
    }

    private bool IsPostgres => Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true;

    protected override void OnModelCreating(ModelBuilder mb)
    {
        base.OnModelCreating(mb);
        if (IsPostgres) mb.HasPostgresExtension("citext");
        var bigText = IsPostgres ? "text" : "nvarchar(max)";

        // The global 256 default (ConfigureConventions) must never win over a [MaxLength]/[StringLength] written on a model.
        foreach (var entity in mb.Model.GetEntityTypes())
            foreach (var prop in entity.GetProperties().Where(x => x.ClrType == typeof(string)))
            {
                var info = prop.PropertyInfo;
                if (info is null) continue;
                var max = info.GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.MaxLengthAttribute), true).Cast<System.ComponentModel.DataAnnotations.MaxLengthAttribute>().FirstOrDefault();
                var str = info.GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.StringLengthAttribute), true).Cast<System.ComponentModel.DataAnnotations.StringLengthAttribute>().FirstOrDefault();
                if (max is { Length: > 0 }) prop.SetMaxLength(max.Length);
                else if (str is not null) prop.SetMaxLength(str.MaximumLength);
            }

        // Explicit sizes beat the global 256 default above (a data annotation alone was not enough in some builds).
        mb.Entity<Maskhur.Api.Modules.Loyalty.Models.LoyaltyCategory>(e =>
        {
            e.Property(x => x.CodePrefixes).HasMaxLength(4000);
            e.Property(x => x.NameKeywords).HasMaxLength(4000);
        });
        mb.Entity<Maskhur.Api.Modules.Offers.Models.Offer>().Property(x => x.ImageUrl).HasMaxLength(2000);
        mb.Entity<Maskhur.Api.Modules.Offers.Models.Banner>(e =>
        {
            e.Property(x => x.ImageUrl).HasMaxLength(2000);
            e.Property(x => x.LinkUrl).HasMaxLength(2000);
        });

        // Audit snapshots are whole JSON objects: they must never be cut at 256 characters.
        mb.Entity<Maskhur.Api.Modules.Audit.Models.AuditLog>(e =>
        {
            e.Property(x => x.OldValues).HasColumnType(bigText);
            e.Property(x => x.NewValues).HasColumnType(bigText);
        });
        mb.Entity<Maskhur.Api.Modules.Earning.Models.IdempotencyRecord>().Property(x => x.ResponseBody).HasColumnType(bigText);

        // Convention: a property named XxxId points to entity Xxx (restrict deletes, keeps ACID integrity).
        var entityTypes = mb.Model.GetEntityTypes().ToList();
        foreach (var entity in entityTypes)
        {
            foreach (var prop in entity.ClrType.GetProperties().Where(p => p.Name.EndsWith("Id") && p.Name != "Id"))
            {
                var target = entityTypes.FirstOrDefault(t => t.ClrType.Name == prop.Name[..^2]);
                if (target is null || target == entity) continue;
                mb.Entity(entity.ClrType).HasOne(target.ClrType).WithMany()
                    .HasForeignKey(prop.Name).OnDelete(DeleteBehavior.Restrict);
            }
        }

        // Postgres has no automatic row-version column. The wallet row is locked (FOR UPDATE) when it is changed, so none is needed.
        if (IsPostgres)
            mb.Entity<Maskhur.Api.Modules.Wallet.Models.PointsWallet>().Property(x => x.RowVersion).IsConcurrencyToken(false).ValueGeneratedNever();

        // Unique constraints
        mb.Entity<Member>().HasIndex(x => x.PhoneNumber).IsUnique();
        mb.Entity<Member>().HasIndex(x => x.MembershipNumber).IsUnique();
        mb.Entity<StaffUser>().HasIndex(x => x.Email).IsUnique();
        mb.Entity<Role>().HasIndex(x => x.Name).IsUnique();
        mb.Entity<Permission>().HasIndex(x => x.Code).IsUnique();
        mb.Entity<PointsWallet>().HasIndex(x => x.MemberId).IsUnique();
        mb.Entity<RefreshToken>().HasIndex(x => x.TokenHash).IsUnique();
        mb.Entity<OtpRequest>().HasIndex(x => new { x.PhoneNumber, x.CreatedAt });
        mb.Entity<StaffBranchAssignment>().HasIndex(x => new { x.StaffUserId, x.BranchId }).IsUnique();
        mb.Entity<UserRole>().HasIndex(x => new { x.StaffUserId, x.RoleId, x.BusinessId, x.BranchId }).IsUnique();
        mb.Entity<RolePermission>().HasIndex(x => new { x.RoleId, x.PermissionId }).IsUnique();
        // Idempotency: the same key can never award points twice.
        mb.Entity<PosTransaction>().HasIndex(x => new { x.BusinessId, x.IdempotencyKey }).IsUnique();
        mb.Entity<Redemption>().HasIndex(x => new { x.BusinessId, x.IdempotencyKey }).IsUnique();
        mb.Entity<Refund>().HasIndex(x => new { x.PosTransactionId, x.IdempotencyKey }).IsUnique();
        mb.Entity<IdempotencyRecord>().HasIndex(x => new { x.Endpoint, x.IdempotencyKey }).IsUnique();
        mb.Entity<PointsLedgerEntry>().HasIndex(x => new { x.MemberId, x.CreatedAt });
        // Loyalty configuration
        mb.Entity<LoyaltyCategory>().HasIndex(x => x.Code).IsUnique();
        mb.Entity<MembershipTier>().HasIndex(x => x.Code).IsUnique();
        mb.Entity<MembershipTier>().HasIndex(x => x.Rank).IsUnique();
        mb.Entity<LoyaltyProduct>().HasIndex(x => new { x.BusinessId, x.ProductCode }).IsUnique();
        mb.Entity<PosIntegration>().HasIndex(x => x.ApiKeyHash).IsUnique();
        mb.Entity<PosShop>().HasIndex(x => new { x.PosIntegrationId, x.ExternalId }).IsUnique();
        mb.Entity<Reward>().HasIndex(x => x.BusinessId);
        mb.Entity<Coupon>().HasIndex(x => x.Code).IsUnique();
        mb.Entity<Coupon>().HasIndex(x => new { x.PosIntegrationId, x.IdempotencyKey }).IsUnique();
        mb.Entity<Coupon>().HasIndex(x => new { x.MemberId, x.Status });
        // A webhook that is delivered twice (Shopify and Odoo both retry) can never award points twice.
        mb.Entity<PosTransaction>().HasIndex(x => new { x.BusinessId, x.Source, x.ExternalReference })
            .IsUnique().HasFilter(IsPostgres ? "\"ExternalReference\" IS NOT NULL" : "[ExternalReference] IS NOT NULL");
        mb.Entity<MemberTierHistory>().HasIndex(x => new { x.MemberId, x.CreatedAt });
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ApplyRules();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyRules();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    private void ApplyRules()
    {
        foreach (var entry in ChangeTracker.Entries())
        {
            // Ledger + audit trail are append-only: corrections are new reversing entries, never edits.
            if ((entry.Entity is PointsLedgerEntry || entry.Entity is AuditLog || entry.Entity is MemberTierHistory) &&
                (entry.State == EntityState.Modified || entry.State == EntityState.Deleted))
                throw new InvalidOperationException($"{entry.Entity.GetType().Name} is immutable.");

            if (entry.Entity is BaseEntity b && entry.State == EntityState.Modified)
                b.UpdatedAt = DateTime.UtcNow;
        }
    }
}