using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Models;

namespace Nabz.Api.Controllers;
[ApiController, Route("api/stories/{storyId:int}/reactions")]
public sealed class StoryReactionsController(NabzDbContext db, IConfiguration config) : ControllerBase
{
    private string VisitorHash()
    {
        var raw = Request.Headers["X-Nabz-Visitor"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(raw) || raw.Length > 80) raw = "anonymous";
        var salt = config["Analytics:VisitorSalt"] ?? "CHANGE-ME-BEFORE-PRODUCTION";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(salt + ":" + raw)));
    }
    [HttpGet]
    public async Task<IActionResult> Get(int storyId)
    {
        if (!await db.Stories.AnyAsync(s => s.Id == storyId && s.IsPublished)) return NotFound();
        var key = VisitorHash(); var count = await db.StoryReactions.CountAsync(x => x.StoryId == storyId);
        var liked = await db.StoryReactions.AnyAsync(x => x.StoryId == storyId && x.VisitorKeyHash == key);
        return Ok(new { count, liked });
    }
    [HttpPost]
    public async Task<IActionResult> Toggle(int storyId)
    {
        if (!await db.Stories.AnyAsync(s => s.Id == storyId && s.IsPublished)) return NotFound();
        var key = VisitorHash(); var existing = await db.StoryReactions.FirstOrDefaultAsync(x => x.StoryId == storyId && x.VisitorKeyHash == key);
        if (existing is null) db.StoryReactions.Add(new StoryReaction { StoryId = storyId, VisitorKeyHash = key }); else db.StoryReactions.Remove(existing);
        await db.SaveChangesAsync();
        return Ok(new { count = await db.StoryReactions.CountAsync(x => x.StoryId == storyId), liked = existing is null });
    }
}
