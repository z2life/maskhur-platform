namespace Maskhur.Api.Common;

public enum MemberStatus
{
    Active,
    Suspended,
    Blocked,
    PendingDeletion,
    Deleted
}

public enum LedgerEntryType
{
    Earned,
    EarnedPending,
    PendingReleased,
    RedemptionHold,
    RedemptionHoldReleased,
    Redeemed,
    EarnReversed,
    RedemptionReversed,
    Expired,
    AdjustmentCredit,
    AdjustmentDebit,
    /// <summary>Points still waiting to become available were taken back (refund). Added last so stored values keep their meaning.</summary>
    PendingReversed
}

public enum RedemptionStatus
{
    Hold,
    Confirmed,
    Cancelled,
    Expired
}

public enum TransactionStatus
{
    Completed,
    PartiallyRefunded,
    Refunded,
    Voided
}

public enum RefundType
{
    Full,
    Partial
}

public enum AdjustmentStatus
{
    Pending,
    Approved,
    Rejected
}

public enum OfferStatus
{
    Draft,
    PendingApproval,
    Approved,
    Rejected,
    Expired
}

public enum SettlementStatus
{
    Generated,
    Approved,
    Rejected,
    Paid
}

public enum TicketStatus
{
    Open,
    InProgress,
    Resolved,
    Closed
}

public enum NotificationChannel
{
    Push,
    Sms,
    InApp
}


public enum PosProvider
{
    Odoo,
    Shopify
}

public enum SaleSource
{
    Manual,
    Odoo,
    Shopify,
    Api
}
