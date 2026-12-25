using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;

namespace Nabz.Api.Controllers;

[ApiController, Authorize(Roles = "Admin"), Route("api/admin/operations")]
public sealed class AdminOperationsController(NabzDbContext db) : ControllerBase
{
    [HttpGet("jobs")]
    public async Task<IActionResult> Jobs([FromQuery] int take = 100, CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 300);
        var jobs = await db.BackgroundJobs.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc).Take(take)
            .Select(x => new { x.Id, x.JobType, x.Status, x.Attempts, x.MaxAttempts, x.AvailableAtUtc, x.LockedAtUtc, x.CompletedAtUtc, x.LastError, x.CreatedAtUtc })
            .ToListAsync(ct);
        return Ok(jobs);
    }

    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken ct) => Ok(new
    {
        queued = await db.BackgroundJobs.CountAsync(x => x.Status == "Queued", ct),
        processing = await db.BackgroundJobs.CountAsync(x => x.Status == "Processing", ct),
        completed = await db.BackgroundJobs.CountAsync(x => x.Status == "Completed", ct),
        failed = await db.BackgroundJobs.CountAsync(x => x.Status == "Failed", ct),
        campaignDeliveriesPending = await db.EmailCampaignDeliveries.CountAsync(x => x.Status == "Pending", ct),
        campaignDeliveriesFailed = await db.EmailCampaignDeliveries.CountAsync(x => x.Status == "Failed", ct)
    });
}
