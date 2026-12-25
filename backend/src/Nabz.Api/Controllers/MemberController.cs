using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Models;

namespace Nabz.Api.Controllers;

[ApiController, Route("api/member"), Authorize]
public sealed class MemberController(NabzDbContext db, UserManager<ApplicationUser> users, IConfiguration configuration) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? "";

    [HttpGet("profile")]
    public async Task<IActionResult> Profile()
    {
        var user = await users.FindByIdAsync(UserId);
        if (user is null) return Unauthorized();
        return Ok(new { user.Id, user.Email, user.DisplayName, user.Bio, user.AvatarUrl, user.WebsiteUrl, user.CreatedAtUtc });
    }

    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile(ProfileRequest request)
    {
        var user = await users.FindByIdAsync(UserId);
        if (user is null) return Unauthorized();
        if (!string.IsNullOrWhiteSpace(request.WebsiteUrl) && (!Uri.TryCreate(request.WebsiteUrl, UriKind.Absolute, out var website) || website.Scheme is not ("http" or "https")))
            return BadRequest(new { message = "آدرس وب‌سایت باید با HTTP یا HTTPS شروع شود." });
        if (!string.IsNullOrWhiteSpace(request.AvatarUrl) && !request.AvatarUrl.StartsWith("/uploads/", StringComparison.Ordinal) &&
            (!Uri.TryCreate(request.AvatarUrl, UriKind.Absolute, out var avatar) || avatar.Scheme is not ("http" or "https")))
            return BadRequest(new { message = "آدرس تصویر پروفایل معتبر نیست." });
        user.DisplayName = request.DisplayName.Trim();
        user.Bio = request.Bio?.Trim() ?? "";
        user.AvatarUrl = request.AvatarUrl?.Trim() ?? "";
        user.WebsiteUrl = request.WebsiteUrl?.Trim() ?? "";
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded) return BadRequest(new { errors = result.Errors.Select(x => x.Description) });
        return Ok(new { user.Id, user.Email, user.DisplayName, user.Bio, user.AvatarUrl, user.WebsiteUrl, user.CreatedAtUtc });
    }

    [HttpGet("follows")]
    public async Task<IActionResult> Follows()
    {
        var authors = await (from f in db.MemberAuthorFollows join u in db.Users on f.AuthorUserId equals u.Id where f.UserId == UserId select new { id = u.Id, name = u.DisplayName, avatarUrl = u.AvatarUrl }).ToListAsync();
        var categories = await db.MemberCategoryFollows.Where(x => x.UserId == UserId).Include(x => x.Category).Select(x => new { id = x.CategoryId, name = x.Category!.Name, slug = x.Category.Slug }).ToListAsync();
        return Ok(new { authors, categories });
    }

    [HttpPost("follows/authors/{authorId}")]
    public async Task<IActionResult> FollowAuthor(string authorId)
    {
        if (authorId == UserId) return BadRequest(new { message = "امکان دنبال‌کردن پروفایل خودتان وجود ندارد." });
        var author = await users.FindByIdAsync(authorId);
        if (author is null || author.LockoutEnd is not null) return NotFound();
        var roles = await users.GetRolesAsync(author);
        if (!roles.Any(x => x is "Author" or "Reporter" or "Editor")) return NotFound();
        if (!await db.MemberAuthorFollows.AnyAsync(x => x.UserId == UserId && x.AuthorUserId == authorId))
            db.MemberAuthorFollows.Add(new MemberAuthorFollow { UserId = UserId, AuthorUserId = authorId });
        await db.SaveChangesAsync(); return Ok(new { followed = true });
    }

    [HttpDelete("follows/authors/{authorId}")]
    public async Task<IActionResult> UnfollowAuthor(string authorId)
    {
        var item = await db.MemberAuthorFollows.SingleOrDefaultAsync(x => x.UserId == UserId && x.AuthorUserId == authorId);
        if (item is not null) { db.Remove(item); await db.SaveChangesAsync(); }
        return NoContent();
    }

    [HttpPost("follows/categories/{categoryId:int}")]
    public async Task<IActionResult> FollowCategory(int categoryId)
    {
        if (!await db.Categories.AnyAsync(x => x.Id == categoryId)) return NotFound();
        if (!await db.MemberCategoryFollows.AnyAsync(x => x.UserId == UserId && x.CategoryId == categoryId))
            db.MemberCategoryFollows.Add(new MemberCategoryFollow { UserId = UserId, CategoryId = categoryId });
        await db.SaveChangesAsync(); return Ok(new { followed = true });
    }

    [HttpDelete("follows/categories/{categoryId:int}")]
    public async Task<IActionResult> UnfollowCategory(int categoryId)
    {
        var item = await db.MemberCategoryFollows.SingleOrDefaultAsync(x => x.UserId == UserId && x.CategoryId == categoryId);
        if (item is not null) { db.Remove(item); await db.SaveChangesAsync(); }
        return NoContent();
    }

    [HttpGet("notifications")]
    public async Task<IActionResult> Notifications() => Ok(await db.MemberNotifications.Where(x => x.UserId == UserId).OrderByDescending(x => x.CreatedAtUtc).Take(50).ToListAsync());

    [HttpPatch("notifications/{id:long}/read")]
    public async Task<IActionResult> MarkRead(long id)
    {
        var item = await db.MemberNotifications.SingleOrDefaultAsync(x => x.Id == id && x.UserId == UserId);
        if (item is null) return NotFound(); item.IsRead = true; await db.SaveChangesAsync(); return NoContent();
    }

    [HttpGet("recommendations")]
    public async Task<IActionResult> Recommendations()
    {
        var now = DateTime.UtcNow;
        var hasPremium = await db.Users.AnyAsync(x => x.Id == UserId && x.SubscriptionExpiresAtUtc > now) || await db.SubscriptionGroupMembers.AnyAsync(m => m.UserId == UserId && m.Group!.IsActive && db.Users.Any(o => o.Id == m.Group.OwnerUserId && o.SubscriptionExpiresAtUtc > now));
        var authorIds = db.MemberAuthorFollows.Where(x => x.UserId == UserId).Select(x => x.AuthorUserId);
        var categoryIds = db.MemberCategoryFollows.Where(x => x.UserId == UserId).Select(x => x.CategoryId);
        var stories = await db.Stories.AsNoTracking().Where(x => x.IsPublished && x.PublishedAtUtc <= now && (!x.IsPremiumOnly || hasPremium) && (categoryIds.Contains(x.CategoryId) || (x.AuthorUserId != null && authorIds.Contains(x.AuthorUserId))))
            .OrderByDescending(x => x.PublishedAtUtc).Take(12)
            .Select(x => new { x.Id, x.Slug, x.Title, x.Excerpt, x.ImageUrl, x.AuthorName, category = x.Category!.Name, x.PublishedAtUtc, x.ReadTimeMinutes }).ToListAsync();
        if (stories.Count == 0) stories = await db.Stories.AsNoTracking().Where(x => x.IsPublished && x.PublishedAtUtc <= now && (!x.IsPremiumOnly || hasPremium)).OrderByDescending(x => x.ViewCount).Take(8)
            .Select(x => new { x.Id, x.Slug, x.Title, x.Excerpt, x.ImageUrl, x.AuthorName, category = x.Category!.Name, x.PublishedAtUtc, x.ReadTimeMinutes }).ToListAsync();
        return Ok(stories);
    }


    [HttpGet("group")]
    public async Task<IActionResult> GetGroup(CancellationToken ct)
    {
        var owned = await db.SubscriptionGroups.AsNoTracking().FirstOrDefaultAsync(x => x.OwnerUserId == UserId && x.IsActive, ct);
        var membership = await db.SubscriptionGroupMembers.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == UserId, ct);
        var group = owned ?? (membership is null ? null : await db.SubscriptionGroups.AsNoTracking().FirstOrDefaultAsync(x => x.Id == membership.GroupId && x.IsActive, ct));
        if (group is null) return Ok(new { group = (object?)null, members = Array.Empty<object>(), isOwner = false, canManage = false });
        var owner = await users.FindByIdAsync(group.OwnerUserId);
        var members = await (from m in db.SubscriptionGroupMembers join u in db.Users on m.UserId equals u.Id where m.GroupId == group.Id orderby m.AddedAtUtc select new { userId = u.Id, displayName = u.DisplayName, email = u.Email, addedAtUtc = m.AddedAtUtc }).ToListAsync(ct);
        return Ok(new { group = new { group.Id, group.Name, group.GroupType, group.MaxMembers, group.IsActive, group.CreatedAtUtc, expiresAtUtc = owner?.SubscriptionExpiresAtUtc }, members, isOwner = group.OwnerUserId == UserId, canManage = group.OwnerUserId == UserId });
    }

    [HttpPost("group")]
    public async Task<IActionResult> CreateGroup(CreateSubscriptionGroupRequest request, CancellationToken ct)
    {
        var owner = await users.FindByIdAsync(UserId);
        if (owner?.SubscriptionExpiresAtUtc is null || owner.SubscriptionExpiresAtUtc <= DateTime.UtcNow) return Conflict(new { message = "برای ایجاد اشتراک گروهی ابتدا باید اشتراک ویژه فعال داشته باشید." });
        if (await db.SubscriptionGroups.AnyAsync(x => x.OwnerUserId == UserId && x.IsActive, ct)) return Conflict(new { message = "شما از قبل یک گروه فعال دارید." });
        if (await db.SubscriptionGroupMembers.AnyAsync(x => x.UserId == UserId, ct)) return Conflict(new { message = "عضو یک گروه دیگر هستید و نمی‌توانید گروه جدید بسازید." });
        var type = request.GroupType?.Trim().ToLowerInvariant();
        var family = type == "family";
        if (!family && type != "organization") return BadRequest(new { message = "نوع گروه معتبر نیست." });
        var name = (request.Name ?? "").Trim();
        if (name.Length is < 2 or > 120) return BadRequest(new { message = "نام گروه باید بین ۲ تا ۱۲۰ نویسه باشد." });
        var group = new SubscriptionGroup { OwnerUserId = UserId, Name = name, GroupType = family ? "Family" : "Organization", MaxMembers = family ? 5 : 20 };
        db.SubscriptionGroups.Add(group);
        await db.SaveChangesAsync(ct);
        return Created("/api/member/group", new { group.Id, group.Name, group.GroupType, group.MaxMembers });
    }

    [HttpPost("group/members")]
    public async Task<IActionResult> AddGroupMember(AddSubscriptionGroupMemberRequest request, CancellationToken ct)
    {
        var group = await db.SubscriptionGroups.SingleOrDefaultAsync(x => x.OwnerUserId == UserId && x.IsActive, ct);
        if (group is null) return NotFound(new { message = "گروه فعالی برای مدیریت پیدا نشد." });
        var owner = await users.FindByIdAsync(UserId);
        if (owner?.SubscriptionExpiresAtUtc is null || owner.SubscriptionExpiresAtUtc <= DateTime.UtcNow) return Conflict(new { message = "اشتراک مالک گروه منقضی شده است." });
        var email = (request.Email ?? "").Trim();
        var member = await users.FindByEmailAsync(email);
        if (member is null || member.LockoutEnd > DateTimeOffset.UtcNow) return NotFound(new { message = "حساب فعال با این ایمیل در Ashkan Nabz پیدا نشد." });
        if (member.Id == UserId) return BadRequest(new { message = "مالک گروه به‌صورت خودکار دسترسی دارد." });
        if (await db.SubscriptionGroupMembers.AnyAsync(x => x.UserId == member.Id, ct) || await db.SubscriptionGroups.AnyAsync(x => x.OwnerUserId == member.Id && x.IsActive, ct)) return Conflict(new { message = "این کاربر عضو یا مالک یک گروه دیگر است." });
        var count = await db.SubscriptionGroupMembers.CountAsync(x => x.GroupId == group.Id, ct);
        if (count >= group.MaxMembers - 1) return Conflict(new { message = "ظرفیت گروه تکمیل شده است." });
        db.SubscriptionGroupMembers.Add(new SubscriptionGroupMember { GroupId = group.Id, UserId = member.Id, OrganizationRole = "Member" });
        db.MemberNotifications.Add(new MemberNotification { UserId = member.Id, Title = "دسترسی اشتراک گروهی", Message = $"شما به گروه «{group.Name}» در Ashkan Nabz اضافه شدید.", Link = "/account" });
        await db.SaveChangesAsync(ct);
        return Ok(new { message = "عضو با موفقیت اضافه شد.", member = new { member.Id, member.Email, member.DisplayName } });
    }

    [HttpDelete("group/members/{memberId}")]
    public async Task<IActionResult> RemoveGroupMember(string memberId, CancellationToken ct)
    {
        var group = await db.SubscriptionGroups.SingleOrDefaultAsync(x => x.OwnerUserId == UserId && x.IsActive, ct);
        if (group is null) return NotFound();
        var member = await db.SubscriptionGroupMembers.SingleOrDefaultAsync(x => x.GroupId == group.Id && x.UserId == memberId, ct);
        if (member is null) return NotFound();
        db.SubscriptionGroupMembers.Remove(member);
        db.MemberNotifications.Add(new MemberNotification { UserId = memberId, Title = "پایان دسترسی گروهی", Message = $"دسترسی گروهی شما از «{group.Name}» حذف شد.", Link = "/account" });
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("plans")]
    [AllowAnonymous]
    public IActionResult Plans() => Ok(new[] {
        new { code = "monthly", title = "اشتراک شخصی ماهانه", amount = configuration.GetValue("SubscriptionPlans:Monthly", 1490000m), currency = "IRR", durationDays = 30, features = new[] { "دسترسی به محتوای ویژه", "مطالعه بدون تبلیغات مزاحم", "خبرنامه اختصاصی" } },
        new { code = "annual", title = "اشتراک شخصی سالانه", amount = configuration.GetValue("SubscriptionPlans:Annual", 12900000m), currency = "IRR", durationDays = 365, features = new[] { "تمام امکانات ماهانه", "صرفه‌جویی نسبت به پرداخت ماهانه" } },
        new { code = "family_monthly", title = "اشتراک خانوادگی ماهانه · ۵ نفر", amount = configuration.GetValue("SubscriptionPlans:FamilyMonthly", 2490000m), currency = "IRR", durationDays = 30, features = new[] { "مالک + حداکثر ۴ عضو", "مدیریت اعضای خانواده", "دسترسی محتوای ویژه" } },
        new { code = "family_annual", title = "اشتراک خانوادگی سالانه · ۵ نفر", amount = configuration.GetValue("SubscriptionPlans:FamilyAnnual", 22900000m), currency = "IRR", durationDays = 365, features = new[] { "مالک + حداکثر ۴ عضو", "صرفه‌جویی در پرداخت سالانه" } },
        new { code = "organization_monthly", title = "اشتراک سازمانی ماهانه · ۲۰ نفر", amount = configuration.GetValue("SubscriptionPlans:OrganizationMonthly", 5990000m), currency = "IRR", durationDays = 30, features = new[] { "مالک + حداکثر ۱۹ عضو", "مدیریت دسترسی تیمی", "محتوای ویژه" } },
        new { code = "organization_annual", title = "اشتراک سازمانی سالانه · ۲۰ نفر", amount = configuration.GetValue("SubscriptionPlans:OrganizationAnnual", 54900000m), currency = "IRR", durationDays = 365, features = new[] { "مالک + حداکثر ۱۹ عضو", "پرداخت سالانه با تخفیف" } }
    });

    [HttpGet("subscription")]
    public async Task<IActionResult> Subscription()
    {
        var user = await users.FindByIdAsync(UserId);
        var order = await db.MemberSubscriptionOrders.Where(x => x.UserId == UserId && x.Status == "Paid").OrderByDescending(x => x.CreatedAtUtc).FirstOrDefaultAsync();
        var pending = await db.MemberSubscriptionOrders.Where(x => x.UserId == UserId && x.Status == "PendingPayment").OrderByDescending(x => x.CreatedAtUtc).FirstOrDefaultAsync();
        var active = user?.SubscriptionExpiresAtUtc > DateTime.UtcNow;
        return Ok(new { isActive = active, expiresAtUtc = user?.SubscriptionExpiresAtUtc, activeOrder = order, pendingOrder = pending, loyaltyPoints = user?.LoyaltyPoints ?? 0 });
    }

    [HttpPost("subscription/orders")]
    public async Task<IActionResult> CreateSubscriptionOrder(SubscriptionOrderRequest request)
    {
        var plans = new Dictionary<string, (string Title, decimal Amount, int Days)> {
            ["monthly"] = ("اشتراک شخصی ماهانه", configuration.GetValue("SubscriptionPlans:Monthly", 1490000m), 30),
            ["annual"] = ("اشتراک شخصی سالانه", configuration.GetValue("SubscriptionPlans:Annual", 12900000m), 365),
            ["family_monthly"] = ("اشتراک خانوادگی ماهانه", configuration.GetValue("SubscriptionPlans:FamilyMonthly", 2490000m), 30),
            ["family_annual"] = ("اشتراک خانوادگی سالانه", configuration.GetValue("SubscriptionPlans:FamilyAnnual", 22900000m), 365),
            ["organization_monthly"] = ("اشتراک سازمانی ماهانه", configuration.GetValue("SubscriptionPlans:OrganizationMonthly", 5990000m), 30),
            ["organization_annual"] = ("اشتراک سازمانی سالانه", configuration.GetValue("SubscriptionPlans:OrganizationAnnual", 54900000m), 365)
        };
        if (!plans.TryGetValue(request.PlanCode, out var plan)) return BadRequest(new { message = "طرح اشتراک معتبر نیست." });
        var isGroupPlan = request.PlanCode.StartsWith("family_", StringComparison.OrdinalIgnoreCase) || request.PlanCode.StartsWith("organization_", StringComparison.OrdinalIgnoreCase);
        var existingGroup = await db.SubscriptionGroups.SingleOrDefaultAsync(x => x.OwnerUserId == UserId && x.IsActive);
        if (isGroupPlan && existingGroup is not null && ((request.PlanCode.StartsWith("family_", StringComparison.OrdinalIgnoreCase) && existingGroup.GroupType != "Family") || (request.PlanCode.StartsWith("organization_", StringComparison.OrdinalIgnoreCase) && existingGroup.GroupType != "Organization")))
            return Conflict(new { message = "برای تغییر نوع اشتراک گروهی، ابتدا با پشتیبانی تماس بگیرید." });
        if (!isGroupPlan && existingGroup is not null) return Conflict(new { message = "برای مالک گروه، تمدید طرح گروهی را انتخاب کنید." });
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        if (await db.MemberSubscriptionOrders.AnyAsync(x => x.UserId == UserId && x.Status == "PendingPayment")) return Conflict(new { message = "یک سفارش پرداخت در انتظار دارید. ابتدا وضعیت آن را پیگیری کنید." });
        decimal discount = 0; PromotionCoupon? coupon = null; var amount = plan.Amount; var duration = plan.Days;
        if (!string.IsNullOrWhiteSpace(request.CouponCode))
        {
            var code = request.CouponCode.Trim().ToUpperInvariant(); var now = DateTime.UtcNow;
            coupon = await db.PromotionCoupons.SingleOrDefaultAsync(x => x.Code == code && x.IsActive && (x.OwnerUserId == null || x.OwnerUserId == UserId) && (x.StartsAtUtc == null || x.StartsAtUtc <= now) && (x.EndsAtUtc == null || x.EndsAtUtc >= now));
            if (coupon is null) return BadRequest(new { message = "کد تخفیف معتبر یا فعال نیست." });
            if (!string.IsNullOrEmpty(coupon.PlanCode) && coupon.PlanCode != request.PlanCode) return BadRequest(new { message = "این کد برای طرح انتخاب‌شده قابل استفاده نیست." });
            var reserved = await db.MemberSubscriptionOrders.CountAsync(x => x.CouponCode == coupon.Code && x.Status == "PendingPayment");
            if (coupon.MaxRedemptions.HasValue && coupon.RedeemedCount + reserved >= coupon.MaxRedemptions.Value) return Conflict(new { message = "ظرفیت استفاده از این کد تکمیل شده است." });
            if (await db.CouponRedemptions.AnyAsync(x => x.CouponId == coupon.Id && x.UserId == UserId)) return Conflict(new { message = "این کد قبلاً توسط حساب شما استفاده شده است." });
            discount = Math.Min(amount, Math.Round(amount * coupon.DiscountPercent / 100m, 0, MidpointRounding.AwayFromZero) + coupon.DiscountAmount);
            amount -= discount; duration += coupon.BonusDays;
        }
        if (amount > 0 && amount < 1000) return BadRequest(new { message = "مبلغ نهایی پس از تخفیف باید صفر یا حداقل ۱۰۰۰ ریال باشد." });
        var order = new MemberSubscriptionOrder { UserId = UserId, PlanCode = request.PlanCode, PlanTitle = plan.Title, Amount = amount, DiscountAmount = discount, CouponCode = coupon?.Code, DurationDays = duration, Currency = "IRR", Status = amount == 0 ? "Paid" : "PendingPayment", Provider = amount == 0 ? "Coupon" : "NotConfigured", PaidAtUtc = amount == 0 ? DateTime.UtcNow : null };
        db.MemberSubscriptionOrders.Add(order); await db.SaveChangesAsync();
        if (amount == 0)
        {
            var user = await users.FindByIdAsync(UserId); if (user is null) return Unauthorized();
            var now = DateTime.UtcNow; var begins = user.SubscriptionExpiresAtUtc is { } expiry && expiry > now ? expiry : now;
            user.SubscriptionExpiresAtUtc = begins.AddDays(duration); order.ExpiresAtUtc = user.SubscriptionExpiresAtUtc;
            if (request.PlanCode.StartsWith("family_", StringComparison.OrdinalIgnoreCase) || request.PlanCode.StartsWith("organization_", StringComparison.OrdinalIgnoreCase))
            {
                var family = request.PlanCode.StartsWith("family_", StringComparison.OrdinalIgnoreCase);
                db.SubscriptionGroups.Add(new SubscriptionGroup { OwnerUserId = UserId, Name = family ? $"خانواده {user.DisplayName}" : $"سازمان {user.DisplayName}", GroupType = family ? "Family" : "Organization", MaxMembers = family ? 5 : 20 });
            }
            if (coupon is not null) { db.CouponRedemptions.Add(new CouponRedemption { CouponId = coupon.Id, UserId = UserId, OrderId = order.Id }); coupon.RedeemedCount++; }
            db.LoyaltyLedgerEntries.Add(new LoyaltyLedgerEntry { UserId = UserId, Points = 0, Reason = "Coupon", OrderId = order.Id, Description = "فعال‌سازی اشتراک با کد هدیه" });
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
        return Created($"/api/member/subscription/orders/{order.Id}", new { order.Id, order.PlanTitle, order.Amount, order.DiscountAmount, order.Currency, order.Status, order.DurationDays, message = amount == 0 ? "اشتراک هدیه فعال شد." : "سفارش ثبت شد؛ برای پرداخت به درگاه متصل شوید." });
    }

    [HttpGet("loyalty")]
    public async Task<IActionResult> Loyalty()
    {
        var user = await users.FindByIdAsync(UserId);
        var entries = await db.LoyaltyLedgerEntries.AsNoTracking().Where(x => x.UserId == UserId).OrderByDescending(x => x.CreatedAtUtc).Take(30).Select(x => new { x.Id, x.Points, x.Reason, x.Description, x.CreatedAtUtc }).ToListAsync();
        return Ok(new { points = user?.LoyaltyPoints ?? 0, entries });
    }

    [HttpPost("loyalty/redeem")]
    public async Task<IActionResult> RedeemPoints(LoyaltyRedeemRequest request)
    {
        if (request.Points < 100 || request.Points % 100 != 0) return BadRequest(new { message = "امتیاز قابل تبدیل باید مضربی از ۱۰۰ و حداقل ۱۰۰ باشد." });
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var user = await users.FindByIdAsync(UserId); if (user is null) return Unauthorized();
        if (user.LoyaltyPoints < request.Points) return BadRequest(new { message = "امتیاز کافی برای این تبدیل ندارید." });
        var discount = request.Points * 1000m;
        var code = "LOYAL" + Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();
        user.LoyaltyPoints -= request.Points;
        db.LoyaltyLedgerEntries.Add(new LoyaltyLedgerEntry { UserId = UserId, Points = -request.Points, Reason = "Redeem", Description = $"تبدیل {request.Points} امتیاز به کد تخفیف" });
        db.PromotionCoupons.Add(new PromotionCoupon { Code = code, Title = "تخفیف وفاداری اعضا", DiscountAmount = discount, OwnerUserId = UserId, MaxRedemptions = 1, IsActive = true, EndsAtUtc = DateTime.UtcNow.AddDays(30) });
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return Ok(new { code, discountAmount = discount, message = "کد تخفیف اختصاصی شما ایجاد شد و تا ۳۰ روز اعتبار دارد." });
    }

    [HttpDelete("subscription/orders/{id:long}")]
    public async Task<IActionResult> CancelSubscriptionOrder(long id)
    {
        var order = await db.MemberSubscriptionOrders.SingleOrDefaultAsync(x => x.Id == id && x.UserId == UserId && x.Status == "PendingPayment");
        if (order is null) return NotFound();
        if (!string.IsNullOrWhiteSpace(order.Authority)) return Conflict(new { message = "برای این سفارش درخواست پرداخت در درگاه ایجاد شده است؛ تا تعیین وضعیت پرداخت امکان لغو مستقیم وجود ندارد." });
        order.Status = "Cancelled"; await db.SaveChangesAsync(); return NoContent();
    }

}

public sealed class ProfileRequest
{
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(120)] public string DisplayName { get; set; } = "";
    [System.ComponentModel.DataAnnotations.MaxLength(1000)] public string? Bio { get; set; }
    [System.ComponentModel.DataAnnotations.MaxLength(500)] public string? AvatarUrl { get; set; }
    [System.ComponentModel.DataAnnotations.MaxLength(500)] public string? WebsiteUrl { get; set; }
}
public sealed class LoyaltyRedeemRequest { [System.ComponentModel.DataAnnotations.Range(100, 2500)] public int Points { get; set; } }
public sealed class SubscriptionOrderRequest
{
    [System.ComponentModel.DataAnnotations.Required] public string PlanCode { get; set; } = "";
    [System.ComponentModel.DataAnnotations.MaxLength(40)] public string? CouponCode { get; set; }
}

public sealed class CreateSubscriptionGroupRequest
{
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(120)] public string Name { get; set; } = "";
    [System.ComponentModel.DataAnnotations.Required] public string GroupType { get; set; } = "Family";
}
public sealed class AddSubscriptionGroupMemberRequest
{
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.EmailAddress, System.ComponentModel.DataAnnotations.MaxLength(254)] public string Email { get; set; } = "";
}
