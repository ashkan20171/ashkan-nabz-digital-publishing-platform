using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;

namespace Nabz.Api.Controllers;

[ApiController, Authorize, Route("api/v1/mobile")]
public sealed class MobileV1Controller(NabzDbContext db) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? "";

    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var user = await db.Users.AsNoTracking().Where(x => x.Id == UserId)
            .Select(x => new { x.Id, x.Email, x.DisplayName, x.AvatarUrl, x.SubscriptionExpiresAtUtc, x.LoyaltyPoints, x.ReferralCode })
            .SingleOrDefaultAsync(ct);
        return user is null ? NotFound() : Ok(new { apiVersion = "1", user });
    }

    [HttpGet("stories")]
    [AllowAnonymous]
    public async Task<IActionResult> Stories([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 50);
        var now = DateTime.UtcNow;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var hasPremium = !string.IsNullOrWhiteSpace(userId) && (await db.Users.AnyAsync(x=>x.Id==userId && x.SubscriptionExpiresAtUtc>now,ct) || await db.SubscriptionGroupMembers.AnyAsync(m=>m.UserId==userId && m.Group!.IsActive && db.Users.Any(o=>o.Id==m.Group.OwnerUserId && o.SubscriptionExpiresAtUtc>now),ct));
        var query = db.Stories.AsNoTracking().Where(x=>x.IsPublished && x.PublishedAtUtc<=now && (!x.IsPremiumOnly || hasPremium)).OrderByDescending(x=>x.PublishedAtUtc);
        var total = await query.CountAsync(ct);
        var items = await query.Skip((page-1)*pageSize).Take(pageSize).Select(x=>new { x.Id,x.Slug,x.Title,x.Excerpt,x.ImageUrl,x.AuthorName,category=x.Category!.Name,x.PublishedAtUtc,x.ReadTimeMinutes,x.IsPremiumOnly }).ToListAsync(ct);
        return Ok(new { apiVersion="1", page, pageSize, total, items });
    }

    [HttpGet("subscription")]
    public async Task<IActionResult> Subscription(CancellationToken ct)
    {
        var now=DateTime.UtcNow;
        var user=await db.Users.AsNoTracking().Where(x=>x.Id==UserId).Select(x=>new { x.SubscriptionExpiresAtUtc }).SingleOrDefaultAsync(ct);
        var group=await (from m in db.SubscriptionGroupMembers join g in db.SubscriptionGroups on m.GroupId equals g.Id where m.UserId==UserId && g.IsActive select new { g.Name,g.GroupType,g.OwnerUserId }).SingleOrDefaultAsync(ct);
        var ownerExpiry=group is null ? null : await db.Users.Where(x=>x.Id==group.OwnerUserId).Select(x=>x.SubscriptionExpiresAtUtc).SingleOrDefaultAsync(ct);
        return Ok(new { apiVersion="1", personalExpiresAtUtc=user?.SubscriptionExpiresAtUtc, group=group is null?null:new { group.Name,group.GroupType,expiresAtUtc=ownerExpiry }, isPremium=(user?.SubscriptionExpiresAtUtc>now)||(ownerExpiry>now) });
    }

    [HttpGet("categories")]
    [AllowAnonymous]
    public async Task<IActionResult> Categories(CancellationToken ct) => Ok(await db.Categories.AsNoTracking().OrderBy(x=>x.Name).Select(x=>new { x.Id,x.Name,x.Slug }).ToListAsync(ct));

    [HttpGet("stories/{slug}")]
    [AllowAnonymous]
    public async Task<IActionResult> Story(string slug, CancellationToken ct)
    {
        var now=DateTime.UtcNow; var story=await db.Stories.AsNoTracking().Include(x=>x.Category).Where(x=>x.Slug==slug && x.IsPublished && x.PublishedAtUtc<=now).FirstOrDefaultAsync(ct);
        if(story is null) return NotFound();
        var userId=User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var premium=!string.IsNullOrWhiteSpace(userId) && (await db.Users.AnyAsync(x=>x.Id==userId && x.SubscriptionExpiresAtUtc>now,ct) || await db.SubscriptionGroupMembers.AnyAsync(m=>m.UserId==userId && m.Group!.IsActive && db.Users.Any(o=>o.Id==m.Group.OwnerUserId && o.SubscriptionExpiresAtUtc>now),ct));
        return Ok(new { apiVersion="1", story.Id,story.Slug,story.Title,story.Excerpt,content=story.IsPremiumOnly&&!premium?null:story.Content,story.AuthorName,category=story.Category!.Name,story.ImageUrl,story.PublishedAtUtc,story.ReadTimeMinutes,story.IsPremiumOnly,isLocked=story.IsPremiumOnly&&!premium });
    }

    [HttpGet("notifications")]
    public async Task<IActionResult> Notifications([FromQuery] int take = 30, CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 100);
        return Ok(await db.MemberNotifications.AsNoTracking().Where(x => x.UserId == UserId)
            .OrderByDescending(x => x.CreatedAtUtc).Take(take)
            .Select(x => new { x.Id, x.Title, x.Message, x.Link, x.IsRead, x.CreatedAtUtc }).ToListAsync(ct));
    }

    [HttpPost("notifications/{id:long}/read")]
    public async Task<IActionResult> MarkRead(long id, CancellationToken ct)
    {
        var changed = await db.MemberNotifications.Where(x => x.Id == id && x.UserId == UserId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsRead, true), ct);
        return changed == 0 ? NotFound() : NoContent();
    }
}
