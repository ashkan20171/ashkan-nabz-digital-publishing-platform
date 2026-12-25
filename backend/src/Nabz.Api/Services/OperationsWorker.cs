using System.Net;
using System.Net.Mail;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Models;

namespace Nabz.Api.Services;

public sealed record CampaignJobPayload(long CampaignId);

public sealed class OperationsWorker(IServiceScopeFactory scopeFactory, IConfiguration configuration, ILogger<OperationsWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var nextReminderRunUtc = DateTime.MinValue;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessOneJobAsync(stoppingToken);
                if (DateTime.UtcNow >= nextReminderRunUtc)
                {
                    await ProcessSubscriptionRemindersAsync(stoppingToken);
                    nextReminderRunUtc = DateTime.UtcNow.AddHours(1);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Ashkan Nabz background worker iteration failed."); }
            await Task.Delay(TimeSpan.FromSeconds(8), stoppingToken);
        }
    }

    private async Task ProcessOneJobAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<NabzDbContext>();
        var staleBefore = DateTime.UtcNow.AddMinutes(-5);
        await db.BackgroundJobs.Where(x => x.Status == "Processing" && x.LockedAtUtc < staleBefore && x.Attempts < x.MaxAttempts)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Status, "Queued").SetProperty(x => x.LockedAtUtc, (DateTime?)null), ct);
        await db.BackgroundJobs.Where(x => x.Status == "Processing" && x.LockedAtUtc < staleBefore && x.Attempts >= x.MaxAttempts)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Status, "Failed").SetProperty(x => x.LastError, "پردازش پس از چند تلاش متوقف شد."), ct);
        var candidate = await db.BackgroundJobs.AsNoTracking().Where(x => x.Status == "Queued" && x.AvailableAtUtc <= DateTime.UtcNow)
            .OrderBy(x => x.CreatedAtUtc).Select(x => x.Id).FirstOrDefaultAsync(ct);
        if (candidate == 0) return;
        var claimed = await db.BackgroundJobs.Where(x => x.Id == candidate && x.Status == "Queued")
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Status, "Processing")
                .SetProperty(x => x.LockedAtUtc, DateTime.UtcNow).SetProperty(x => x.Attempts, x => x.Attempts + 1), ct);
        if (claimed == 0) return;
        var job = await db.BackgroundJobs.SingleAsync(x => x.Id == candidate, ct);
        try
        {
            if (job.JobType == "SendEmailCampaign")
            {
                var payload = JsonSerializer.Deserialize<CampaignJobPayload>(job.PayloadJson) ?? throw new InvalidOperationException("Invalid campaign job payload.");
                await SendCampaignAsync(db, payload.CampaignId, job.Id, ct);
            }
            else if (job.JobType == "SendTransactionalEmail")
            {
                var payload = JsonSerializer.Deserialize<TransactionalEmailJobPayload>(job.PayloadJson) ?? throw new InvalidOperationException("Invalid transactional email payload.");
                await SendTransactionalEmailAsync(payload, ct);
            }
            else throw new InvalidOperationException($"Unsupported background job type: {job.JobType}");
            job.Status = "Completed"; job.CompletedAtUtc = DateTime.UtcNow; job.LastError = "";
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            job.LastError = ex.Message.Length > 1900 ? ex.Message[..1900] : ex.Message;
            if (job.JobType == "SendTransactionalEmail" && job.Attempts < job.MaxAttempts)
            {
                job.Status = "Queued";
                job.AvailableAtUtc = DateTime.UtcNow.AddMinutes(Math.Pow(2, Math.Max(0, job.Attempts - 1)));
                job.LockedAtUtc = null;
            }
            else job.Status = "Failed";
            if (job.JobType == "SendEmailCampaign")
            {
                try
                {
                    var payload = JsonSerializer.Deserialize<CampaignJobPayload>(job.PayloadJson);
                    var campaign = payload is null ? null : await db.EmailCampaigns.SingleOrDefaultAsync(x => x.Id == payload.CampaignId, ct);
                    if (campaign is not null && campaign.Status is "Queued" or "Sending")
                    {
                        campaign.Status = "Failed";
                        campaign.LastError = "پردازش کمپین با خطا متوقف شد؛ جزئیات فنی در لاگ سرور ثبت شده است.";
                        campaign.SentAtUtc = DateTime.UtcNow;
                    }
                }
                catch (Exception updateError) { logger.LogError(updateError, "Could not update failed campaign state for job {JobId}.", job.Id); }
            }
            logger.LogError(ex, "Background job {JobId} failed.", job.Id);
        }
        await db.SaveChangesAsync(CancellationToken.None);
    }

    private async Task SendTransactionalEmailAsync(TransactionalEmailJobPayload payload, CancellationToken ct)
    {
        var host = configuration["Email:Smtp:Host"] ?? throw new InvalidOperationException("SMTP host is missing.");
        var from = configuration["Email:Smtp:From"] ?? throw new InvalidOperationException("SMTP sender is missing.");
        var port = configuration.GetValue("Email:Smtp:Port", 587);
        if (port is < 1 or > 65535) throw new InvalidOperationException("SMTP port is invalid.");
        var username = configuration["Email:Smtp:Username"];
        var password = configuration["Email:Smtp:Password"];
        using var client = new SmtpClient(host, port)
        {
            EnableSsl = configuration.GetValue("Email:Smtp:EnableSsl", true),
            DeliveryMethod = SmtpDeliveryMethod.Network
        };
        if (!string.IsNullOrWhiteSpace(username)) client.Credentials = new NetworkCredential(username, password);
        using var message = new MailMessage(from, payload.To)
        {
            Subject = payload.Subject,
            Body = payload.BodyText,
            IsBodyHtml = false
        };
        await client.SendMailAsync(message, ct);
    }

    private async Task SendCampaignAsync(NabzDbContext db, long campaignId, long jobId, CancellationToken ct)
    {
        var campaign = await db.EmailCampaigns.SingleOrDefaultAsync(x => x.Id == campaignId, ct) ?? throw new InvalidOperationException("Campaign not found.");
        if (campaign.Status is "Sent" or "PartiallySent" or "Failed") return;
        var publicApi = (configuration["Email:PublicApiBaseUrl"] ?? "").TrimEnd('/');
        if (!Uri.TryCreate(publicApi, UriKind.Absolute, out var publicUri) || publicUri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("A public HTTPS API URL is required for unsubscribe links.");
        var host = configuration["Email:Smtp:Host"] ?? throw new InvalidOperationException("SMTP host is missing.");
        var from = configuration["Email:Smtp:From"] ?? throw new InvalidOperationException("SMTP sender is missing.");
        var port = configuration.GetValue("Email:Smtp:Port", 587);
        if (port is < 1 or > 65535) throw new InvalidOperationException("SMTP port is invalid.");
        var recipients = await db.NewsletterSubscribers.AsNoTracking().Where(x => x.IsConfirmed)
            .Select(x => new { x.Id, x.Email, x.UnsubscribeToken }).Take(5000).ToListAsync(ct);
        if (recipients.Count == 0) throw new InvalidOperationException("No confirmed newsletter subscribers.");
        campaign.Status = "Sending"; campaign.RecipientCount = recipients.Count; await db.SaveChangesAsync(ct);
        var deliveries = await db.EmailCampaignDeliveries.Where(x => x.CampaignId == campaignId).ToDictionaryAsync(x => x.SubscriberId, ct);
        var username = configuration["Email:Smtp:Username"]; var password = configuration["Email:Smtp:Password"];
        using var client = new SmtpClient(host, port) { EnableSsl = configuration.GetValue("Email:Smtp:EnableSsl", true), DeliveryMethod = SmtpDeliveryMethod.Network };
        if (!string.IsNullOrWhiteSpace(username)) client.Credentials = new NetworkCredential(username, password);
        var processedSinceHeartbeat = 0;
        foreach (var recipient in recipients)
        {
            ct.ThrowIfCancellationRequested();
            if (processedSinceHeartbeat >= 20)
            {
                await db.BackgroundJobs.Where(x => x.Id == jobId && x.Status == "Processing")
                    .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.LockedAtUtc, DateTime.UtcNow), ct);
                processedSinceHeartbeat = 0;
            }
            deliveries.TryGetValue(recipient.Id, out var delivery);
            if (delivery?.Status == "Sent") continue;
            if (delivery is null)
            {
                delivery = new EmailCampaignDelivery { CampaignId = campaignId, SubscriberId = recipient.Id, Email = recipient.Email };
                deliveries[recipient.Id] = delivery;
                db.EmailCampaignDeliveries.Add(delivery);
            }
            delivery.Attempts++;
            try
            {
                var unsubscribeUrl = $"{publicApi}/api/newsletter/unsubscribe?token={Uri.EscapeDataString(recipient.UnsubscribeToken)}";
                var body = $"{campaign.BodyText}\n\n------------------------------\nبرای لغو عضویت در خبرنامه Ashkan Nabz از این پیوند استفاده کنید:\n{unsubscribeUrl}";
                using var message = new MailMessage(from, recipient.Email) { Subject = campaign.Subject, Body = body, IsBodyHtml = false };
                await client.SendMailAsync(message, ct);
                delivery.Status = "Sent"; delivery.SentAtUtc = DateTime.UtcNow; delivery.LastError = "";
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                delivery.Status = "Failed"; delivery.LastError = "ارسال به این گیرنده ناموفق بود.";
                logger.LogWarning("Campaign {CampaignId} delivery failed for subscriber {SubscriberId}: {Error}", campaignId, recipient.Id, ex.Message);
            }
            await db.SaveChangesAsync(ct);
            processedSinceHeartbeat++;
        }
        campaign.SentCount = await db.EmailCampaignDeliveries.CountAsync(x => x.CampaignId == campaignId && x.Status == "Sent", ct);
        var failed = await db.EmailCampaignDeliveries.CountAsync(x => x.CampaignId == campaignId && x.Status == "Failed", ct);
        campaign.Status = failed == 0 ? "Sent" : campaign.SentCount > 0 ? "PartiallySent" : "Failed";
        campaign.SentAtUtc = DateTime.UtcNow;
        campaign.LastError = failed == 0 ? "" : $"{failed} ایمیل ارسال نشد؛ برای جلوگیری از ارسال تکراری، تلاش مجدد خودکار انجام نمی‌شود.";
        await db.SaveChangesAsync(ct);
    }

    private async Task ProcessSubscriptionRemindersAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<NabzDbContext>();
        var now = DateTime.UtcNow;
        var users = await db.Users.AsNoTracking().Where(x => x.SubscriptionExpiresAtUtc != null && x.SubscriptionExpiresAtUtc <= now.AddDays(7))
            .Select(x => new { x.Id, x.SubscriptionExpiresAtUtc }).Take(500).ToListAsync(ct);
        foreach (var user in users)
        {
            var expiry = user.SubscriptionExpiresAtUtc!.Value;
            var days = (expiry.Date - now.Date).Days;
            var type = days <= 0 ? "Expired" : days <= 1 ? "OneDay" : "SevenDays";
            if (type == "SevenDays" && days > 7) continue;
            var exists = await db.SubscriptionReminderLogs.AnyAsync(x => x.UserId == user.Id && x.SubscriptionExpiresAtUtc == expiry && x.ReminderType == type, ct);
            if (exists) continue;
            db.SubscriptionReminderLogs.Add(new SubscriptionReminderLog { UserId = user.Id, SubscriptionExpiresAtUtc = expiry, ReminderType = type });
            db.MemberNotifications.Add(new MemberNotification
            {
                UserId = user.Id,
                Title = type == "Expired" ? "اشتراک شما به پایان رسیده است" : "یادآوری پایان اشتراک",
                Message = type == "Expired" ? "برای ادامه دسترسی به محتوای ویژه، اشتراک خود را تمدید کنید." : $"اشتراک شما در {Math.Max(1, days)} روز آینده به پایان می‌رسد.",
                Link = "/account"
            });
        }
        if (db.ChangeTracker.HasChanges()) await db.SaveChangesAsync(ct);
    }
}
