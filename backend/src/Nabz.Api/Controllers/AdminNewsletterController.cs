using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
namespace Nabz.Api.Controllers;
[ApiController,Authorize(Roles="Admin"),Route("api/admin/newsletter")]
public sealed class AdminNewsletterController(NabzDbContext db):ControllerBase
{
    [HttpGet] public async Task<IActionResult> Get()=>Ok(await db.NewsletterSubscribers.AsNoTracking()
        .OrderByDescending(x=>x.SubscribedAtUtc).Select(x=>new{x.Id,x.Email,x.IsConfirmed,x.SubscribedAtUtc}).ToListAsync());
}
