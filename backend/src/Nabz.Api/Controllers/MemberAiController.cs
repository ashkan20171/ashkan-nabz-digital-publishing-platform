using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Services;

namespace Nabz.Api.Controllers;

[ApiController, Authorize, EnableRateLimiting("ai-assist"), Route("api/member/ai")]
public sealed class MemberAiController(NabzDbContext db, IAiContentService ai) : ControllerBase
{
    [HttpGet("reading-guide")]
    public async Task<IActionResult> ReadingGuide(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var expiry = await db.Users.Where(u => u.Id == userId).Select(u => u.SubscriptionExpiresAtUtc).SingleOrDefaultAsync(ct);
        var hasSubscription = expiry.HasValue && expiry.Value > DateTime.UtcNow;
        if (!hasSubscription) hasSubscription = await db.SubscriptionGroupMembers.AnyAsync(m => m.UserId == userId && m.Group!.IsActive && db.Users.Any(o => o.Id == m.Group.OwnerUserId && o.SubscriptionExpiresAtUtc > DateTime.UtcNow), ct);
        var categoryIds = db.MemberCategoryFollows.Where(x => x.UserId == userId).Select(x => x.CategoryId);
        var authorIds = db.MemberAuthorFollows.Where(x => x.UserId == userId).Select(x => x.AuthorUserId);
        var stories = await db.Stories.AsNoTracking().Where(x => x.IsPublished && x.PublishedAtUtc <= DateTime.UtcNow && (!x.IsPremiumOnly || hasSubscription) && (categoryIds.Contains(x.CategoryId) || (x.AuthorUserId != null && authorIds.Contains(x.AuthorUserId))))
            .OrderByDescending(x => x.PublishedAtUtc).Take(8).Select(x => new { x.Title, x.Excerpt, Category = x.Category!.Name, x.AuthorName }).ToListAsync(ct);
        if (stories.Count == 0) stories = await db.Stories.AsNoTracking().Where(x => x.IsPublished && x.PublishedAtUtc <= DateTime.UtcNow && !x.IsPremiumOnly).OrderByDescending(x => x.ViewCount).Take(6).Select(x => new { x.Title, x.Excerpt, Category = x.Category!.Name, x.AuthorName }).ToListAsync(ct);
        if (stories.Count == 0) return Ok(new { guide = "هنوز مقاله‌ای برای پیشنهاد وجود ندارد.", stories });
        var data = string.Join("\n", stories.Select((x, i) => $"{i + 1}. {x.Title} | {x.Category} | {x.AuthorName} | {x.Excerpt}"));
        var guide = await ai.GenerateAsync("شما راهنمای مطالعه مجله فارسی هستید. فقط از فهرست مقاله‌های داده‌شده استفاده کن. یک پیشنهاد کوتاه و شخصی‌سازی‌شده به فارسی بنویس و دلیل انتخاب را بیان کن. عنوان یا مقاله جدید نساز.", data, ct);
        return guide is null ? StatusCode(503, new { message = "سرویس پیشنهاد هوشمند پیکربندی نشده است.", stories }) : Ok(new { guide, stories });
    }
}
