using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Models;

namespace Nabz.Api.Controllers;

[ApiController, Authorize(Roles = "Admin,Editor,Author,Reporter"), Route("api/editorial")]
public sealed class EditorialController(NabzDbContext db, UserManager<ApplicationUser> users) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? "";
    private string UserName => User.Identity?.Name ?? "عضو تحریریه";
    private bool IsEditor => User.IsInRole("Admin") || User.IsInRole("Editor");

    [HttpGet("mine")]
    public async Task<IActionResult> Mine()
    {
        var query = db.Stories.AsNoTracking().Include(x => x.Category).AsQueryable();
        if (!IsEditor) query = query.Where(x => x.AuthorUserId == UserId);
        return Ok(await query.OrderByDescending(x => x.UpdatedAtUtc).Select(x => new {
            x.Id, x.Title, x.Slug, x.WorkflowStatus, x.ReviewNote, x.SubmittedAtUtc, x.ReviewedAtUtc,
            x.UpdatedAtUtc, x.IsPublished, Category = x.Category!.Name
        }).ToListAsync());
    }

    [HttpGet("queue"), Authorize(Roles = "Admin,Editor")]
    public async Task<IActionResult> Queue() => Ok(await db.Stories.AsNoTracking().Include(x => x.Category)
        .Where(x => x.WorkflowStatus == "PendingReview").OrderBy(x => x.SubmittedAtUtc)
        .Select(x => new { x.Id, x.Title, x.Slug, x.Excerpt, x.Content, x.AuthorName, x.AuthorUserId, x.SubmittedAtUtc, Category = x.Category!.Name })
        .ToListAsync());

    [HttpPost("stories"), Authorize(Roles = "Admin,Author,Reporter")]
    public async Task<IActionResult> Create(EditorialStoryRequest request)
    {
        var category = await db.Categories.FindAsync(request.CategoryId);
        if (category is null) return BadRequest(new { message = "دسته‌بندی معتبر نیست." });
        if (await db.Stories.AnyAsync(x => x.Slug == request.Slug)) return Conflict(new { message = "این نشانی قبلاً استفاده شده است." });
        var story = new Story {
            Slug = request.Slug.Trim(), Title = request.Title.Trim(), Excerpt = request.Excerpt.Trim(), Content = request.Content,
            AuthorName = UserName, AuthorUserId = UserId, CategoryId = category.Id,
            WorkflowStatus = "Draft", IsPublished = false, CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow
        };
        db.Stories.Add(story);
        await db.SaveChangesAsync();
        await Audit(story.Id, "Created", "پیش‌نویس توسط نویسنده ایجاد شد.");
        return Created($"/api/editorial/mine", new { story.Id, story.WorkflowStatus });
    }

    [HttpPut("stories/{id:int}"), Authorize(Roles = "Admin,Author,Reporter")]
    public async Task<IActionResult> UpdateMine(int id, EditorialStoryRequest request)
    {
        var story = await db.Stories.FindAsync(id);
        if (story is null) return NotFound();
        if (!IsEditor && story.AuthorUserId != UserId) return Forbid();
        if (story.WorkflowStatus is not ("Draft" or "ChangesRequested")) return Conflict(new { message = "فقط پیش‌نویس یا مقاله نیازمند اصلاح قابل ویرایش است." });
        var category = await db.Categories.FindAsync(request.CategoryId);
        if (category is null) return BadRequest(new { message = "دسته‌بندی معتبر نیست." });
        if (await db.Stories.AnyAsync(x => x.Id != id && x.Slug == request.Slug)) return Conflict(new { message = "این نشانی قبلاً استفاده شده است." });
        story.Slug = request.Slug.Trim(); story.Title = request.Title.Trim(); story.Excerpt = request.Excerpt.Trim();
        story.Content = request.Content; story.CategoryId = category.Id; story.UpdatedAtUtc = DateTime.UtcNow;
        story.WorkflowStatus = "Draft"; story.ReviewNote = "";
        await db.SaveChangesAsync();
        await Audit(story.Id, "Updated", "پیش‌نویس ویرایش شد.");
        return NoContent();
    }

    [HttpPost("stories/{id:int}/submit"), Authorize(Roles = "Admin,Author,Reporter")]
    public async Task<IActionResult> Submit(int id)
    {
        var story = await db.Stories.FindAsync(id);
        if (story is null) return NotFound();
        if (!IsEditor && story.AuthorUserId != UserId) return Forbid();
        if (story.WorkflowStatus is not ("Draft" or "ChangesRequested")) return Conflict(new { message = "این مقاله در وضعیت قابل ارسال نیست." });
        story.WorkflowStatus = "PendingReview"; story.SubmittedAtUtc = DateTime.UtcNow; story.ReviewNote = ""; story.UpdatedAtUtc = DateTime.UtcNow;
        var editors = await users.GetUsersInRoleAsync("Editor");
        var admins = await users.GetUsersInRoleAsync("Admin");
        foreach (var editor in editors.Concat(admins).DistinctBy(x => x.Id))
            db.EditorialNotifications.Add(new EditorialNotification { UserId = editor.Id, Title = "مقاله جدید برای بررسی", Message = $"مقاله «{story.Title}» برای بررسی ارسال شد.", Link = "/admin/editorial" });
        await db.SaveChangesAsync();
        await Audit(story.Id, "Submitted", "مقاله برای بررسی سردبیر ارسال شد.");
        return NoContent();
    }

    [HttpPost("stories/{id:int}/review"), Authorize(Roles = "Admin,Editor")]
    public async Task<IActionResult> Review(int id, EditorialReviewRequest request)
    {
        var story = await db.Stories.FindAsync(id);
        if (story is null) return NotFound();
        if (story.WorkflowStatus != "PendingReview") return Conflict(new { message = "این مقاله در صف بررسی نیست." });
        var action = request.Action.Trim().ToLowerInvariant();
        if (action is not ("approve" or "changes" or "reject")) return BadRequest(new { message = "اقدام بررسی معتبر نیست." });
        if (action != "approve" && string.IsNullOrWhiteSpace(request.Note)) return BadRequest(new { message = "برای درخواست اصلاح یا رد مقاله، توضیح الزامی است." });
        story.ReviewedByUserId = UserId; story.ReviewedAtUtc = DateTime.UtcNow; story.ReviewNote = request.Note?.Trim() ?? ""; story.UpdatedAtUtc = DateTime.UtcNow;
        if (action == "approve") {
            if (story.ScheduledAtUtc is not null && story.ScheduledAtUtc > DateTime.UtcNow) { story.WorkflowStatus = "Scheduled"; story.IsPublished = false; }
            else { story.WorkflowStatus = "Published"; story.IsPublished = true; story.PublishedAtUtc = DateTime.UtcNow; }
        } else if (action == "changes") { story.WorkflowStatus = "ChangesRequested"; story.IsPublished = false; }
        else { story.WorkflowStatus = "Rejected"; story.IsPublished = false; }
        if (!string.IsNullOrWhiteSpace(story.AuthorUserId)) db.EditorialNotifications.Add(new EditorialNotification {
            UserId = story.AuthorUserId, Title = action == "approve" ? "مقاله تأیید شد" : action == "changes" ? "مقاله نیازمند اصلاح است" : "مقاله رد شد",
            Message = $"وضعیت مقاله «{story.Title}» تغییر کرد. {story.ReviewNote}", Link = "/admin/editorial"
        });
        await db.SaveChangesAsync();
        await Audit(story.Id, action == "approve" ? "Approved" : action == "changes" ? "ChangesRequested" : "Rejected", story.ReviewNote);
        return NoContent();
    }

    [HttpGet("notifications")]
    public async Task<IActionResult> Notifications() => Ok(await db.EditorialNotifications.AsNoTracking().Where(x => x.UserId == UserId)
        .OrderByDescending(x => x.CreatedAtUtc).Take(50).Select(x => new { x.Id, x.Title, x.Message, x.Link, x.IsRead, x.CreatedAtUtc }).ToListAsync());

    [HttpPatch("notifications/{id:long}/read")]
    public async Task<IActionResult> MarkRead(long id)
    {
        var item = await db.EditorialNotifications.FirstOrDefaultAsync(x => x.Id == id && x.UserId == UserId);
        if (item is null) return NotFound();
        item.IsRead = true; await db.SaveChangesAsync(); return NoContent();
    }

    [HttpGet("reports"), Authorize(Roles = "Admin,Editor")]
    public async Task<IActionResult> Reports()
    {
        var rows = await db.Stories.AsNoTracking().GroupBy(x => new { x.AuthorUserId, x.AuthorName })
            .Select(g => new { author = g.Key.AuthorName, total = g.Count(), published = g.Count(x => x.WorkflowStatus == "Published"), pending = g.Count(x => x.WorkflowStatus == "PendingReview"), changes = g.Count(x => x.WorkflowStatus == "ChangesRequested"), rejected = g.Count(x => x.WorkflowStatus == "Rejected") })
            .OrderByDescending(x => x.total).ToListAsync();
        return Ok(new { authors = rows, total = rows.Sum(x => x.total), pending = rows.Sum(x => x.pending), published = rows.Sum(x => x.published) });
    }

    [HttpGet("stories/{id:int}/history"), Authorize(Roles = "Admin,Editor")]
    public async Task<IActionResult> History(int id) => !await db.Stories.AnyAsync(x => x.Id == id) ? NotFound() : Ok(await db.EditorialAuditLogs.AsNoTracking().Where(x => x.StoryId == id).OrderByDescending(x => x.CreatedAtUtc).Select(x => new { x.ActorName, x.Action, x.Details, x.CreatedAtUtc }).ToListAsync());

    private async Task Audit(int storyId, string action, string details)
    {
        db.EditorialAuditLogs.Add(new EditorialAuditLog { StoryId = storyId, ActorUserId = UserId, ActorName = UserName, Action = action, Details = details });
        await db.SaveChangesAsync();
    }
}

public sealed class EditorialStoryRequest
{
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(180)] public string Slug { get; set; } = "";
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(240)] public string Title { get; set; } = "";
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(500)] public string Excerpt { get; set; } = "";
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MinLength(20)] public string Content { get; set; } = "";
    [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue)] public int CategoryId { get; set; }
}
public sealed class EditorialReviewRequest
{
    [System.ComponentModel.DataAnnotations.Required] public string Action { get; set; } = "";
    [System.ComponentModel.DataAnnotations.MaxLength(2000)] public string? Note { get; set; }
}
