using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
namespace Nabz.Api.Controllers;
[ApiController,Authorize(Roles="Admin"),Route("api/admin/dashboard")]
public sealed class AdminDashboardController(NabzDbContext db):ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var now=DateTime.UtcNow;
        return Ok(new {
            totalStories=await db.Stories.CountAsync(),
            publishedStories=await db.Stories.CountAsync(x=>x.IsPublished),
            draftStories=await db.Stories.CountAsync(x=>!x.IsPublished),
            categories=await db.Categories.CountAsync(),
            pendingComments=await db.Comments.CountAsync(x=>!x.IsApproved),
            subscribers=await db.NewsletterSubscribers.CountAsync(),
            totalViews=await db.Stories.SumAsync(x=>(long?)x.ViewCount) ?? 0,
            activeSubscriptions=await db.Users.CountAsync(x=>x.SubscriptionExpiresAtUtc>DateTime.UtcNow),
            paidSubscriptionRevenue=await db.MemberSubscriptionOrders.Where(x=>x.Status=="Paid").SumAsync(x=>(decimal?)x.Amount) ?? 0,
            loyaltyPointsIssued=await db.LoyaltyLedgerEntries.SumAsync(x=>(int?)x.Points) ?? 0,
            scheduledStories=await db.Stories.CountAsync(x=>!x.IsPublished&&x.ScheduledAtUtc!=null&&x.ScheduledAtUtc>DateTime.UtcNow),
            recentStories=await db.Stories.AsNoTracking().OrderByDescending(x=>x.CreatedAtUtc).Take(6)
                .Select(x=>new{x.Id,x.Title,x.IsPublished,x.CreatedAtUtc,Category=x.Category!.Name}).ToListAsync(),
            recentComments=await db.Comments.AsNoTracking().Where(x=>!x.IsApproved).OrderByDescending(x=>x.CreatedAtUtc).Take(5)
                .Select(x=>new{x.Id,x.Name,x.Body,x.CreatedAtUtc,StoryTitle=x.Story!.Title}).ToListAsync()
        });
    }
}
