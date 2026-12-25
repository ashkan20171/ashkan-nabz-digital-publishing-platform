using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
namespace Nabz.Api.Controllers;
[ApiController, Route("api/site")]
public sealed class SiteContentController(NabzDbContext db) : ControllerBase
{
 [HttpGet("pages/{slug}")] public async Task<IActionResult> Page(string slug) { var p=await db.SitePages.AsNoTracking().FirstOrDefaultAsync(x=>x.Slug==slug&&x.IsPublished); return p is null?NotFound():Ok(new{p.Slug,p.Title,p.Content,p.MetaDescription,p.UpdatedAtUtc}); }
 [HttpGet("navigation/{location}")] public async Task<IActionResult> Navigation(string location) => Ok(await db.NavigationItems.AsNoTracking().Where(x=>x.IsVisible&&x.Location==location).OrderBy(x=>x.SortOrder).Select(x=>new{x.Id,x.Label,x.Url}).ToListAsync());
 [HttpGet("ads/{placement}")] public async Task<IActionResult> Ads(string placement) { var now=DateTime.UtcNow; return Ok(await db.Advertisements.AsNoTracking().Where(x=>x.IsActive&&x.Placement==placement&&(x.StartsAtUtc==null||x.StartsAtUtc<=now)&&(x.EndsAtUtc==null||x.EndsAtUtc>=now)).Select(x=>new{x.Id,x.Name,x.ImageUrl,x.TargetUrl,x.AltText}).ToListAsync()); }
 [HttpPost("ads/{id:int}/click")] public async Task<IActionResult> Click(int id) { var ad=await db.Advertisements.FirstOrDefaultAsync(x=>x.Id==id&&x.IsActive); if(ad is null)return NotFound(); ad.ClickCount++; await db.SaveChangesAsync(); return NoContent(); }
}
