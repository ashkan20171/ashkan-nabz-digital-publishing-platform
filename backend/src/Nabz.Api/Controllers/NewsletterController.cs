using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Contracts;
using Nabz.Api.Data;
using Nabz.Api.Models;

namespace Nabz.Api.Controllers;
[ApiController,Route("api/[controller]")]
public sealed class NewsletterController(NabzDbContext db) : ControllerBase
{
    [HttpPost("subscribe")]
    public async Task<IActionResult> Subscribe(NewsletterRequest request)
    {
        var email=request.Email.Trim().ToLowerInvariant();
        var existing = await db.NewsletterSubscribers.SingleOrDefaultAsync(x => x.Email == email);
        if (existing is not null)
        {
            if (existing.IsConfirmed) return Ok(new { message = "این ایمیل قبلاً در خبرنامه ثبت شده است." });
            existing.IsConfirmed = true; existing.UnsubscribedAtUtc = null;
            existing.UnsubscribeToken = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        }
        else db.NewsletterSubscribers.Add(new NewsletterSubscriber { Email = email, IsConfirmed = true, UnsubscribeToken = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)) });
        await db.SaveChangesAsync();
        return Ok(new { message = "ثبت‌نام شما با موفقیت انجام شد." });
    }

    [HttpGet("unsubscribe")]
    public async Task<IActionResult> Unsubscribe([FromQuery] string token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length != 64) return BadRequest(new { message = "پیوند لغو عضویت معتبر نیست." });
        var subscriber = await db.NewsletterSubscribers.SingleOrDefaultAsync(x => x.UnsubscribeToken == token, ct);
        if (subscriber is null) return NotFound(new { message = "عضویت پیدا نشد یا قبلاً حذف شده است." });
        subscriber.IsConfirmed = false; subscriber.UnsubscribedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { message = "عضویت خبرنامه Ashkan Nabz لغو شد." });
    }
}
