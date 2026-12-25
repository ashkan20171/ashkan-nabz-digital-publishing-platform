using System.Net.Mail;
using System.Text.Json;
using System.Text.Encodings.Web;
using Nabz.Api.Data;
using Nabz.Api.Models;

namespace Nabz.Api.Services;

public sealed record TransactionalEmailJobPayload(string To, string Subject, string BodyText);

public static class TransactionalEmailQueue
{
    public static bool Enqueue(NabzDbContext db, IConfiguration configuration, string? to, string subject, string body)
    {
        if (string.IsNullOrWhiteSpace(configuration["Email:Smtp:Host"]) || string.IsNullOrWhiteSpace(configuration["Email:Smtp:From"])) return false;
        if (string.IsNullOrWhiteSpace(to) || !MailAddress.TryCreate(to.Trim(), out var address)) return false;
        static string Clean(string value, int max) => new(value.Where(c => !char.IsControl(c)).Take(max).ToArray());
        var safeSubject = Clean(subject.Replace("\r", " ").Replace("\n", " "), 160);
        var safeBody = Clean(body.Replace("\r", " ").Replace("\n", " "), 1400);
        var jsonOptions = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        var payloadJson = JsonSerializer.Serialize(new TransactionalEmailJobPayload(address.Address, safeSubject, safeBody), jsonOptions);
        if (payloadJson.Length > 3900) return false;
        db.BackgroundJobs.Add(new BackgroundJob
        {
            JobType = "SendTransactionalEmail",
            PayloadJson = payloadJson,
            Status = "Queued", Attempts = 0, MaxAttempts = 5, AvailableAtUtc = DateTime.UtcNow
        });
        return true;
    }
}
