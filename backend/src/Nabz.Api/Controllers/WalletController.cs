using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Models;
using Nabz.Api.Services;

namespace Nabz.Api.Controllers;

[ApiController, Authorize, Route("api/member/wallet")]
public sealed class WalletController(NabzDbContext db, SubscriptionFulfillmentService fulfillment) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? "";

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var balance = await db.WalletTransactions.Where(x => x.UserId == UserId).SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var transactions = await db.WalletTransactions.AsNoTracking().Where(x => x.UserId == UserId).OrderByDescending(x => x.CreatedAtUtc).Take(50)
            .Select(x => new { x.Id, x.Amount, x.Kind, x.Description, x.Reference, x.CreatedAtUtc }).ToListAsync(ct);
        var pending = await db.WalletTopUpOrders.AsNoTracking().Where(x => x.UserId == UserId && x.Status == "PendingPayment").OrderByDescending(x => x.CreatedAtUtc).Select(x => new { x.Id, x.Amount, x.Status }).FirstOrDefaultAsync(ct);
        return Ok(new { balance, currency = "IRR", transactions, pendingTopUp = pending });
    }

    [HttpPost("topups")]
    public async Task<IActionResult> CreateTopUp(TopUpRequest request, CancellationToken ct)
    {
        if (request.Amount < 10000 || request.Amount > 100000000 || decimal.Truncate(request.Amount) != request.Amount)
            return BadRequest(new { message = "مبلغ شارژ باید بین ۱۰٬۰۰۰ تا ۱۰۰٬۰۰۰٬۰۰۰ ریال و عدد صحیح باشد." });
        if (await db.WalletTopUpOrders.AnyAsync(x => x.UserId == UserId && x.Status == "PendingPayment", ct))
            return Conflict(new { message = "یک درخواست شارژ در انتظار پرداخت دارید." });
        var order = new WalletTopUpOrder { UserId = UserId, Amount = request.Amount };
        db.WalletTopUpOrders.Add(order); await db.SaveChangesAsync(ct);
        return Created($"/api/member/wallet/topups/{order.Id}", new { order.Id, order.Amount, order.Status });
    }

    [HttpPost("pay-order/{orderId:long}")]
    public async Task<IActionResult> PaySubscriptionOrder(long orderId, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var order = await db.MemberSubscriptionOrders.SingleOrDefaultAsync(x => x.Id == orderId && x.UserId == UserId, ct);
        if (order is null) return NotFound();
        if (order.Status != "PendingPayment" || order.Amount <= 0 || !string.IsNullOrWhiteSpace(order.Authority)) return Conflict(new { message = "این سفارش در وضعیت قابل پرداخت با کیف پول نیست. اگر پرداخت درگاهی برای آن آغاز شده، ابتدا وضعیت درگاه را پیگیری کنید." });
        if (await db.WalletTransactions.AnyAsync(x => x.Reference == $"ORDER:{order.Id}", ct)) return Conflict(new { message = "این سفارش قبلاً از کیف پول پرداخت شده است." });
        var balance = await db.WalletTransactions.Where(x => x.UserId == UserId).SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        if (balance < order.Amount) return BadRequest(new { message = "موجودی کیف پول کافی نیست." });
        order.Status = "Paid"; order.Provider = "Wallet"; order.ProviderReference = $"WALLET-{Guid.NewGuid():N}"; order.PaidAtUtc = DateTime.UtcNow;
        db.WalletTransactions.Add(new WalletTransaction { UserId = UserId, Amount = -order.Amount, Kind = "Subscription", Reference = $"ORDER:{order.Id}", RelatedOrderId = order.Id, Description = $"پرداخت سفارش {order.PlanTitle} از کیف پول" });
        await fulfillment.FulfillAsync(order, ct);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return Ok(new { message = "اشتراک با موفقیت از کیف پول پرداخت و فعال شد.", orderId = order.Id });
    }
}

public sealed class TopUpRequest { [System.ComponentModel.DataAnnotations.Range(typeof(decimal), "10000", "100000000")] public decimal Amount { get; set; } }

[ApiController, Authorize, Route("api/member/referrals")]
public sealed class ReferralsController(NabzDbContext db, UserManager<ApplicationUser> users) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? "";

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var user = await users.FindByIdAsync(UserId); if (user is null) return Unauthorized();
        if (string.IsNullOrWhiteSpace(user.ReferralCode))
        {
            user.ReferralCode = "ASH" + Guid.NewGuid().ToString("N")[..9].ToUpperInvariant();
            await users.UpdateAsync(user);
        }
        var referrals = await db.ReferralRedemptions.AsNoTracking().Where(x => x.ReferrerUserId == UserId)
            .OrderByDescending(x => x.CreatedAtUtc).Select(x => new { x.Id, x.Code, x.IsRewarded, x.CreatedAtUtc, x.RewardedAtUtc }).ToListAsync(ct);
        return Ok(new { code = user.ReferralCode, rewardPoints = 100, referrals, rewardedCount = referrals.Count(x => x.IsRewarded) });
    }

    [HttpPost("apply")]
    public async Task<IActionResult> Apply(ApplyReferralRequest request, CancellationToken ct)
    {
        var code = (request.Code ?? "").Trim().ToUpperInvariant();
        if (code.Length is < 6 or > 24) return BadRequest(new { message = "کد دعوت معتبر نیست." });
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        if (await db.ReferralRedemptions.AnyAsync(x => x.ReferredUserId == UserId, ct)) return Conflict(new { message = "برای حساب شما قبلاً کد دعوت ثبت شده است." });
        if (await db.MemberSubscriptionOrders.AnyAsync(x => x.UserId == UserId && x.Status == "Paid", ct)) return Conflict(new { message = "کد دعوت فقط پیش از اولین خرید اشتراک قابل ثبت است." });
        var referrer = await users.Users.SingleOrDefaultAsync(x => x.ReferralCode == code, ct);
        if (referrer is null) return NotFound(new { message = "کد دعوت پیدا نشد." });
        if (referrer.Id == UserId) return BadRequest(new { message = "نمی‌توانید از کد دعوت خودتان استفاده کنید." });
        db.ReferralRedemptions.Add(new ReferralRedemption { ReferrerUserId = referrer.Id, ReferredUserId = UserId, Code = code });
        db.MemberNotifications.Add(new MemberNotification { UserId = referrer.Id, Title = "دعوت جدید", Message = "یک کاربر با کد دعوت شما ثبت‌نام کرده است. پس از اولین خرید او، پاداش فعال می‌شود.", Link = "/account" });
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return Ok(new { message = "کد دعوت ثبت شد. پس از اولین خرید اشتراک، شما و دعوت‌کننده هرکدام ۱۰۰ امتیاز دریافت می‌کنید." });
    }
}
public sealed class ApplyReferralRequest { [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.MaxLength(24)] public string Code { get; set; } = ""; }
