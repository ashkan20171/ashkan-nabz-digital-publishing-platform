using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Models;

namespace Nabz.Api.Controllers;
[ApiController, Route("api/stories/{slug}/views")]
public sealed class StoryViewsController(NabzDbContext db, IConfiguration config) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Record(string slug)
    {
        var story=await db.Stories.FirstOrDefaultAsync(x=>x.Slug==slug&&x.IsPublished);if(story is null)return NotFound();
        var ip=HttpContext.Connection.RemoteIpAddress?.ToString()??"unknown";
        var salt=config["Analytics:VisitorSalt"]??"replace-this-salt";
        var key=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{ip}|{Request.Headers["User-Agent"].ToString()}|{salt}|{DateTime.UtcNow:yyyyMMdd}")));
        var start=DateTime.UtcNow.Date;
        if(!await db.StoryViews.AnyAsync(x=>x.StoryId==story.Id&&x.VisitorKey==key&&x.ViewedAtUtc>=start)){
            db.StoryViews.Add(new StoryView{StoryId=story.Id,VisitorKey=key});story.ViewCount++;await db.SaveChangesAsync();
        }
        return Ok(new{views=story.ViewCount});
    }
}
