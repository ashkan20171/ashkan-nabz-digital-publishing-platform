using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Models;

namespace Nabz.Api.Controllers;
[ApiController, Route("api/authors")]
public sealed class AuthorsController(UserManager<ApplicationUser> users, NabzDbContext db) : ControllerBase
{
    private static readonly string[] PublicRoles = ["Author", "Reporter", "Editor"];
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var all = await users.Users.AsNoTracking().OrderBy(x => x.DisplayName).ToListAsync();
        var authors = new List<object>();
        foreach (var user in all)
        {
            var roles = await users.GetRolesAsync(user);
            if (!roles.Any(r => PublicRoles.Contains(r))) continue;
            var count = await db.Stories.CountAsync(s => s.IsPublished && s.AuthorUserId == user.Id);
            authors.Add(new { user.Id, user.DisplayName, user.Bio, user.AvatarUrl, user.WebsiteUrl, StoryCount = count });
        }
        return Ok(authors);
    }
    [HttpGet("{id}")]
    public async Task<IActionResult> Get(string id)
    {
        var user = await users.FindByIdAsync(id); if (user is null) return NotFound();
        var roles = await users.GetRolesAsync(user); if (!roles.Any(r => PublicRoles.Contains(r))) return NotFound();
        var stories = await db.Stories.AsNoTracking().Where(s => s.IsPublished && s.AuthorUserId == id)
            .OrderByDescending(s => s.PublishedAtUtc).Select(s => new { s.Id, s.Slug, s.Title, s.Excerpt, s.ImageUrl, s.ImageAlt, s.PublishedAtUtc, s.ViewCount }).ToListAsync();
        return Ok(new { user.Id, user.DisplayName, user.Bio, user.AvatarUrl, user.WebsiteUrl, Roles = roles.Where(r => PublicRoles.Contains(r)), Stories = stories });
    }
    [HttpGet("me"), Authorize(Roles = "Admin,Editor,Author,Reporter")]
    public async Task<IActionResult> GetMine()
    {
        var user = await users.GetUserAsync(User); return user is null ? Unauthorized() : Ok(new { user.DisplayName, user.Bio, user.AvatarUrl, user.WebsiteUrl });
    }
    [HttpPut("me"), Authorize(Roles = "Admin,Editor,Author,Reporter")]
    public async Task<IActionResult> UpdateMine([FromBody] AuthorProfileRequest request)
    {
        var user = await users.GetUserAsync(User); if (user is null) return Unauthorized();
        if (!string.IsNullOrWhiteSpace(request.WebsiteUrl) && (!Uri.TryCreate(request.WebsiteUrl, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))) return BadRequest(new { message = "نشانی وب‌سایت باید HTTP یا HTTPS باشد." });
        if (!string.IsNullOrWhiteSpace(request.AvatarUrl) && !request.AvatarUrl.StartsWith("/uploads/", StringComparison.Ordinal)) return BadRequest(new { message = "تصویر پروفایل باید از کتابخانه رسانه انتخاب شود." });
        user.Bio = (request.Bio ?? "").Trim(); user.AvatarUrl = (request.AvatarUrl ?? "").Trim(); user.WebsiteUrl = (request.WebsiteUrl ?? "").Trim();
        var result = await users.UpdateAsync(user); return result.Succeeded ? NoContent() : BadRequest(new { errors = result.Errors.Select(x => x.Description) });
    }
}
public sealed class AuthorProfileRequest { public string? Bio { get; set; } public string? AvatarUrl { get; set; } public string? WebsiteUrl { get; set; } }
