using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Models;
using Nabz.Api.Services;

namespace Nabz.Api.Controllers;

[ApiController, Authorize(Roles = "Admin"), Route("api/admin/campaigns")]
public sealed class AdminCampaignsController(NabzDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) => Ok(await db.EmailCampaigns.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc)
        .Select(x => new { x.Id, x.Name, x.Subject, x.Status, x.RecipientCount, x.SentCount, x.LastError, x.CreatedAtUtc, x.SentAtUtc }).ToListAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create(CampaignRequest request, CancellationToken ct)
    {
        var item = new EmailCampaign { Name = request.Name.Trim(), Subject = request.Subject.Trim(), BodyText = request.BodyText.Trim() };
        db.EmailCampaigns.Add(item); await db.SaveChangesAsync(ct);
        return Created($"/api/admin/campaigns/{item.Id}", new { item.Id, item.Name, item.Subject, item.Status });
    }

    [HttpPost("{id:long}/send")]
    public async Task<IActionResult> Send(long id, CancellationToken ct)
    {
        var campaign = await db.EmailCampaigns.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (campaign is null) return NotFound();
        if (campaign.Status != "Draft") return Conflict(new { message = "این کمپین قبلاً وارد فرایند ارسال شده است." });
        var host = HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        if (string.IsNullOrWhiteSpace(host["Email:Smtp:Host"]) || string.IsNullOrWhiteSpace(host["Email:Smtp:From"]))
            return Conflict(new { message = "تنظیمات SMTP کامل نیست؛ کمپین ذخیره شده اما در صف قرار نگرفت." });
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var transitioned = await db.EmailCampaigns.Where(x => x.Id == id && x.Status == "Draft")
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Status, "Queued"), ct);
        if (transitioned == 0) return Conflict(new { message = "این کمپین قبلاً وارد فرایند ارسال شده است." });
        db.BackgroundJobs.Add(new BackgroundJob { JobType = "SendEmailCampaign", PayloadJson = JsonSerializer.Serialize(new CampaignJobPayload(id)), MaxAttempts = 3 });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Accepted(new { campaign.Id, status = "Queued", message = "کمپین در صف ارسال قرار گرفت؛ وضعیت را از پنل پیگیری کنید." });
    }
}

public sealed class CampaignRequest
{
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(160)] public string Name { get; set; } = "";
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(180)] public string Subject { get; set; } = "";
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(12000)] public string BodyText { get; set; } = "";
}
