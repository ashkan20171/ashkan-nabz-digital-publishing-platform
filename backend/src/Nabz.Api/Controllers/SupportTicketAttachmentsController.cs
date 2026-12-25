using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Models;

namespace Nabz.Api.Controllers;

[ApiController, Authorize, Route("api/support/tickets/{ticketId:long}/attachments")]
public sealed class SupportTicketAttachmentsController(NabzDbContext db, IWebHostEnvironment environment) : ControllerBase
{
    private const long MaxFileBytes = 10 * 1024 * 1024;
    private static readonly Dictionary<string, string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf", [".png"] = "image/png", [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg",
        [".txt"] = "text/plain", [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
    };
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? "";
    private string StorageRoot => Path.Combine(environment.ContentRootPath, "App_Data", "support-attachments");

    [HttpPost, RequestSizeLimit(11 * 1024 * 1024)]
    public async Task<IActionResult> Upload(long ticketId, IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length is <= 0 or > MaxFileBytes) return BadRequest(new { message = "فایل خالی یا بزرگ‌تر از ۱۰ مگابایت است." });
        var ticket = await db.SupportTickets.SingleOrDefaultAsync(x => x.Id == ticketId && x.UserId == UserId, ct);
        if (ticket is null) return NotFound();
        if (ticket.Status == "Closed") return Conflict(new { message = "برای تیکت بسته‌شده امکان افزودن پیوست وجود ندارد." });
        var extension = Path.GetExtension(Path.GetFileName(file.FileName));
        if (!AllowedTypes.TryGetValue(extension, out var expectedType)) return BadRequest(new { message = "فرمت فایل مجاز نیست. PDF، PNG، JPG، TXT، DOCX و XLSX پشتیبانی می‌شوند." });
        if (!await HasValidSignatureAsync(file, extension, ct)) return BadRequest(new { message = "محتوای فایل با پسوند آن مطابقت ندارد." });
        Directory.CreateDirectory(StorageRoot);
        var storedName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var fullPath = Path.Combine(StorageRoot, storedName);
        var originalName = new string(Path.GetFileName(file.FileName).Where(c => !char.IsControl(c)).ToArray());
        if (originalName.Length > 180) originalName = originalName[..180];
        try
        {
            await using (var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous | FileOptions.WriteThrough))
                await file.CopyToAsync(stream, ct);
            var attachment = new SupportTicketAttachment
            {
                TicketId = ticket.Id, UploadedByUserId = UserId, OriginalFileName = originalName,
                StoredFileName = storedName, ContentType = expectedType, SizeBytes = file.Length
            };
            db.SupportTicketAttachments.Add(attachment);
            ticket.UpdatedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
            return CreatedAtAction(nameof(Download), new { ticketId, attachmentId = attachment.Id }, new { attachment.Id, attachment.OriginalFileName, attachment.ContentType, attachment.SizeBytes, attachment.CreatedAtUtc });
        }
        catch
        {
            if (System.IO.File.Exists(fullPath)) System.IO.File.Delete(fullPath);
            throw;
        }
    }

    [HttpGet("{attachmentId:long}")]
    public async Task<IActionResult> Download(long ticketId, long attachmentId, CancellationToken ct)
    {
        var attachment = await db.SupportTicketAttachments.AsNoTracking()
            .Where(x => x.Id == attachmentId && x.TicketId == ticketId && x.Ticket!.UserId == UserId)
            .SingleOrDefaultAsync(ct);
        if (attachment is null) return NotFound();
        var path = Path.Combine(StorageRoot, attachment.StoredFileName);
        if (!System.IO.File.Exists(path)) return NotFound();
        return PhysicalFile(path, attachment.ContentType, attachment.OriginalFileName, enableRangeProcessing: true);
    }

    private static async Task<bool> HasValidSignatureAsync(IFormFile file, string extension, CancellationToken ct)
    {
        var header = new byte[8];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length), ct);
        return extension.ToLowerInvariant() switch
        {
            ".pdf" => read >= 5 && header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46 && header[4] == 0x2D,
            ".png" => read >= 8 && header.Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            ".jpg" or ".jpeg" => read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".docx" or ".xlsx" => read >= 4 && header[0] == 0x50 && header[1] == 0x4B && header[2] == 0x03 && header[3] == 0x04,
            ".txt" => read > 0 && !header.Take(read).Any(value => value == 0),
            _ => false
        };
    }
}

[ApiController, Authorize(Roles = "Admin"), Route("api/admin/support/tickets/{ticketId:long}/attachments")]
public sealed class AdminSupportTicketAttachmentsController(NabzDbContext db, IWebHostEnvironment environment) : ControllerBase
{
    [HttpGet("{attachmentId:long}")]
    public async Task<IActionResult> Download(long ticketId, long attachmentId, CancellationToken ct)
    {
        var attachment = await db.SupportTicketAttachments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == attachmentId && x.TicketId == ticketId, ct);
        if (attachment is null) return NotFound();
        var path = Path.Combine(environment.ContentRootPath, "App_Data", "support-attachments", attachment.StoredFileName);
        if (!System.IO.File.Exists(path)) return NotFound();
        return PhysicalFile(path, attachment.ContentType, attachment.OriginalFileName, enableRangeProcessing: true);
    }
}
