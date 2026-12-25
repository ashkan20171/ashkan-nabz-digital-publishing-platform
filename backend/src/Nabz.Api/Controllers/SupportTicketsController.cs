using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Models;
using Nabz.Api.Services;

namespace Nabz.Api.Controllers;

[ApiController, Authorize, Route("api/support/tickets")]
public sealed class SupportTicketsController(NabzDbContext db, IConfiguration configuration) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? "";

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var rows = await db.SupportTickets.AsNoTracking().Where(x => x.UserId == UserId)
            .OrderByDescending(x => x.UpdatedAtUtc).Select(x => new { x.Id, x.TicketNumber, x.Subject, x.Category, x.Priority, x.Status, x.CreatedAtUtc, x.UpdatedAtUtc }).ToListAsync(ct);
        return Ok(rows);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateSupportTicketRequest request, CancellationToken ct)
    {
        var subject = (request.Subject ?? "").Trim(); var body = (request.Message ?? "").Trim();
        if (subject.Length is < 5 or > 180) return BadRequest(new { message = "عنوان باید بین ۵ تا ۱۸۰ نویسه باشد." });
        if (body.Length is < 10 or > 5000) return BadRequest(new { message = "متن درخواست باید بین ۱۰ تا ۵۰۰۰ نویسه باشد." });
        var category = (request.Category ?? "General").Trim();
        if (category is not ("General" or "Technical" or "Billing" or "Subscription" or "Organization")) return BadRequest(new { message = "دسته‌بندی معتبر نیست." });
        var ticket = new SupportTicket { UserId = UserId, TicketNumber = $"NBZ-{DateTime.UtcNow:yyMMdd}-{Guid.NewGuid():N}"[..23].ToUpperInvariant(), Subject = subject, Category = category, Priority = "Normal", Status = "Open" };
        ticket.Messages.Add(new SupportTicketMessage { SenderUserId = UserId, SenderRole = "Customer", Body = body });
        db.SupportTickets.Add(ticket);
        var supportEmail = configuration["Email:Support:Address"];
        TransactionalEmailQueue.Enqueue(db, configuration, supportEmail, $"تیکت جدید {ticket.TicketNumber}", $"یک درخواست پشتیبانی جدید ثبت شد.\nموضوع: {subject}\nشماره: {ticket.TicketNumber}");
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Detail), new { id = ticket.Id }, new { ticket.Id, ticket.TicketNumber, ticket.Subject, ticket.Category, ticket.Status, ticket.CreatedAtUtc });
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Detail(long id, CancellationToken ct)
    {
        var ticket = await db.SupportTickets.AsNoTracking().Where(x => x.Id == id && x.UserId == UserId)
            .Select(x => new { x.Id, x.TicketNumber, x.Subject, x.Category, x.Priority, x.Status, x.CreatedAtUtc, x.UpdatedAtUtc,
                messages = x.Messages.OrderBy(m => m.CreatedAtUtc).Select(m => new { m.Id, m.SenderRole, m.Body, m.CreatedAtUtc }),
                attachments = db.SupportTicketAttachments.Where(a => a.TicketId == x.Id).OrderBy(a => a.CreatedAtUtc).Select(a => new { a.Id, a.OriginalFileName, a.ContentType, a.SizeBytes, a.CreatedAtUtc }) }).SingleOrDefaultAsync(ct);
        return ticket is null ? NotFound() : Ok(ticket);
    }

    [HttpPost("{id:long}/messages")]
    public async Task<IActionResult> Reply(long id, SupportTicketMessageRequest request, CancellationToken ct)
    {
        var body = (request.Message ?? "").Trim();
        if (body.Length is < 2 or > 5000) return BadRequest(new { message = "پاسخ باید بین ۲ تا ۵۰۰۰ نویسه باشد." });
        var ticket = await db.SupportTickets.SingleOrDefaultAsync(x => x.Id == id && x.UserId == UserId, ct);
        if (ticket is null) return NotFound();
        if (ticket.Status == "Closed") return Conflict(new { message = "این تیکت بسته شده است. برای پیگیری جدید، تیکت تازه‌ای ثبت کنید." });
        ticket.Messages.Add(new SupportTicketMessage { SenderUserId = UserId, SenderRole = "Customer", Body = body });
        ticket.Status = "Open"; ticket.UpdatedAtUtc = DateTime.UtcNow;
        TransactionalEmailQueue.Enqueue(db, configuration, configuration["Email:Support:Address"], $"پاسخ مشتری به تیکت {ticket.TicketNumber}", body);
        await db.SaveChangesAsync(ct);
        return Ok(new { message = "پاسخ شما ثبت شد." });
    }
}

[ApiController, Authorize(Roles = "Admin"), Route("api/admin/support/tickets")]
public sealed class AdminSupportTicketsController(NabzDbContext db, IConfiguration configuration) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? status, CancellationToken ct)
    {
        var query = db.SupportTickets.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        var rows = await (from t in query join u in db.Users on t.UserId equals u.Id orderby t.UpdatedAtUtc descending
            select new { t.Id, t.TicketNumber, t.Subject, t.Category, t.Priority, t.Status, t.CreatedAtUtc, t.UpdatedAtUtc, customer = u.DisplayName, email = u.Email }).Take(300).ToListAsync(ct);
        return Ok(rows);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Detail(long id, CancellationToken ct)
    {
        var ticket = await db.SupportTickets.AsNoTracking().Where(x => x.Id == id).Select(x => new { x.Id, x.TicketNumber, x.Subject, x.Category, x.Priority, x.Status, x.UserId, x.CreatedAtUtc,
            messages = x.Messages.OrderBy(m => m.CreatedAtUtc).Select(m => new { m.Id, m.SenderRole, m.Body, m.CreatedAtUtc }),
                attachments = db.SupportTicketAttachments.Where(a => a.TicketId == x.Id).OrderBy(a => a.CreatedAtUtc).Select(a => new { a.Id, a.OriginalFileName, a.ContentType, a.SizeBytes, a.CreatedAtUtc }) }).SingleOrDefaultAsync(ct);
        return ticket is null ? NotFound() : Ok(ticket);
    }

    [HttpPost("{id:long}/messages")]
    public async Task<IActionResult> Reply(long id, SupportTicketMessageRequest request, CancellationToken ct)
    {
        var body = (request.Message ?? "").Trim(); if (body.Length is < 2 or > 5000) return BadRequest(new { message = "متن پاسخ معتبر نیست." });
        var ticket = await db.SupportTickets.SingleOrDefaultAsync(x => x.Id == id, ct); if (ticket is null) return NotFound();
        if (ticket.Status == "Closed") return Conflict(new { message = "تیکت بسته شده است." });
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? "";
        ticket.Messages.Add(new SupportTicketMessage { SenderUserId = adminId, SenderRole = "Support", Body = body });
        ticket.Status = "Answered"; ticket.UpdatedAtUtc = DateTime.UtcNow;
        db.MemberNotifications.Add(new MemberNotification { UserId = ticket.UserId, Title = "پاسخ جدید پشتیبانی", Message = $"برای تیکت {ticket.TicketNumber} پاسخ جدیدی ثبت شد.", Link = "/support" });
        var customerEmail = await db.Users.Where(x => x.Id == ticket.UserId).Select(x => x.Email).SingleOrDefaultAsync(ct);
        TransactionalEmailQueue.Enqueue(db, configuration, customerEmail, $"پاسخ پشتیبانی Ashkan Nabz - {ticket.TicketNumber}", $"کارشناس پشتیبانی به درخواست شما پاسخ داده است.\n\n{body}\n\nبرای مشاهده گفتگو وارد حساب کاربری خود شوید.");
        await db.SaveChangesAsync(ct); return Ok(new { message = "پاسخ ثبت شد." });
    }

    [HttpPatch("{id:long}/status")]
    public async Task<IActionResult> SetStatus(long id, SupportTicketStatusRequest request, CancellationToken ct)
    {
        if (request.Status is not ("Open" or "InProgress" or "Answered" or "Closed")) return BadRequest(new { message = "وضعیت معتبر نیست." });
        var ticket = await db.SupportTickets.SingleOrDefaultAsync(x => x.Id == id, ct); if (ticket is null) return NotFound();
        ticket.Status = request.Status; ticket.UpdatedAtUtc = DateTime.UtcNow; ticket.ClosedAtUtc = request.Status == "Closed" ? DateTime.UtcNow : null;
        await db.SaveChangesAsync(ct); return Ok(new { ticket.Status });
    }
}

public sealed class CreateSupportTicketRequest { public string Subject { get; set; } = ""; public string Category { get; set; } = "General"; public string Message { get; set; } = ""; }
public sealed class SupportTicketMessageRequest { public string Message { get; set; } = ""; }
public sealed class SupportTicketStatusRequest { public string Status { get; set; } = "Open"; }
