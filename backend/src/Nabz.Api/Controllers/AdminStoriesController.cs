using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Contracts;
using Nabz.Api.Data;
using Nabz.Api.Models;

namespace Nabz.Api.Controllers;
[ApiController,Authorize(Roles="Admin"),Route("api/admin/stories")]
public sealed class AdminStoriesController(NabzDbContext db, Microsoft.AspNetCore.Identity.UserManager<ApplicationUser> users) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await db.Stories.Include(x=>x.Category).OrderByDescending(x=>x.CreatedAtUtc).Select(x=>new { x.Id, x.Slug, x.Title, x.IsPublished, x.IsFeatured, Category = x.Category!.Name }).ToListAsync());
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var s = await db.Stories.Include(x => x.Category).FirstOrDefaultAsync(x => x.Id == id);
        if (s is null) return NotFound();
        return Ok(new { s.Id, s.Slug, s.Title, s.Excerpt, s.Content, Category = s.Category!.Name,
            Author = s.AuthorName, Image = s.ImageUrl, ImageAlt = s.ImageAlt, ReadTime = s.ReadTimeMinutes,
            Featured = s.IsFeatured, Published = s.IsPublished, ScheduledAtUtc = s.ScheduledAtUtc,
            MetaTitle = s.MetaTitle, MetaDescription = s.MetaDescription, CanonicalUrl = s.CanonicalUrl, SocialImageUrl = s.SocialImageUrl, RobotsNoIndex = s.RobotsNoIndex, PremiumOnly = s.IsPremiumOnly, ViewCount = s.ViewCount,
            Tags = s.TagsCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) });
    }
    [HttpPost]
    public async Task<IActionResult> Create(StoryUpsertRequest r)
    {
        if(await db.Stories.AnyAsync(x=>x.Slug==r.Slug))return Conflict(new{message="این slug قبلاً استفاده شده است."});
        var cat=await FindCategory(r.Category); if(cat is null)return BadRequest(new{message="دسته‌بندی معتبر نیست."});
        var s=Build(r,cat.Id); s.AuthorUserId=(await users.Users.FirstOrDefaultAsync(u=>u.DisplayName==r.Author))?.Id; s.WorkflowStatus=r.Published && r.ScheduledAtUtc is not null && r.ScheduledAtUtc>DateTime.UtcNow?"Scheduled":(s.IsPublished?"Published":"Draft"); s.MetaTitle=r.MetaTitle.Trim(); s.MetaDescription=r.MetaDescription.Trim(); s.CanonicalUrl=r.CanonicalUrl.Trim(); s.SocialImageUrl=r.SocialImageUrl.Trim(); s.RobotsNoIndex=r.RobotsNoIndex;s.IsPremiumOnly=r.IsPremiumOnly; s.ScheduledAtUtc=r.Published?r.ScheduledAtUtc:null; if(r.Published && r.ScheduledAtUtc is not null && r.ScheduledAtUtc > DateTime.UtcNow){s.IsPublished=false;s.PublishedAtUtc=null;} db.Stories.Add(s); await db.SaveChangesAsync(); if (s.IsPublished) await NotifyFollowersAsync(s); return Created($"/api/stories/{s.Slug}",new{ s.Id,s.Slug });
    }
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id,StoryUpsertRequest r)
    {
        var s=await db.Stories.FindAsync(id); if(s is null)return NotFound();
        var wasPublished = s.IsPublished;
        if(await db.Stories.AnyAsync(x=>x.Id!=id&&x.Slug==r.Slug))return Conflict(new{message="این slug قبلاً استفاده شده است."});
        var cat=await FindCategory(r.Category); if(cat is null)return BadRequest(new{message="دسته‌بندی معتبر نیست."});
        db.StoryRevisions.Add(new StoryRevision { StoryId=s.Id, Title=s.Title, Excerpt=s.Excerpt, Content=s.Content, AuthorName=s.AuthorName, ChangedBy=User.Identity?.Name ?? "editor" });
        var updated=Build(r,cat.Id); s.AuthorUserId=(await users.Users.FirstOrDefaultAsync(u=>u.DisplayName==r.Author))?.Id;s.Slug=updated.Slug;s.Title=updated.Title;s.Excerpt=updated.Excerpt;s.Content=updated.Content;s.AuthorName=updated.AuthorName;s.ImageUrl=updated.ImageUrl;s.ImageAlt=updated.ImageAlt;s.TagsCsv=updated.TagsCsv;s.ReadTimeMinutes=updated.ReadTimeMinutes;s.IsFeatured=updated.IsFeatured;s.IsPublished=updated.IsPublished && (r.ScheduledAtUtc is null || r.ScheduledAtUtc <= DateTime.UtcNow);s.WorkflowStatus=s.IsPublished?"Published":(r.Published && r.ScheduledAtUtc is not null && r.ScheduledAtUtc>DateTime.UtcNow?"Scheduled":"Draft");s.CategoryId=updated.CategoryId;s.ScheduledAtUtc=r.Published?r.ScheduledAtUtc:null;s.PublishedAtUtc=s.IsPublished?(s.PublishedAtUtc??DateTime.UtcNow):null;s.MetaTitle=r.MetaTitle.Trim();s.MetaDescription=r.MetaDescription.Trim();s.CanonicalUrl=r.CanonicalUrl.Trim();s.SocialImageUrl=r.SocialImageUrl.Trim();s.RobotsNoIndex=r.RobotsNoIndex;s.IsPremiumOnly=updated.IsPremiumOnly;s.UpdatedAtUtc=DateTime.UtcNow;
        await db.SaveChangesAsync();if (!wasPublished && s.IsPublished) await NotifyFollowersAsync(s);return NoContent();
    }
    [HttpGet("{id:int}/revisions")]
    public async Task<IActionResult> Revisions(int id) => !await db.Stories.AnyAsync(x=>x.Id==id) ? NotFound() : Ok(await db.StoryRevisions.Where(x=>x.StoryId==id).OrderByDescending(x=>x.CreatedAtUtc).Select(x=>new{x.Id,x.Title,x.Excerpt,x.AuthorName,x.ChangedBy,x.CreatedAtUtc}).ToListAsync());
    [HttpPost("{id:int}/revisions/{revisionId:long}/restore")]
    public async Task<IActionResult> Restore(int id,long revisionId){var story=await db.Stories.FindAsync(id);var revision=await db.StoryRevisions.FirstOrDefaultAsync(x=>x.Id==revisionId&&x.StoryId==id);if(story is null||revision is null)return NotFound();db.StoryRevisions.Add(new StoryRevision{StoryId=id,Title=story.Title,Excerpt=story.Excerpt,Content=story.Content,AuthorName=story.AuthorName,ChangedBy=User.Identity?.Name??"editor"});story.Title=revision.Title;story.Excerpt=revision.Excerpt;story.Content=revision.Content;story.AuthorName=revision.AuthorName;story.UpdatedAtUtc=DateTime.UtcNow;await db.SaveChangesAsync();return NoContent();}
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id){var s=await db.Stories.FindAsync(id);if(s is null)return NotFound();db.Stories.Remove(s);await db.SaveChangesAsync();return NoContent();}
    private Task<Category?> FindCategory(string name)=>db.Categories.FirstOrDefaultAsync(x=>x.Name==name||x.Slug==name);
    private async Task NotifyFollowersAsync(Story story)
    {
        var recipientIds = await db.MemberCategoryFollows.Where(x => x.CategoryId == story.CategoryId).Select(x => x.UserId)
            .Union(db.MemberAuthorFollows.Where(x => story.AuthorUserId != null && x.AuthorUserId == story.AuthorUserId).Select(x => x.UserId))
            .Distinct().ToListAsync();
        if (recipientIds.Count == 0) return;
        db.MemberNotifications.AddRange(recipientIds.Select(userId => new MemberNotification
        {
            UserId = userId, Title = "روایت تازه در نبض", Message = $"مقاله «{story.Title}» در یکی از علایق دنبال‌شده‌ی شما منتشر شد.",
            Link = $"/article/{story.Slug}", CreatedAtUtc = DateTime.UtcNow
        }));
        await db.SaveChangesAsync();
    }

    private static Story Build(StoryUpsertRequest r,int categoryId)=>new(){Slug=r.Slug.Trim(),Title=r.Title.Trim(),Excerpt=r.Excerpt.Trim(),Content=r.Content,AuthorName=r.Author.Trim(),ImageUrl=r.Image,ImageAlt=r.ImageAlt,TagsCsv=string.Join(',',r.Tags),ReadTimeMinutes=r.ReadTime,IsFeatured=r.Featured,IsPublished=r.Published && (r.ScheduledAtUtc is null || r.ScheduledAtUtc <= DateTime.UtcNow),PublishedAtUtc=r.Published && (r.ScheduledAtUtc is null || r.ScheduledAtUtc <= DateTime.UtcNow)?DateTime.UtcNow:null,ScheduledAtUtc=r.Published?r.ScheduledAtUtc:null,CategoryId=categoryId,IsPremiumOnly=r.IsPremiumOnly};
}
