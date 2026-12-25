using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Models;
namespace Nabz.Api.Controllers;
public sealed class CategoryRequest
{
    [Required,MaxLength(80)] public string Name {get;set;}="";
    [Required,MaxLength(100)] public string Slug {get;set;}="";
}
[ApiController,Authorize(Roles="Admin"),Route("api/admin/categories")]
public sealed class AdminCategoriesController(NabzDbContext db):ControllerBase
{
    [HttpGet] public async Task<IActionResult> Get()=>Ok(await db.Categories.AsNoTracking()
        .OrderBy(x=>x.Name).Select(x=>new{x.Id,x.Name,x.Slug,StoryCount=x.Stories.Count}).ToListAsync());
    [HttpPost] public async Task<IActionResult> Create(CategoryRequest r)
    {
        if(await db.Categories.AnyAsync(x=>x.Slug==r.Slug||x.Name==r.Name))return Conflict(new{message="نام یا شناسه دسته‌بندی تکراری است."});
        var c=new Category{Name=r.Name.Trim(),Slug=r.Slug.Trim().ToLowerInvariant()};
        db.Categories.Add(c);await db.SaveChangesAsync();return Created("/api/admin/categories",new{id=c.Id,c.Name,c.Slug});
    }
    [HttpPut("{id:int}")] public async Task<IActionResult> Update(int id,CategoryRequest r)
    {
        var c=await db.Categories.FindAsync(id);if(c is null)return NotFound();
        if(await db.Categories.AnyAsync(x=>x.Id!=id&&(x.Slug==r.Slug||x.Name==r.Name)))return Conflict(new{message="نام یا شناسه دسته‌بندی تکراری است."});
        c.Name=r.Name.Trim();c.Slug=r.Slug.Trim().ToLowerInvariant();await db.SaveChangesAsync();return NoContent();
    }
    [HttpDelete("{id:int}")] public async Task<IActionResult> Delete(int id)
    {
        var c=await db.Categories.Include(x=>x.Stories).FirstOrDefaultAsync(x=>x.Id==id);if(c is null)return NotFound();
        if(c.Stories.Count>0)return Conflict(new{message="ابتدا مقالات این دسته‌بندی را به دسته دیگری منتقل کنید."});
        db.Categories.Remove(c);await db.SaveChangesAsync();return NoContent();
    }
}
