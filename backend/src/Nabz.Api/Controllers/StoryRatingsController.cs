using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Models;

namespace Nabz.Api.Controllers;
[ApiController, Route("api/stories/{storyId:int}/rating")]
public sealed class StoryRatingsController(NabzDbContext db, IConfiguration config) : ControllerBase
{
    private string VisitorHash()
    {
        var raw = Request.Headers["X-Nabz-Visitor"].FirstOrDefault(); if (string.IsNullOrWhiteSpace(raw) || raw.Length > 80) raw = "anonymous";
        var salt = config["Analytics:VisitorSalt"] ?? "CHANGE-ME-BEFORE-PRODUCTION";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(salt + ":" + raw)));
    }
    [HttpGet]
    public async Task<IActionResult> Get(int storyId)
    {
        if (!await db.Stories.AnyAsync(s => s.Id == storyId && s.IsPublished)) return NotFound();
        var rows = db.StoryRatings.Where(x => x.StoryId == storyId);
        return Ok(new { average = await rows.Select(x => (double)x.Score).DefaultIfEmpty().AverageAsync(), count = await rows.CountAsync(), myScore = await rows.Where(x => x.VisitorKeyHash == VisitorHash()).Select(x => (int?)x.Score).FirstOrDefaultAsync() });
    }
    [HttpPut]
    public async Task<IActionResult> Set(int storyId, [FromBody] RatingRequest request)
    {
        if (request.Score is < 1 or > 5) return BadRequest(new { message = "امتیاز باید بین ۱ تا ۵ باشد." });
        if (!await db.Stories.AnyAsync(s => s.Id == storyId && s.IsPublished)) return NotFound();
        var key = VisitorHash(); var row = await db.StoryRatings.FirstOrDefaultAsync(x => x.StoryId == storyId && x.VisitorKeyHash == key);
        if (row is null) db.StoryRatings.Add(new StoryRating { StoryId = storyId, VisitorKeyHash = key, Score = (byte)request.Score });
        else { row.Score = (byte)request.Score; row.UpdatedAtUtc = DateTime.UtcNow; }
        await db.SaveChangesAsync();
        var rows = db.StoryRatings.Where(x => x.StoryId == storyId);
        return Ok(new { average = await rows.Select(x => (double)x.Score).AverageAsync(), count = await rows.CountAsync(), myScore = request.Score });
    }
}
public sealed class RatingRequest { public int Score { get; set; } }
