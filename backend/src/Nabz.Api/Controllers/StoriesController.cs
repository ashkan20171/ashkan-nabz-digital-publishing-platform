using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Contracts;
using Nabz.Api.Models;

namespace Nabz.Api.Controllers;
[ApiController,Route("api/[controller]")]
public sealed class StoriesController(NabzDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<object>> Get([FromQuery]string? q,[FromQuery]string? category,[FromQuery]int page=1,[FromQuery]int pageSize=12)
    {
        page=Math.Max(1,page); pageSize=Math.Clamp(pageSize,1,50);
        var query=db.Stories.AsNoTracking().Include(x=>x.Category).Where(x=>x.IsPublished);
        if(!string.IsNullOrWhiteSpace(q)) query=query.Where(x=>x.Title.Contains(q)||x.Excerpt.Contains(q)||x.AuthorName.Contains(q)||x.TagsCsv.Contains(q));
        if(!string.IsNullOrWhiteSpace(category)) query=query.Where(x=>x.Category!.Slug==category||x.Category.Name==category);
        var total=await query.CountAsync();
        var rows=await query.OrderByDescending(x=>x.IsFeatured).ThenByDescending(x=>x.PublishedAtUtc).Skip((page-1)*pageSize).Take(pageSize).ToListAsync();
        return Ok(new { items=rows.Select(Map), page,pageSize,total,totalPages=(int)Math.Ceiling(total/(double)pageSize) });
    }
    [HttpGet("featured")]
    public async Task<ActionResult<IEnumerable<StoryDto>>> Featured()
    {
        var rows=await db.Stories.AsNoTracking().Include(x=>x.Category).Where(x=>x.IsPublished&&x.IsFeatured).OrderByDescending(x=>x.PublishedAtUtc).Take(5).ToListAsync();
        return Ok(rows.Select(Map));
    }
    [HttpGet("{slug}")]
    public async Task<ActionResult<StoryDto>> GetBySlug(string slug)
    {
        var s=await db.Stories.AsNoTracking().Include(x=>x.Category).FirstOrDefaultAsync(x=>x.Slug==slug&&x.IsPublished);
        if (s is null) return NotFound();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var now = DateTime.UtcNow;
        var hasPremium = !string.IsNullOrEmpty(userId) && (await db.Users.AnyAsync(x => x.Id == userId && x.SubscriptionExpiresAtUtc > now) || await db.SubscriptionGroupMembers.AnyAsync(m => m.UserId == userId && m.Group!.IsActive && db.Users.Any(o => o.Id == m.Group.OwnerUserId && o.SubscriptionExpiresAtUtc > now)));
        var locked = s.IsPremiumOnly && !hasPremium;
        return Ok(Map(s, includeContent: !locked, isLocked: locked));
    }
    private StoryDto Map(Story s, bool includeContent = false, bool isLocked = false)=>new(s.Id,s.Slug,s.Title,s.Excerpt,includeContent ? s.Content : "",s.Category?.Name??"",s.AuthorName,s.PublishedAtUtc?.ToString("yyyy-MM-dd")??"",s.ReadTimeMinutes,s.ImageUrl,s.ImageAlt,s.IsFeatured,s.TagsCsv.Split(',',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries),s.MetaTitle,s.MetaDescription,s.CanonicalUrl,s.SocialImageUrl,s.RobotsNoIndex,s.ViewCount,db.StoryContributors.Where(c=>c.StoryId==s.Id).OrderBy(c=>c.SortOrder).Select(c=>c.DisplayName).ToArray(),s.AuthorUserId,s.IsPremiumOnly,isLocked);
}
