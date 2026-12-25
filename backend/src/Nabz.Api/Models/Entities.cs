using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace Nabz.Api.Models;

public sealed class ApplicationUser : IdentityUser
{
    [MaxLength(120)] public string DisplayName { get; set; } = "";
    [MaxLength(1000)] public string Bio { get; set; } = "";
    [MaxLength(500)] public string AvatarUrl { get; set; } = "";
    [MaxLength(500)] public string WebsiteUrl { get; set; } = "";
    [MaxLength(24)] public string ReferralCode { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? SubscriptionExpiresAtUtc { get; set; }
    public int LoyaltyPoints { get; set; }
}
public sealed class Category
{
    public int Id { get; set; }
    [MaxLength(80)] public string Name { get; set; } = "";
    [MaxLength(100)] public string Slug { get; set; } = "";
    public ICollection<Story> Stories { get; set; } = new List<Story>();
}
public sealed class Story
{
    public int Id { get; set; }
    [MaxLength(180)] public string Slug { get; set; } = "";
    [MaxLength(240)] public string Title { get; set; } = "";
    [MaxLength(500)] public string Excerpt { get; set; } = "";
    public string Content { get; set; } = "";
    [MaxLength(120)] public string AuthorName { get; set; } = "";
    [MaxLength(300)] public string ImageUrl { get; set; } = "";
    [MaxLength(300)] public string ImageAlt { get; set; } = "";
    [MaxLength(500)] public string TagsCsv { get; set; } = "";
    public int ReadTimeMinutes { get; set; } = 5;
    public bool IsFeatured { get; set; }
    public bool IsPublished { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ScheduledAtUtc { get; set; }
    [MaxLength(70)] public string MetaTitle { get; set; } = "";
    [MaxLength(320)] public string MetaDescription { get; set; } = "";
    [MaxLength(500)] public string CanonicalUrl { get; set; } = "";
    [MaxLength(500)] public string SocialImageUrl { get; set; } = "";
    public bool RobotsNoIndex { get; set; }
    public bool IsPremiumOnly { get; set; }
    public long ViewCount { get; set; }
    public ICollection<StoryRevision> Revisions { get; set; } = new List<StoryRevision>();
    [MaxLength(450)] public string? AuthorUserId { get; set; }
    [MaxLength(450)] public string? ReviewedByUserId { get; set; }
    [MaxLength(24)] public string WorkflowStatus { get; set; } = "Draft";
    [MaxLength(2000)] public string ReviewNote { get; set; } = "";
    public DateTime? SubmittedAtUtc { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public int CategoryId { get; set; }
    public Category? Category { get; set; }
}
public sealed class NewsletterSubscriber
{
    public int Id { get; set; }
    [MaxLength(254)] public string Email { get; set; } = "";
    public DateTime SubscribedAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsConfirmed { get; set; }
    [MaxLength(64)] public string UnsubscribeToken { get; set; } = "";
    public DateTime? UnsubscribedAtUtc { get; set; }
}
public sealed class Comment
{
    public int Id { get; set; }
    public int StoryId { get; set; }
    public Story? Story { get; set; }
    [MaxLength(100)] public string Name { get; set; } = "";
    [MaxLength(254)] public string Email { get; set; } = "";
    [MaxLength(2000)] public string Body { get; set; } = "";
    public bool IsApproved { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class StoryRevision
{
    public long Id { get; set; }
    public int StoryId { get; set; }
    public Story? Story { get; set; }
    [MaxLength(240)] public string Title { get; set; } = "";
    [MaxLength(500)] public string Excerpt { get; set; } = "";
    public string Content { get; set; } = "";
    [MaxLength(120)] public string AuthorName { get; set; } = "";
    [MaxLength(256)] public string ChangedBy { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
public sealed class StoryView
{
    public long Id { get; set; }
    public int StoryId { get; set; }
    public Story? Story { get; set; }
    [MaxLength(64)] public string VisitorKey { get; set; } = "";
    public DateTime ViewedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class EditorialNotification
{
    public long Id { get; set; }
    [MaxLength(450)] public string UserId { get; set; } = "";
    [MaxLength(160)] public string Title { get; set; } = "";
    [MaxLength(1000)] public string Message { get; set; } = "";
    [MaxLength(300)] public string Link { get; set; } = "/admin/editorial";
    public bool IsRead { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class EditorialAuditLog
{
    public long Id { get; set; }
    public int StoryId { get; set; }
    [MaxLength(450)] public string ActorUserId { get; set; } = "";
    [MaxLength(120)] public string ActorName { get; set; } = "";
    [MaxLength(40)] public string Action { get; set; } = "";
    [MaxLength(2000)] public string Details { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}


public sealed class SitePage
{
    public int Id { get; set; }
    [MaxLength(160)] public string Slug { get; set; } = "";
    [MaxLength(240)] public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    [MaxLength(320)] public string MetaDescription { get; set; } = "";
    public bool IsPublished { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
public sealed class NavigationItem
{
    public int Id { get; set; }
    [MaxLength(100)] public string Label { get; set; } = "";
    [MaxLength(300)] public string Url { get; set; } = "";
    public int SortOrder { get; set; }
    public bool IsVisible { get; set; } = true;
    [MaxLength(24)] public string Location { get; set; } = "Header";
}
public sealed class Advertisement
{
    public int Id { get; set; }
    [MaxLength(160)] public string Name { get; set; } = "";
    [MaxLength(24)] public string Placement { get; set; } = "Sidebar";
    [MaxLength(500)] public string ImageUrl { get; set; } = "";
    [MaxLength(500)] public string TargetUrl { get; set; } = "";
    [MaxLength(160)] public string AltText { get; set; } = "";
    public DateTime? StartsAtUtc { get; set; }
    public DateTime? EndsAtUtc { get; set; }
    public bool IsActive { get; set; }
    public long ClickCount { get; set; }
}
public sealed class StoryContributor
{
    public int Id { get; set; }
    public int StoryId { get; set; }
    public Story? Story { get; set; }
    [MaxLength(120)] public string DisplayName { get; set; } = "";
    [MaxLength(450)] public string? UserId { get; set; }
    public int SortOrder { get; set; }
}

public sealed class StoryReaction
{
    public long Id { get; set; }
    public int StoryId { get; set; }
    public Story? Story { get; set; }
    [MaxLength(64)] public string VisitorKeyHash { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class StoryRating
{
    public long Id { get; set; }
    public int StoryId { get; set; }
    public Story? Story { get; set; }
    [MaxLength(64)] public string VisitorKeyHash { get; set; } = "";
    public byte Score { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}


public sealed class Poll
{
    public int Id { get; set; }
    [MaxLength(240)] public string Question { get; set; } = "";
    public bool IsActive { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? EndsAtUtc { get; set; }
    public ICollection<PollOption> Options { get; set; } = new List<PollOption>();
}
public sealed class PollOption
{
    public int Id { get; set; }
    public int PollId { get; set; }
    public Poll? Poll { get; set; }
    [MaxLength(180)] public string Text { get; set; } = "";
    public int SortOrder { get; set; }
}
public sealed class PollVote
{
    public long Id { get; set; }
    public int PollId { get; set; }
    public Poll? Poll { get; set; }
    public int PollOptionId { get; set; }
    public PollOption? PollOption { get; set; }
    [MaxLength(64)] public string VisitorKeyHash { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}


public sealed class MemberAuthorFollow
{
    public long Id { get; set; }
    [MaxLength(450)] public string UserId { get; set; } = "";
    [MaxLength(450)] public string AuthorUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
public sealed class MemberCategoryFollow
{
    public long Id { get; set; }
    [MaxLength(450)] public string UserId { get; set; } = "";
    public int CategoryId { get; set; }
    public Category? Category { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
public sealed class MemberNotification
{
    public long Id { get; set; }
    [MaxLength(450)] public string UserId { get; set; } = "";
    [MaxLength(160)] public string Title { get; set; } = "";
    [MaxLength(1000)] public string Message { get; set; } = "";
    [MaxLength(300)] public string Link { get; set; } = "/";
    public bool IsRead { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
public sealed class MemberSubscriptionOrder
{
    public long Id { get; set; }
    [MaxLength(450)] public string UserId { get; set; } = "";
    [MaxLength(40)] public string PlanCode { get; set; } = "";
    [MaxLength(120)] public string PlanTitle { get; set; } = "";
    public decimal Amount { get; set; }
    [MaxLength(8)] public string Currency { get; set; } = "IRR";
    [MaxLength(24)] public string Status { get; set; } = "PendingPayment";
    [MaxLength(100)] public string Provider { get; set; } = "NotConfigured";
    [MaxLength(160)] public string? ProviderReference { get; set; }
    [MaxLength(80)] public string? Authority { get; set; }
    [MaxLength(40)] public string? CouponCode { get; set; }
    public decimal DiscountAmount { get; set; }
    public int DurationDays { get; set; } = 30;
    public DateTime? PaidAtUtc { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class PromotionCoupon
{
    public int Id { get; set; }
    [MaxLength(40)] public string Code { get; set; } = "";
    [MaxLength(120)] public string Title { get; set; } = "";
    public int DiscountPercent { get; set; }
    public decimal DiscountAmount { get; set; }
    public int BonusDays { get; set; }
    public int? MaxRedemptions { get; set; }
    public int RedeemedCount { get; set; }
    public DateTime? StartsAtUtc { get; set; }
    public DateTime? EndsAtUtc { get; set; }
    [MaxLength(40)] public string? PlanCode { get; set; }
    [MaxLength(450)] public string? OwnerUserId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CouponRedemption
{
    public long Id { get; set; }
    public int CouponId { get; set; }
    public PromotionCoupon? Coupon { get; set; }
    [MaxLength(450)] public string UserId { get; set; } = "";
    public long OrderId { get; set; }
    public DateTime RedeemedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class LoyaltyLedgerEntry
{
    public long Id { get; set; }
    [MaxLength(450)] public string UserId { get; set; } = "";
    public int Points { get; set; }
    [MaxLength(40)] public string Reason { get; set; } = "Purchase";
    [MaxLength(240)] public string Description { get; set; } = "";
    public long? OrderId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}


public sealed class StoryEmbedding
{
    public int StoryId { get; set; }
    public Story? Story { get; set; }
    public string VectorJson { get; set; } = "[]";
    [MaxLength(100)] public string Model { get; set; } = "text-embedding-3-small";
    public DateTime IndexedAtUtc { get; set; } = DateTime.UtcNow;
}


public sealed class SubscriptionGroup
{
    public int Id { get; set; }
    [MaxLength(450)] public string OwnerUserId { get; set; } = "";
    [MaxLength(120)] public string Name { get; set; } = "";
    [MaxLength(24)] public string GroupType { get; set; } = "Family";
    public int MaxMembers { get; set; } = 5;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class SubscriptionGroupMember
{
    public long Id { get; set; }
    public int GroupId { get; set; }
    public SubscriptionGroup? Group { get; set; }
    [MaxLength(450)] public string UserId { get; set; } = "";
    [MaxLength(24)] public string OrganizationRole { get; set; } = "Member";
    public DateTime AddedAtUtc { get; set; } = DateTime.UtcNow;
}


public sealed class WalletTransaction
{
    public long Id { get; set; }
    [MaxLength(450)] public string UserId { get; set; } = "";
    [MaxLength(450)] public string ActorUserId { get; set; } = "";
    // Signed amount: positive credits, negative debits. Entries are append-only.
    public decimal Amount { get; set; }
    [MaxLength(16)] public string Kind { get; set; } = "Credit";
    [MaxLength(80)] public string Reference { get; set; } = "";
    [MaxLength(240)] public string Description { get; set; } = "";
    public long? RelatedOrderId { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class WalletTopUpOrder
{
    public long Id { get; set; }
    [MaxLength(450)] public string UserId { get; set; } = "";
    public decimal Amount { get; set; }
    [MaxLength(8)] public string Currency { get; set; } = "IRR";
    [MaxLength(24)] public string Status { get; set; } = "PendingPayment";
    [MaxLength(80)] public string? Authority { get; set; }
    [MaxLength(160)] public string? ProviderReference { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAtUtc { get; set; }
}

public sealed class ReferralRedemption
{
    public long Id { get; set; }
    [MaxLength(450)] public string ReferrerUserId { get; set; } = "";
    [MaxLength(450)] public string ReferredUserId { get; set; } = "";
    [MaxLength(24)] public string Code { get; set; } = "";
    public int RewardPoints { get; set; } = 100;
    public bool IsRewarded { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? RewardedAtUtc { get; set; }
}

public sealed class EmailCampaign
{
    public long Id { get; set; }
    [MaxLength(160)] public string Name { get; set; } = "";
    [MaxLength(180)] public string Subject { get; set; } = "";
    [MaxLength(12000)] public string BodyText { get; set; } = "";
    [MaxLength(24)] public string Status { get; set; } = "Draft";
    public int RecipientCount { get; set; }
    public int SentCount { get; set; }
    [MaxLength(2000)] public string LastError { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? SentAtUtc { get; set; }
}


public sealed class BackgroundJob
{
    public long Id { get; set; }
    [MaxLength(80)] public string JobType { get; set; } = "";
    [MaxLength(4000)] public string PayloadJson { get; set; } = "{}";
    [MaxLength(24)] public string Status { get; set; } = "Queued";
    public int Attempts { get; set; }
    public int MaxAttempts { get; set; } = 1;
    public DateTime AvailableAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LockedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    [MaxLength(2000)] public string LastError { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class EmailCampaignDelivery
{
    public long Id { get; set; }
    public long CampaignId { get; set; }
    public EmailCampaign? Campaign { get; set; }
    public int SubscriberId { get; set; }
    [MaxLength(254)] public string Email { get; set; } = "";
    [MaxLength(24)] public string Status { get; set; } = "Pending";
    public int Attempts { get; set; }
    [MaxLength(500)] public string LastError { get; set; } = "";
    public DateTime? SentAtUtc { get; set; }
}

public sealed class SubscriptionReminderLog
{
    public long Id { get; set; }
    [MaxLength(450)] public string UserId { get; set; } = "";
    public DateTime SubscriptionExpiresAtUtc { get; set; }
    [MaxLength(16)] public string ReminderType { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}


public sealed class OrganizationInvitation
{
    public long Id { get; set; }
    public int GroupId { get; set; }
    public SubscriptionGroup? Group { get; set; }
    [MaxLength(254)] public string Email { get; set; } = "";
    [MaxLength(64)] public string TokenHash { get; set; } = "";
    [MaxLength(24)] public string Status { get; set; } = "Pending";
    [MaxLength(24)] public string OrganizationRole { get; set; } = "Member";
    [MaxLength(450)] public string InvitedByUserId { get; set; } = "";
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? AcceptedAtUtc { get; set; }
}

public sealed class OrganizationInvoice
{
    public long Id { get; set; }
    public int? GroupId { get; set; }
    public long OrderId { get; set; }
    [MaxLength(40)] public string InvoiceNumber { get; set; } = "";
    [MaxLength(450)] public string OwnerUserId { get; set; } = "";
    [MaxLength(160)] public string CustomerName { get; set; } = "";
    [MaxLength(254)] public string CustomerEmail { get; set; } = "";
    [MaxLength(120)] public string Description { get; set; } = "";
    public decimal Subtotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    [MaxLength(8)] public string Currency { get; set; } = "IRR";
    [MaxLength(24)] public string Status { get; set; } = "Paid";
    public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;
}


public sealed class SupportTicket
{
    public long Id { get; set; }
    [MaxLength(450)] public string UserId { get; set; } = "";
    [MaxLength(24)] public string TicketNumber { get; set; } = "";
    [MaxLength(180)] public string Subject { get; set; } = "";
    [MaxLength(32)] public string Category { get; set; } = "General";
    [MaxLength(16)] public string Priority { get; set; } = "Normal";
    [MaxLength(20)] public string Status { get; set; } = "Open";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ClosedAtUtc { get; set; }
    public ICollection<SupportTicketMessage> Messages { get; set; } = new List<SupportTicketMessage>();
}

public sealed class SupportTicketAttachment
{
    public long Id { get; set; }
    public long TicketId { get; set; }
    public SupportTicket? Ticket { get; set; }
    [MaxLength(450)] public string UploadedByUserId { get; set; } = "";
    [MaxLength(180)] public string OriginalFileName { get; set; } = "";
    [MaxLength(120)] public string StoredFileName { get; set; } = "";
    [MaxLength(100)] public string ContentType { get; set; } = "application/octet-stream";
    public long SizeBytes { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class SupportTicketMessage
{
    public long Id { get; set; }
    public long TicketId { get; set; }
    public SupportTicket? Ticket { get; set; }
    [MaxLength(450)] public string SenderUserId { get; set; } = "";
    [MaxLength(16)] public string SenderRole { get; set; } = "Customer";
    [MaxLength(5000)] public string Body { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
