using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
namespace Nabz.Api.Controllers;
[ApiController,Route("api/[controller]")]
public sealed class CategoriesController(NabzDbContext db):ControllerBase
{
    [HttpGet] public async Task<IActionResult> Get()=>Ok(await db.Categories.AsNoTracking().OrderBy(x=>x.Name).Select(x=>new{x.Id,x.Name,x.Slug,StoryCount=x.Stories.Count(s=>s.IsPublished)}).ToListAsync());
}
