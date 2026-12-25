using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using Nabz.Api.Models;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
namespace Nabz.Api.Controllers;

[ApiController, Authorize(Roles = "Admin"), Route("api/admin/finance")]
public sealed class AdminFinanceController(NabzDbContext db, UserManager<ApplicationUser> users) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken ct)
    {
        var paid = db.MemberSubscriptionOrders.Where(x => x.Status == "Paid");
        var topups = db.WalletTopUpOrders.Where(x => x.Status == "Paid");
        return Ok(new {
            subscriptionRevenue = await paid.SumAsync(x => (decimal?)x.Amount, ct) ?? 0m,
            subscriptionOrders = await paid.CountAsync(ct),
            walletTopUpRevenue = await topups.SumAsync(x => (decimal?)x.Amount, ct) ?? 0m,
            walletTopUps = await topups.CountAsync(ct),
            walletLiability = await db.WalletTransactions.GroupBy(x => 1).Select(g => g.Sum(x => x.Amount)).FirstOrDefaultAsync(ct),
            pendingOrders = await db.MemberSubscriptionOrders.CountAsync(x => x.Status == "PendingPayment", ct),
            failedOrders = await db.MemberSubscriptionOrders.CountAsync(x => x.Status == "Failed", ct),
            referralRewards = await db.ReferralRedemptions.CountAsync(x => x.IsRewarded, ct),
            campaignCount = await db.EmailCampaigns.CountAsync(ct)
        });
    }

    [HttpPost("wallet-refunds")]
    public async Task<IActionResult> CreditWalletRefund(WalletRefundRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim();
        var user = await users.FindByEmailAsync(email);
        if (user is null) return NotFound(new { message = "کاربر با این ایمیل پیدا نشد." });
        if (request.Amount < 1000 || request.Amount > 100000000 || decimal.Truncate(request.Amount) != request.Amount)
            return BadRequest(new { message = "مبلغ باید بین ۱٬۰۰۰ تا ۱۰۰٬۰۰۰٬۰۰۰ ریال و عدد صحیح باشد." });
        var externalReference = request.ExternalReference.Trim();
        if (externalReference.Length is < 4 or > 60) return BadRequest(new { message = "شناسه بازپرداخت باید بین ۴ تا ۶۰ نویسه باشد." });
        var reference = "REFUND:" + externalReference;
        if (await db.WalletTransactions.AnyAsync(x => x.Reference == reference, ct))
            return Conflict(new { message = "این شناسه بازپرداخت قبلاً ثبت شده است." });
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? "";
        db.WalletTransactions.Add(new WalletTransaction { UserId = user.Id, ActorUserId = actor, Amount = request.Amount, Kind = "Refund", Reference = reference, Description = request.Reason.Trim() });
        db.MemberNotifications.Add(new MemberNotification { UserId = user.Id, Title = "اعتبار بازپرداخت به کیف پول", Message = $"مبلغ {request.Amount:N0} ریال به‌عنوان بازپرداخت به کیف پول شما افزوده شد.", Link = "/account" });
        await db.SaveChangesAsync(ct);
        return Ok(new { message = "اعتبار بازپرداخت در دفترکل کیف پول ثبت شد." });
    }

    [HttpGet("transactions")]
    public async Task<IActionResult> Transactions([FromQuery] int take = 100, CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 500);
        var rows = await db.WalletTransactions.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc).Take(take)
            .Select(x => new { x.Id, x.UserId, x.ActorUserId, x.Amount, x.Kind, x.Reference, x.Description, x.RelatedOrderId, x.CreatedAtUtc }).ToListAsync(ct);
        return Ok(rows);
    }
}

public sealed class WalletRefundRequest
{
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.EmailAddress, System.ComponentModel.DataAnnotations.MaxLength(254)] public string Email { get; set; } = "";
    [System.ComponentModel.DataAnnotations.Range(typeof(decimal), "1000", "100000000")] public decimal Amount { get; set; }
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MinLength(4), System.ComponentModel.DataAnnotations.MaxLength(60)] public string ExternalReference { get; set; } = "";
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(240)] public string Reason { get; set; } = "";
}
