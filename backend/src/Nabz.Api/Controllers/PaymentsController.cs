using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Models;
using Nabz.Api.Services;

namespace Nabz.Api.Controllers;

[ApiController, Route("api/payments")]
public sealed class PaymentsController(NabzDbContext db, UserManager<ApplicationUser> users, IPaymentGateway gateway, IConfiguration config, ILogger<PaymentsController> logger, SubscriptionFulfillmentService fulfillment) : ControllerBase
{
    [Authorize, HttpPost("orders/{id:long}/start")]
    public async Task<IActionResult> Start(long id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var order = await db.MemberSubscriptionOrders.SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);
        if (order is null) return NotFound();
        if (order.Status != "PendingPayment") return Conflict(new { message = "این سفارش در وضعیت قابل پرداخت نیست." });
        if (order.Amount <= 0) return BadRequest(new { message = "مبلغ سفارش صفر است و نیازی به پرداخت ندارد." });
        if (!string.IsNullOrEmpty(order.Authority))
        {
            var sandbox = config.GetValue("Payments:Zarinpal:Sandbox", true);
            var host = sandbox ? "https://sandbox.zarinpal.com/pg/StartPay/" : "https://www.zarinpal.com/pg/StartPay/";
            return Ok(new { paymentUrl = host + Uri.EscapeDataString(order.Authority), authority = order.Authority });
        }
        var user = await users.FindByIdAsync(userId!);
        if (user is null) return Unauthorized();
        var result = await gateway.StartAsync(order.Id, order.Amount, user.Email ?? "", ct);
        if (!result.Success) return StatusCode(503, new { message = result.Error ?? "درگاه در دسترس نیست." });
        order.Authority = result.Authority; order.Provider = "Zarinpal";
        await db.SaveChangesAsync(ct);
        return Ok(new { paymentUrl = result.PaymentUrl, authority = result.Authority });
    }

    [AllowAnonymous, HttpGet("zarinpal/callback")]
    public async Task<IActionResult> ZarinpalCallback([FromQuery] long orderId, [FromQuery] string? Authority, [FromQuery] string? Status, CancellationToken ct)
    {
        var frontend = config["Payments:FrontendReturnUrl"] ?? "https://localhost:5173/account";
        string RedirectResult(string result) => $"{frontend.TrimEnd('/')}?payment={Uri.EscapeDataString(result)}&orderId={orderId}";
        var order = await db.MemberSubscriptionOrders.SingleOrDefaultAsync(x => x.Id == orderId, ct);
        if (order is null || string.IsNullOrWhiteSpace(Authority) || !string.Equals(order.Authority, Authority, StringComparison.Ordinal))
            return Redirect(RedirectResult("invalid"));
        if (order.Status == "Paid") return Redirect(RedirectResult("success"));
        if (order.Status != "PendingPayment") return Redirect(RedirectResult("invalid"));
        if (!string.Equals(Status, "OK", StringComparison.OrdinalIgnoreCase))
        { order.Status = "Failed"; await db.SaveChangesAsync(ct); return Redirect(RedirectResult("failed")); }
        var verification = await gateway.VerifyAsync(Authority, order.Amount, ct);
        if (!verification.Success || string.IsNullOrWhiteSpace(verification.ReferenceId))
        {
            logger.LogWarning("Zarinpal verification failed for order {OrderId}; code {Code}", order.Id, verification.Code);
            if (verification.Code == -1) return Redirect(RedirectResult("pending"));
            order.Status = "Failed"; await db.SaveChangesAsync(ct); return Redirect(RedirectResult("failed"));
        }
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        order = await db.MemberSubscriptionOrders.SingleAsync(x => x.Id == orderId, ct);
        if (order.Status != "Paid")
        {
            order.Status = "Paid"; order.ProviderReference = verification.ReferenceId; order.PaidAtUtc = DateTime.UtcNow;
            await fulfillment.FulfillAsync(order, ct);
            await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);
        return Redirect(RedirectResult("success"));
    }


    [Authorize, HttpPost("wallet/topups/{id:long}/start")]
    public async Task<IActionResult> StartWalletTopUp(long id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var topup = await db.WalletTopUpOrders.SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);
        if (topup is null) return NotFound();
        if (topup.Status != "PendingPayment" || topup.Amount < 1000) return Conflict(new { message = "این شارژ کیف پول قابل پرداخت نیست." });
        if (!string.IsNullOrWhiteSpace(topup.Authority))
        {
            var sandbox = config.GetValue("Payments:Zarinpal:Sandbox", true);
            var host = sandbox ? "https://sandbox.zarinpal.com/pg/StartPay/" : "https://www.zarinpal.com/pg/StartPay/";
            return Ok(new { paymentUrl = host + Uri.EscapeDataString(topup.Authority), authority = topup.Authority });
        }
        var user = await users.FindByIdAsync(userId!);
        if (user is null) return Unauthorized();
        var callbackBase = config["Payments:Zarinpal:CallbackUrl"];
        if (!Uri.TryCreate(callbackBase, UriKind.Absolute, out var callback)) return StatusCode(503, new { message = "Callback درگاه تنظیم نشده است." });
        var callbackBuilder = new UriBuilder(callback);
        if (!callbackBuilder.Path.EndsWith("/callback", StringComparison.OrdinalIgnoreCase))
            return StatusCode(503, new { message = "مسیر Callback زرین‌پال باید به /api/payments/zarinpal/callback ختم شود." });
        callbackBuilder.Path = callbackBuilder.Path[..(callbackBuilder.Path.Length - "/callback".Length)] + "/wallet-callback";
        callbackBuilder.Query = $"topupId={topup.Id}";
        var result = await gateway.StartAsync(topup.Id, topup.Amount, user.Email ?? "", ct, callbackBuilder.Uri.ToString());
        if (!result.Success) return StatusCode(503, new { message = result.Error ?? "درگاه در دسترس نیست." });
        topup.Authority = result.Authority;
        await db.SaveChangesAsync(ct);
        return Ok(new { paymentUrl = result.PaymentUrl, authority = result.Authority });
    }

    [AllowAnonymous, HttpGet("zarinpal/wallet-callback")]
    public async Task<IActionResult> WalletTopUpCallback([FromQuery] long topupId, [FromQuery] string? Authority, [FromQuery] string? Status, CancellationToken ct)
    {
        var frontend = config["Payments:FrontendReturnUrl"] ?? "https://localhost:5173/account";
        string RedirectResult(string result) => $"{frontend.TrimEnd('/')}?walletPayment={Uri.EscapeDataString(result)}&topupId={topupId}";
        var topup = await db.WalletTopUpOrders.SingleOrDefaultAsync(x => x.Id == topupId, ct);
        if (topup is null || string.IsNullOrWhiteSpace(Authority) || !string.Equals(topup.Authority, Authority, StringComparison.Ordinal)) return Redirect(RedirectResult("invalid"));
        if (topup.Status == "Paid") return Redirect(RedirectResult("success"));
        if (topup.Status != "PendingPayment") return Redirect(RedirectResult("invalid"));
        if (!string.Equals(Status, "OK", StringComparison.OrdinalIgnoreCase)) { topup.Status = "Failed"; await db.SaveChangesAsync(ct); return Redirect(RedirectResult("failed")); }
        var verification = await gateway.VerifyAsync(Authority, topup.Amount, ct);
        if (!verification.Success || string.IsNullOrWhiteSpace(verification.ReferenceId))
        {
            logger.LogWarning("Wallet top-up verification failed for {TopUpId}; code {Code}", topup.Id, verification.Code);
            if (verification.Code == -1) return Redirect(RedirectResult("pending"));
            topup.Status = "Failed"; await db.SaveChangesAsync(ct); return Redirect(RedirectResult("failed"));
        }
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        topup = await db.WalletTopUpOrders.SingleAsync(x => x.Id == topupId, ct);
        if (topup.Status != "Paid")
        {
            topup.Status = "Paid"; topup.ProviderReference = verification.ReferenceId; topup.PaidAtUtc = DateTime.UtcNow;
            if (!await db.WalletTransactions.AnyAsync(x => x.Reference == $"TOPUP:{topup.Id}", ct))
                db.WalletTransactions.Add(new WalletTransaction { UserId = topup.UserId, Amount = topup.Amount, Kind = "TopUp", Reference = $"TOPUP:{topup.Id}", Description = "شارژ کیف پول از طریق زرین‌پال" });
            db.MemberNotifications.Add(new MemberNotification { UserId = topup.UserId, Title = "شارژ کیف پول موفق", Message = $"مبلغ {topup.Amount:N0} ریال به کیف پول شما اضافه شد.", Link = "/account" });
            await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);
        return Redirect(RedirectResult("success"));
    }
}
