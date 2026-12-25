using System.Security.Claims;
using System.Diagnostics;
using System.ComponentModel;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Models;
using Nabz.Api.Services;

namespace Nabz.Api.Controllers;

[ApiController, Authorize, Route("api/organization")]
public sealed class OrganizationController(NabzDbContext db, UserManager<ApplicationUser> users, IConfiguration configuration) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? "";
    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private async Task<(SubscriptionGroup? Group, bool IsOwner, string Role)> GetAccess(CancellationToken ct)
    {
        var owned = await db.SubscriptionGroups.AsNoTracking().FirstOrDefaultAsync(x => x.OwnerUserId == UserId && x.IsActive && x.GroupType == "Organization", ct);
        if (owned is not null) return (owned, true, "Owner");
        var member = await db.SubscriptionGroupMembers.AsNoTracking().Where(x => x.UserId == UserId)
            .Join(db.SubscriptionGroups, m => m.GroupId, g => g.Id, (m,g) => new { Group=g, m.OrganizationRole })
            .FirstOrDefaultAsync(x => x.Group.IsActive && x.Group.GroupType == "Organization", ct);
        return member is null ? (null, false, "") : (member.Group, false, member.OrganizationRole);
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken ct)
    {
        var access = await GetAccess(ct);
        if (access.Group is null || access.Role is not ("Owner" or "Manager")) return Forbid();
        var owner = await users.FindByIdAsync(access.Group.OwnerUserId);
        var members = await (from m in db.SubscriptionGroupMembers join u in db.Users on m.UserId equals u.Id
            where m.GroupId == access.Group.Id orderby m.AddedAtUtc
            select new { userId=u.Id, displayName=u.DisplayName, email=u.Email, role=m.OrganizationRole, addedAtUtc=m.AddedAtUtc }).ToListAsync(ct);
        var pendingInvitations = await db.OrganizationInvitations.AsNoTracking().Where(x => x.GroupId == access.Group.Id && x.Status == "Pending" && x.ExpiresAtUtc > DateTime.UtcNow)
            .OrderByDescending(x => x.CreatedAtUtc).Select(x => new { x.Id, x.Email, role=x.OrganizationRole, x.ExpiresAtUtc, x.CreatedAtUtc }).ToListAsync(ct);
        var invoices = access.IsOwner
            ? (await db.OrganizationInvoices.AsNoTracking().Where(x => x.OwnerUserId == access.Group.OwnerUserId)
                .OrderByDescending(x => x.IssuedAtUtc).Take(20).Select(x => new { x.Id, x.InvoiceNumber, x.Description, x.TotalAmount, x.Currency, x.Status, x.IssuedAtUtc }).ToListAsync(ct)).Cast<object>().ToList()
            : new List<object>();
        return Ok(new { group = new { access.Group.Id, access.Group.Name, access.Group.MaxMembers, access.Group.CreatedAtUtc, expiresAtUtc=owner?.SubscriptionExpiresAtUtc },
            isOwner=access.IsOwner, role=access.Role, members, pendingInvitations, invoices, memberCount=members.Count+1 });
    }

    [HttpPost("invitations")]
    public async Task<IActionResult> Invite(OrganizationInviteRequest request, CancellationToken ct)
    {
        var access = await GetAccess(ct);
        if (access.Group is null || access.Role is not ("Owner" or "Manager")) return Forbid();
        var owner = await users.FindByIdAsync(access.Group.OwnerUserId);
        if (owner?.SubscriptionExpiresAtUtc is null || owner.SubscriptionExpiresAtUtc <= DateTime.UtcNow)
            return Conflict(new { message = "اشتراک سازمان منقضی شده است." });
        var email = (request.Email ?? "").Trim().ToLowerInvariant();
        if (email.Length is < 5 or > 254 || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email)) return BadRequest(new { message="ایمیل معتبر نیست." });
        var role = (request.Role ?? "Member").Trim();
        if (role is not ("Manager" or "Member")) return BadRequest(new { message="نقش دعوت‌شونده معتبر نیست." });
        if (role == "Manager" && !access.IsOwner) return Forbid();
        var target = await users.FindByEmailAsync(email);
        if (target is not null && (target.Id == access.Group.OwnerUserId || await db.SubscriptionGroupMembers.AnyAsync(x=>x.UserId==target.Id,ct) || await db.SubscriptionGroups.AnyAsync(x=>x.OwnerUserId==target.Id && x.IsActive,ct)))
            return Conflict(new { message="این حساب هم‌اکنون عضو یا مالک یک گروه است." });
        var used = await db.SubscriptionGroupMembers.CountAsync(x=>x.GroupId==access.Group.Id,ct);
        var pending = await db.OrganizationInvitations.CountAsync(x=>x.GroupId==access.Group.Id && x.Status=="Pending" && x.ExpiresAtUtc>DateTime.UtcNow,ct);
        if (used + pending >= access.Group.MaxMembers - 1) return Conflict(new { message="ظرفیت سازمان تکمیل شده است." });
        if (await db.OrganizationInvitations.AnyAsync(x=>x.GroupId==access.Group.Id && x.Email==email && x.Status=="Pending" && x.ExpiresAtUtc>DateTime.UtcNow,ct)) return Conflict(new { message="برای این ایمیل دعوت فعال وجود دارد." });
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+','-').Replace('/','_');
        var invitation = new OrganizationInvitation { GroupId=access.Group.Id, Email=email, TokenHash=Hash(token), OrganizationRole=role, InvitedByUserId=UserId, ExpiresAtUtc=DateTime.UtcNow.AddDays(7) };
        db.OrganizationInvitations.Add(invitation);
        var frontendBase = (configuration["App:FrontendBaseUrl"] ?? configuration.GetSection("Cors:Origins").Get<string[]>()?.FirstOrDefault() ?? "").TrimEnd('/');
        var inviteUrl = string.IsNullOrWhiteSpace(frontendBase) ? "" : $"{frontendBase}/organization?invite={Uri.EscapeDataString(token)}";
        var emailQueued = !string.IsNullOrWhiteSpace(inviteUrl) && TransactionalEmailQueue.Enqueue(db, configuration, email, $"دعوت به سازمان {access.Group.Name} در Ashkan Nabz", $"شما به سازمان «{access.Group.Name}» دعوت شده‌اید.\nنقش: {role}\nبرای پذیرش دعوت وارد حساب کاربری خود شوید و این پیوند را باز کنید:\n{inviteUrl}\nاین دعوت تا {invitation.ExpiresAtUtc:yyyy-MM-dd HH:mm} UTC معتبر است.");
        await db.SaveChangesAsync(ct);
        // The raw token is returned once for manual sharing if transactional email is not configured.
        return Ok(new { invitationId=invitation.Id, email, role, expiresAtUtc=invitation.ExpiresAtUtc, invitationToken=emailQueued ? null : token, emailQueued, message="دعوت ساخته شد." });
    }

    [HttpPost("invitations/accept")]
    public async Task<IActionResult> Accept(OrganizationAcceptInvitationRequest request, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(UserId);
        if (user is null || string.IsNullOrWhiteSpace(user.Email)) return Unauthorized();
        var token = (request.Token ?? "").Trim();
        if (token.Length < 30 || token.Length > 100) return BadRequest(new { message="توکن دعوت معتبر نیست." });
        var invitation = await db.OrganizationInvitations.Include(x=>x.Group).SingleOrDefaultAsync(x=>x.TokenHash==Hash(token),ct);
        if (invitation is null || invitation.Status!="Pending" || invitation.ExpiresAtUtc<=DateTime.UtcNow || invitation.Group is null || !invitation.Group.IsActive)
            return NotFound(new { message="دعوت پیدا نشد یا منقضی شده است." });
        if (!string.Equals(user.Email, invitation.Email, StringComparison.OrdinalIgnoreCase)) return Forbid();
        if (await db.SubscriptionGroupMembers.AnyAsync(x=>x.UserId==UserId,ct) || await db.SubscriptionGroups.AnyAsync(x=>x.OwnerUserId==UserId && x.IsActive,ct)) return Conflict(new { message="حساب شما عضو یا مالک گروه دیگری است." });
        var count=await db.SubscriptionGroupMembers.CountAsync(x=>x.GroupId==invitation.GroupId,ct);
        if (count>=invitation.Group.MaxMembers-1) return Conflict(new { message="ظرفیت سازمان تکمیل شده است." });
        await using var tx=await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);
        db.SubscriptionGroupMembers.Add(new SubscriptionGroupMember { GroupId=invitation.GroupId, UserId=UserId, OrganizationRole=invitation.OrganizationRole });
        invitation.Status="Accepted"; invitation.AcceptedAtUtc=DateTime.UtcNow;
        db.MemberNotifications.Add(new MemberNotification { UserId=UserId, Title="عضویت سازمانی فعال شد", Message=$"شما به سازمان «{invitation.Group.Name}» در Ashkan Nabz پیوستید.", Link="/organization" });
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return Ok(new { message="عضویت سازمانی با موفقیت فعال شد.", groupName=invitation.Group.Name, role=invitation.OrganizationRole });
    }

    [HttpPatch("members/{memberId}/role")]
    public async Task<IActionResult> SetRole(string memberId, OrganizationMemberRoleRequest request, CancellationToken ct)
    {
        var access=await GetAccess(ct);
        if(access.Group is null || !access.IsOwner || access.Group.GroupType!="Organization") return Forbid();
        if(request.Role is not ("Manager" or "Member")) return BadRequest(new { message="نقش باید Manager یا Member باشد." });
        var member=await db.SubscriptionGroupMembers.SingleOrDefaultAsync(x=>x.GroupId==access.Group.Id && x.UserId==memberId,ct);
        if(member is null) return NotFound();
        member.OrganizationRole=request.Role; await db.SaveChangesAsync(ct);
        return Ok(new { userId=memberId, role=member.OrganizationRole });
    }

    [HttpDelete("members/{memberId}")]
    public async Task<IActionResult> Remove(string memberId, CancellationToken ct)
    {
        var access=await GetAccess(ct);
        if(access.Group is null || access.Role is not ("Owner" or "Manager")) return Forbid();
        var member=await db.SubscriptionGroupMembers.SingleOrDefaultAsync(x=>x.GroupId==access.Group.Id && x.UserId==memberId,ct);
        if(member is null) return NotFound();
        if(!access.IsOwner && member.OrganizationRole=="Manager") return Forbid();
        db.SubscriptionGroupMembers.Remove(member);
        db.MemberNotifications.Add(new MemberNotification { UserId=memberId, Title="پایان دسترسی سازمانی", Message=$"دسترسی شما به سازمان «{access.Group.Name}» پایان یافت.", Link="/account" });
        await db.SaveChangesAsync(ct); return NoContent();
    }


    [HttpGet("analytics")]
    public async Task<IActionResult> Analytics(CancellationToken ct)
    {
        var access = await GetAccess(ct);
        if (access.Group is null || access.Role is not ("Owner" or "Manager")) return Forbid();
        var groupId = access.Group.Id;
        var memberRows = await db.SubscriptionGroupMembers.AsNoTracking().Where(x => x.GroupId == groupId)
            .GroupBy(x => x.OrganizationRole).Select(x => new { role = x.Key, count = x.Count() }).ToListAsync(ct);
        var pendingInvites = await db.OrganizationInvitations.CountAsync(x => x.GroupId == groupId && x.Status == "Pending" && x.ExpiresAtUtc > DateTime.UtcNow, ct);
        var acceptedInvites = await db.OrganizationInvitations.CountAsync(x => x.GroupId == groupId && x.Status == "Accepted", ct);
        var invoices = access.IsOwner ? await db.OrganizationInvoices.AsNoTracking().Where(x => x.OwnerUserId == access.Group.OwnerUserId).ToListAsync(ct) : new List<OrganizationInvoice>();
        var paidTotal = invoices.Where(x => x.Status == "Paid").Sum(x => x.TotalAmount);
        return Ok(new { memberCount = memberRows.Sum(x => x.count) + 1, capacity = access.Group.MaxMembers,
            availableSeats = Math.Max(0, access.Group.MaxMembers - memberRows.Sum(x => x.count) - 1), pendingInvitations = pendingInvites,
            acceptedInvitations = acceptedInvites, managers = memberRows.FirstOrDefault(x => x.role == "Manager")?.count ?? 0,
            members = memberRows.FirstOrDefault(x => x.role == "Member")?.count ?? 0, invoiceCount = invoices.Count,
            paidInvoiceTotal = paidTotal, currency = invoices.FirstOrDefault()?.Currency ?? "IRR" });
    }

    [HttpGet("analytics/export.csv")]
    public async Task<IActionResult> ExportAnalytics(CancellationToken ct)
    {
        var access = await GetAccess(ct);
        if (access.Group is null || access.Role is not ("Owner" or "Manager")) return Forbid();
        static string Csv(string? value)
        {
            var safe = (value ?? "").Replace("\r", " ").Replace("\n", " ");
            if (safe.TrimStart().StartsWith('=') || safe.TrimStart().StartsWith('+') || safe.TrimStart().StartsWith('-') || safe.TrimStart().StartsWith('@')) safe = "'" + safe;
            return "\"" + safe.Replace("\"", "\"\"") + "\"";
        }
        var rows = new List<string[]> { ["بخش", "عنوان", "مقدار", "تاریخ UTC"] };
        rows.Add(["سازمان", "نام سازمان", access.Group.Name, access.Group.CreatedAtUtc.ToString("O")]);
        rows.Add(["سازمان", "ظرفیت کل", access.Group.MaxMembers.ToString(), ""]);
        var members = await (from m in db.SubscriptionGroupMembers.AsNoTracking() join u in db.Users.AsNoTracking() on m.UserId equals u.Id
            where m.GroupId == access.Group.Id select new { u.DisplayName, u.Email, m.OrganizationRole, m.AddedAtUtc }).ToListAsync(ct);
        rows.Add(["اعضا", "مالک", "مالک سازمان", ""]);
        foreach (var m in members) rows.Add(["اعضا", m.OrganizationRole, $"{m.DisplayName} ({m.Email})", m.AddedAtUtc.ToString("O")]);
        var invitations = await db.OrganizationInvitations.AsNoTracking().Where(x => x.GroupId == access.Group.Id)
            .Select(x => new { x.Email, x.OrganizationRole, x.Status, x.ExpiresAtUtc, x.CreatedAtUtc }).ToListAsync(ct);
        foreach (var i in invitations) rows.Add(["دعوت", $"{i.OrganizationRole} / {i.Status}", i.Email, i.CreatedAtUtc.ToString("O")]);
        if (access.IsOwner)
        {
            var invoices = await db.OrganizationInvoices.AsNoTracking().Where(x => x.OwnerUserId == access.Group.OwnerUserId)
                .OrderByDescending(x => x.IssuedAtUtc).ToListAsync(ct);
            foreach (var invoice in invoices) rows.Add(["فاکتور", $"{invoice.InvoiceNumber} / {invoice.Status}", $"{invoice.TotalAmount:0.##} {invoice.Currency}", invoice.IssuedAtUtc.ToString("O")]);
        }
        var csv = string.Join("\r\n", rows.Select(row => string.Join(",", row.Select(Csv))));
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"ashkan-nabz-organization-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    [HttpGet("invoices/{id:long}/print")]
    public async Task<IActionResult> PrintInvoice(long id, CancellationToken ct)
    {
        var invoice = await GetOwnedInvoiceAsync(id, ct);
        if (invoice is null) return Forbid();
        return Content(BuildInvoiceHtml(invoice), "text/html; charset=utf-8");
    }

    [HttpGet("invoices/{id:long}/pdf")]
    public async Task<IActionResult> DownloadInvoicePdf(long id, CancellationToken ct)
    {
        var invoice = await GetOwnedInvoiceAsync(id, ct);
        if (invoice is null) return Forbid();
        var chromium = configuration["Pdf:ChromiumPath"] ?? (OperatingSystem.IsWindows() ? "chrome.exe" : "/usr/bin/chromium");
        var tempRoot = Path.Combine(Path.GetTempPath(), "ashkan-nabz-pdf");
        Directory.CreateDirectory(tempRoot);
        var key = Guid.NewGuid().ToString("N");
        var htmlPath = Path.Combine(tempRoot, $"{key}.html");
        var pdfPath = Path.Combine(tempRoot, $"{key}.pdf");
        var profilePath = Path.Combine(tempRoot, $"profile-{key}");
        try
        {
            await System.IO.File.WriteAllTextAsync(htmlPath, BuildInvoiceHtml(invoice), new UTF8Encoding(false), ct);
            var start = new ProcessStartInfo
            {
                FileName = chromium, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = false, RedirectStandardError = false
            };
            start.ArgumentList.Add("--headless");
            start.ArgumentList.Add("--no-sandbox");
            start.ArgumentList.Add("--disable-gpu");
            start.ArgumentList.Add("--disable-dev-shm-usage");
            start.ArgumentList.Add("--disable-background-networking");
            start.ArgumentList.Add("--disable-extensions");
            start.ArgumentList.Add("--no-zygote");
            start.ArgumentList.Add($"--user-data-dir={profilePath}");
            start.ArgumentList.Add("--no-pdf-header-footer");
            start.ArgumentList.Add($"--print-to-pdf={pdfPath}");
            start.ArgumentList.Add(new Uri(htmlPath).AbsoluteUri);
            using var process = Process.Start(start);
            if (process is null) return StatusCode(503, new { message = "موتور تولید PDF در دسترس نیست. مسیر Chromium را در Pdf:ChromiumPath تنظیم کنید." });
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(35));
            try { await process.WaitForExitAsync(timeout.Token); }
            catch (OperationCanceledException)
            {
                try { process.Kill(entireProcessTree: true); } catch { }
                try { await process.WaitForExitAsync(CancellationToken.None); } catch { }
                if (ct.IsCancellationRequested) throw;
                return StatusCode(504, new { message = "تولید PDF بیش از زمان مجاز طول کشید." });
            }
            if (process.ExitCode != 0 || !System.IO.File.Exists(pdfPath))
                return StatusCode(503, new { message = "تولید PDF ناموفق بود. تنظیمات Chromium و فونت‌های فارسی را بررسی کنید." });
            var bytes = await System.IO.File.ReadAllBytesAsync(pdfPath, ct);
            if (bytes.Length < 500 || bytes[0] != 0x25 || bytes[1] != 0x50 || bytes[2] != 0x44 || bytes[3] != 0x46 || bytes[4] != 0x2D)
                return StatusCode(503, new { message = "خروجی PDF معتبر نیست." });
            return File(bytes, "application/pdf", $"{invoice.InvoiceNumber}.pdf");
        }
        catch (Win32Exception)
        {
            return StatusCode(503, new { message = "Chromium پیدا نشد. آن را نصب کنید یا Pdf:ChromiumPath را تنظیم کنید." });
        }
        finally
        {
            try { if (System.IO.File.Exists(htmlPath)) System.IO.File.Delete(htmlPath); } catch { }
            try { if (System.IO.File.Exists(pdfPath)) System.IO.File.Delete(pdfPath); } catch { }
            try { if (Directory.Exists(profilePath)) Directory.Delete(profilePath, recursive: true); } catch { }
        }
    }

    private async Task<OrganizationInvoice?> GetOwnedInvoiceAsync(long id, CancellationToken ct)
    {
        var access = await GetAccess(ct);
        if (access.Group is null || !access.IsOwner) return null;
        return await db.OrganizationInvoices.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.OwnerUserId == UserId, ct);
    }

    private static string BuildInvoiceHtml(OrganizationInvoice invoice)
    {
        static string E(string? value) => System.Net.WebUtility.HtmlEncode(value ?? "—");
        return $$"""<!doctype html><html lang="fa" dir="rtl"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>فاکتور {{E(invoice.InvoiceNumber)}} - Ashkan Nabz</title><style>@page{size:A4;margin:16mm}body{font-family:"Noto Naskh Arabic",Tahoma,Arial,sans-serif;background:#f4f6f3;color:#202820;margin:0;padding:32px}.sheet{max-width:760px;margin:auto;background:white;padding:42px;border:1px solid #e3e8e2;border-radius:16px}header{display:flex;justify-content:space-between;border-bottom:2px solid #287c61;padding-bottom:24px}h1{font-size:26px;margin:0 0 8px}small,.muted{color:#6b756d}.row{display:flex;justify-content:space-between;padding:15px 0;border-bottom:1px solid #edf0ec}.total{font-size:22px;font-weight:bold;color:#287c61}button{margin-top:24px;border:0;border-radius:8px;background:#287c61;color:white;padding:12px 22px;font-size:14px;cursor:pointer}@media print{body{background:white;padding:0}.sheet{border:0;border-radius:0}button{display:none}}</style></head><body><main class="sheet"><header><div><h1>فاکتور فروش</h1><b>Ashkan Nabz</b><p class="muted">سامانه مجله دیجیتال اشکان نبض</p></div><div><b>{{E(invoice.InvoiceNumber)}}</b><p class="muted">تاریخ صدور: {{invoice.IssuedAtUtc:yyyy/MM/dd}}</p><p>وضعیت: {{E(invoice.Status)}}</p></div></header><section><div class="row"><span>صورتحساب برای</span><b>{{E(invoice.CustomerName)}}</b></div><div class="row"><span>ایمیل</span><b>{{E(invoice.CustomerEmail)}}</b></div><div class="row"><span>شرح</span><b>{{E(invoice.Description)}}</b></div><div class="row"><span>مبلغ پایه</span><b>{{invoice.Subtotal:N0}} {{E(invoice.Currency)}}</b></div><div class="row"><span>تخفیف</span><b>{{invoice.DiscountAmount:N0}} {{E(invoice.Currency)}}</b></div><div class="row total"><span>مبلغ نهایی</span><b>{{invoice.TotalAmount:N0}} {{E(invoice.Currency)}}</b></div></section><p class="muted">این فاکتور توسط سامانه Ashkan Nabz تولید شده است.</p><button onclick="window.print()">چاپ / ذخیره به‌صورت PDF</button></main></body></html>""";
    }

    [HttpGet("invoices")]
    public async Task<IActionResult> Invoices(CancellationToken ct)
    {
        var access=await GetAccess(ct);
        if(access.Group is null || !access.IsOwner) return Forbid();
        var rows=await db.OrganizationInvoices.AsNoTracking().Where(x=>x.OwnerUserId==UserId)
            .OrderByDescending(x=>x.IssuedAtUtc).Select(x=>new { x.Id,x.InvoiceNumber,x.Description,x.CustomerName,x.CustomerEmail,x.Subtotal,x.DiscountAmount,x.TotalAmount,x.Currency,x.Status,x.IssuedAtUtc }).ToListAsync(ct);
        return Ok(rows);
    }
}

public sealed class OrganizationInviteRequest { public string Email { get; set; } = ""; public string Role { get; set; } = "Member"; }
public sealed class OrganizationAcceptInvitationRequest { public string Token { get; set; } = ""; }
public sealed class OrganizationMemberRoleRequest { public string Role { get; set; } = "Member"; }
