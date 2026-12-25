using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Models;

namespace Nabz.Api.Services;

public sealed class SubscriptionFulfillmentService(NabzDbContext db, UserManager<ApplicationUser> users)
{
    public async Task FulfillAsync(MemberSubscriptionOrder order, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(order.UserId) ?? throw new InvalidOperationException("Subscription owner was not found.");
        var now = DateTime.UtcNow;
        var start = user.SubscriptionExpiresAtUtc is { } expiry && expiry > now ? expiry : now;
        user.SubscriptionExpiresAtUtc = start.AddDays(order.DurationDays);
        order.ExpiresAtUtc = user.SubscriptionExpiresAtUtc;

        if (order.PlanCode.StartsWith("family_", StringComparison.OrdinalIgnoreCase) || order.PlanCode.StartsWith("organization_", StringComparison.OrdinalIgnoreCase))
        {
            var family = order.PlanCode.StartsWith("family_", StringComparison.OrdinalIgnoreCase);
            var existing = await db.SubscriptionGroups.SingleOrDefaultAsync(x => x.OwnerUserId == user.Id && x.IsActive, ct);
            if (existing is null)
                db.SubscriptionGroups.Add(new SubscriptionGroup { OwnerUserId = user.Id, Name = family ? $"خانواده {user.DisplayName}" : $"سازمان {user.DisplayName}", GroupType = family ? "Family" : "Organization", MaxMembers = family ? 5 : 20 });
            else { existing.GroupType = family ? "Family" : "Organization"; existing.MaxMembers = family ? 5 : 20; }
        }

        if (order.PlanCode.StartsWith("organization_", StringComparison.OrdinalIgnoreCase) &&
            !await db.OrganizationInvoices.AnyAsync(x => x.OrderId == order.Id, ct))
        {
            var group = await db.SubscriptionGroups.SingleOrDefaultAsync(x => x.OwnerUserId == user.Id && x.IsActive, ct);
            db.OrganizationInvoices.Add(new OrganizationInvoice
            {
                GroupId = group?.Id, OrderId = order.Id,
                InvoiceNumber = $"AN-{now:yyyy}-{order.Id:D8}",
                OwnerUserId = user.Id, CustomerName = user.DisplayName, CustomerEmail = user.Email ?? "",
                Description = order.PlanTitle, Subtotal = order.Amount + order.DiscountAmount,
                DiscountAmount = order.DiscountAmount, TotalAmount = order.Amount, Currency = order.Currency,
                Status = "Paid", IssuedAtUtc = order.PaidAtUtc ?? now
            });
        }

        var points = order.Amount > 0 ? Math.Max(1, (int)Math.Floor(order.Amount / 100_000m)) : 0;
        if (points > 0)
        {
            user.LoyaltyPoints += points;
            db.LoyaltyLedgerEntries.Add(new LoyaltyLedgerEntry { UserId = user.Id, Points = points, OrderId = order.Id, Description = $"امتیاز خرید اشتراک {order.PlanTitle}" });
        }

        if (!string.IsNullOrWhiteSpace(order.CouponCode))
        {
            var coupon = await db.PromotionCoupons.SingleOrDefaultAsync(x => x.Code == order.CouponCode, ct);
            if (coupon is not null && !await db.CouponRedemptions.AnyAsync(x => x.CouponId == coupon.Id && x.UserId == order.UserId, ct))
            {
                db.CouponRedemptions.Add(new CouponRedemption { CouponId = coupon.Id, UserId = order.UserId, OrderId = order.Id });
                coupon.RedeemedCount++;
            }
        }

        var referral = await db.ReferralRedemptions.SingleOrDefaultAsync(x => x.ReferredUserId == user.Id && !x.IsRewarded, ct);
        var isFirstPaidOrder = !await db.MemberSubscriptionOrders.AnyAsync(x => x.UserId == user.Id && x.Id != order.Id && x.Status == "Paid", ct);
        if (referral is not null && isFirstPaidOrder)
        {
            var referrer = await users.FindByIdAsync(referral.ReferrerUserId);
            if (referrer is not null)
            {
                referrer.LoyaltyPoints += referral.RewardPoints;
                user.LoyaltyPoints += referral.RewardPoints;
                db.LoyaltyLedgerEntries.Add(new LoyaltyLedgerEntry { UserId = referrer.Id, Points = referral.RewardPoints, Reason = "Referral", Description = $"پاداش دعوت دوست در Ashkan Nabz ({user.Email})" });
                db.LoyaltyLedgerEntries.Add(new LoyaltyLedgerEntry { UserId = user.Id, Points = referral.RewardPoints, Reason = "Referral", Description = "پاداش اولین خرید با کد دعوت" });
                db.MemberNotifications.Add(new MemberNotification { UserId = referrer.Id, Title = "پاداش دعوت", Message = $"با اولین خرید دعوت‌شده شما، {referral.RewardPoints} امتیاز دریافت کردید.", Link = "/account" });
                referral.IsRewarded = true; referral.RewardedAtUtc = now;
            }
        }
    }
}
