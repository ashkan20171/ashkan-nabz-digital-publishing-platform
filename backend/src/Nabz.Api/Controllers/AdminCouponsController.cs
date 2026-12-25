using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Models;

namespace Nabz.Api.Controllers;

[ApiController, Authorize(Roles = "Admin,Editor"), Route("api/admin/coupons")]
public sealed class AdminCouponsController(NabzDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get() => Ok(await db.PromotionCoupons.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc).Select(x => new { x.Id, x.Code, x.Title, x.DiscountPercent, x.DiscountAmount, x.BonusDays, x.MaxRedemptions, x.RedeemedCount, x.StartsAtUtc, x.EndsAtUtc, x.PlanCode, x.IsActive }).ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Create(CouponUpsertRequest request)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.PromotionCoupons.AnyAsync(x => x.Code == code)) return Conflict(new { message = "این کد قبلاً ثبت شده است." });
        if (request.DiscountPercent == 0 && request.DiscountAmount <= 0 && request.BonusDays <= 0) return BadRequest(new { message = "حداقل یک نوع تخفیف یا روز هدیه تعیین کنید." });
        if (decimal.Truncate(request.DiscountAmount) != request.DiscountAmount) return BadRequest(new { message = "مبلغ تخفیف باید عدد صحیح ریال باشد." });
        if (request.StartsAtUtc.HasValue && request.EndsAtUtc.HasValue && request.EndsAtUtc <= request.StartsAtUtc) return BadRequest(new { message = "پایان اعتبار باید بعد از زمان شروع باشد." });
        var coupon = new PromotionCoupon { Code = code, Title = request.Title.Trim(), DiscountPercent = request.DiscountPercent, DiscountAmount = request.DiscountAmount, BonusDays = request.BonusDays, MaxRedemptions = request.MaxRedemptions, StartsAtUtc = request.StartsAtUtc, EndsAtUtc = request.EndsAtUtc, PlanCode = string.IsNullOrWhiteSpace(request.PlanCode) ? null : request.PlanCode, IsActive = request.IsActive };
        db.PromotionCoupons.Add(coupon); await db.SaveChangesAsync(); return Created($"/api/admin/coupons/{coupon.Id}", new { coupon.Id, coupon.Code });
    }

    [HttpPatch("{id:int}/active")]
    public async Task<IActionResult> SetActive(int id, [FromBody] CouponActiveRequest request)
    { var coupon = await db.PromotionCoupons.FindAsync(id); if (coupon is null) return NotFound(); coupon.IsActive = request.IsActive; await db.SaveChangesAsync(); return NoContent(); }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    { var coupon = await db.PromotionCoupons.FindAsync(id); if (coupon is null) return NotFound(); if (await db.CouponRedemptions.AnyAsync(x => x.CouponId == id) || await db.MemberSubscriptionOrders.AnyAsync(x => x.CouponCode == coupon.Code)) return Conflict(new { message = "کدی که استفاده شده یا سفارش مرتبط دارد حذف نمی‌شود؛ آن را غیرفعال کنید." }); db.Remove(coupon); await db.SaveChangesAsync(); return NoContent(); }
}

public sealed class CouponUpsertRequest
{
    [Required, MaxLength(40), RegularExpression("^[A-Za-z0-9_-]+$")] public string Code { get; set; } = "";
    [Required, MaxLength(120)] public string Title { get; set; } = "";
    [Range(0, 100)] public int DiscountPercent { get; set; }
    [Range(typeof(decimal), "0", "1000000000000")] public decimal DiscountAmount { get; set; }
    [Range(0, 3650)] public int BonusDays { get; set; }
    [Range(1, 1000000)] public int? MaxRedemptions { get; set; }
    public DateTime? StartsAtUtc { get; set; }
    public DateTime? EndsAtUtc { get; set; }
    [MaxLength(40)] public string? PlanCode { get; set; }
    public bool IsActive { get; set; } = true;
}
public sealed class CouponActiveRequest { public bool IsActive { get; set; } }
