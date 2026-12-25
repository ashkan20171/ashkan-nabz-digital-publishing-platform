using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
namespace Nabz.Api.Controllers;
[ApiController,Route("api/[controller]")]
public sealed class HealthController(NabzDbContext db):ControllerBase
{
    [HttpGet("ready")]
    public async Task<IActionResult> Ready()
    {
        var database = await db.Database.CanConnectAsync();
        return database ? Ok(new { status = "ready", database = "connected", service = "Ashkan Nabz API", utc = DateTime.UtcNow })
            : StatusCode(503, new { status = "not-ready", database = "unavailable" });
    }

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var database=await db.Database.CanConnectAsync();
        return database?Ok(new{status="healthy",database="connected",utc=DateTime.UtcNow}):StatusCode(503,new{status="unhealthy",database="unavailable"});
    }
}
