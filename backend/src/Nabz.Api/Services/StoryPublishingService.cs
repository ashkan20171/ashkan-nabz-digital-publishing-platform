using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Models;

namespace Nabz.Api.Services;
public sealed class StoryPublishingService(IServiceScopeFactory scopeFactory, ILogger<StoryPublishingService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer=new PeriodicTimer(TimeSpan.FromSeconds(30));
        while(!stoppingToken.IsCancellationRequested){
            try{using var scope=scopeFactory.CreateScope();var db=scope.ServiceProvider.GetRequiredService<NabzDbContext>();var due=await db.Stories.Where(x=>!x.IsPublished&&x.ScheduledAtUtc!=null&&x.ScheduledAtUtc<=DateTime.UtcNow).ToListAsync(stoppingToken);foreach(var s in due){
                    s.IsPublished=true;s.PublishedAtUtc=DateTime.UtcNow;s.UpdatedAtUtc=DateTime.UtcNow;s.WorkflowStatus="Published";
                    var recipients = await db.MemberCategoryFollows.Where(x=>x.CategoryId==s.CategoryId).Select(x=>x.UserId)
                        .Union(db.MemberAuthorFollows.Where(x=>s.AuthorUserId!=null&&x.AuthorUserId==s.AuthorUserId).Select(x=>x.UserId)).Distinct().ToListAsync(stoppingToken);
                    db.MemberNotifications.AddRange(recipients.Select(userId=>new MemberNotification{UserId=userId,Title="روایت تازه در نبض",Message=$"مقاله «{s.Title}» در یکی از علایق دنبال‌شده‌ی شما منتشر شد.",Link=$"/article/{s.Slug}",CreatedAtUtc=DateTime.UtcNow}));
                }if(due.Count>0)await db.SaveChangesAsync(stoppingToken);}
            catch(Exception ex){logger.LogError(ex,"Scheduled publishing cycle failed.");}
            try{await timer.WaitForNextTickAsync(stoppingToken);}catch(OperationCanceledException){break;}
        }
    }
}
