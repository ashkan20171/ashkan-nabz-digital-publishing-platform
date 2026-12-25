using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Contracts;
using Nabz.Api.Data;
using Nabz.Api.Models;

namespace Nabz.Api.Controllers;
[ApiController,Route("api/stories/{storyId:int}/[controller]")]
public sealed class CommentsController(NabzDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(int storyId)
    {
        var exists=await db.Stories.AnyAsync(x=>x.Id==storyId&&x.IsPublished);
        if(!exists)return NotFound();
        return Ok(await db.Comments.AsNoTracking().Where(x=>x.StoryId==storyId&&x.IsApproved)
            .OrderByDescending(x=>x.CreatedAtUtc).Select(x=>new{ x.Id,x.Name,x.Body,x.CreatedAtUtc }).ToListAsync());
    }
    [HttpPost]
    public async Task<IActionResult> Create(int storyId,CommentRequest request)
    {
        var exists=await db.Stories.AnyAsync(x=>x.Id==storyId&&x.IsPublished);
        if(!exists)return NotFound();
        db.Comments.Add(new Comment{StoryId=storyId,Name=request.Name.Trim(),Email=request.Email.Trim(),Body=request.Body.Trim(),IsApproved=false});
        await db.SaveChangesAsync();
        return StatusCode(201,new{message="دیدگاه شما پس از بررسی منتشر خواهد شد."});
    }
}
