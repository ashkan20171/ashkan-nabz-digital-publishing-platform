using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
namespace Nabz.Api.Controllers;
[ApiController,Authorize(Roles="Admin"),Route("api/admin/comments")]
public sealed class AdminCommentsController(NabzDbContext db):ControllerBase
{
    [HttpGet] public async Task<IActionResult> Get([FromQuery]bool? approved)
    {
        var q=db.Comments.AsNoTracking().Include(x=>x.Story).AsQueryable();
        if(approved.HasValue)q=q.Where(x=>x.IsApproved==approved.Value);
        return Ok(await q.OrderByDescending(x=>x.CreatedAtUtc).Select(x=>new{x.Id,x.Name,x.Email,x.Body,x.IsApproved,x.CreatedAtUtc,StoryTitle=x.Story!.Title}).ToListAsync());
    }
    [HttpPatch("{id:int}/approve")] public async Task<IActionResult> Approve(int id)
    {
        var c=await db.Comments.FindAsync(id);if(c is null)return NotFound();c.IsApproved=true;await db.SaveChangesAsync();return NoContent();
    }
    [HttpDelete("{id:int}")] public async Task<IActionResult> Delete(int id)
    {
        var c=await db.Comments.FindAsync(id);if(c is null)return NotFound();db.Comments.Remove(c);await db.SaveChangesAsync();return NoContent();
    }
}
