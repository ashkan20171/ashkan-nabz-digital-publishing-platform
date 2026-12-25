using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Models;

namespace Nabz.Api.Controllers;

[ApiController, Route("api/polls")]
public sealed class PollsController(NabzDbContext db, IConfiguration configuration) : ControllerBase
{
    private string VisitorHash()
    {
        var visitor = Request.Headers["X-Nabz-Visitor"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(visitor) || visitor.Length > 80) visitor = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous";
        var salt = configuration["Analytics:VisitorSalt"] ?? throw new InvalidOperationException("Analytics:VisitorSalt is required.");
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(salt + ":poll:" + visitor)));
    }

    [HttpGet]
    public async Task<IActionResult> Active()
    {
        var now = DateTime.UtcNow;
        var poll = await db.Polls.AsNoTracking().Include(x => x.Options)
            .Where(x => x.IsActive && (x.EndsAtUtc == null || x.EndsAtUtc > now))
            .OrderByDescending(x => x.CreatedAtUtc).FirstOrDefaultAsync();
        if (poll is null) return Ok(null);
        var votes = await db.PollVotes.Where(x => x.PollId == poll.Id).GroupBy(x => x.PollOptionId)
            .Select(g => new { optionId = g.Key, count = g.Count() }).ToListAsync();
        var mine = await db.PollVotes.Where(x => x.PollId == poll.Id && x.VisitorKeyHash == VisitorHash())
            .Select(x => (int?)x.PollOptionId).FirstOrDefaultAsync();
        var total = votes.Sum(x => x.count);
        return Ok(new { poll.Id, poll.Question, poll.EndsAtUtc, totalVotes = total, myVote = mine,
            options = poll.Options.OrderBy(x => x.SortOrder).Select(o => new { o.Id, o.Text,
                votes = votes.FirstOrDefault(v => v.optionId == o.Id)?.count ?? 0 }) });
    }

    [HttpPost("{pollId:int}/vote"), EnableRateLimiting("poll-vote")]
    public async Task<IActionResult> Vote(int pollId, [FromBody] PollVoteRequest request)
    {
        var now = DateTime.UtcNow;
        var poll = await db.Polls.Include(x => x.Options).FirstOrDefaultAsync(x => x.Id == pollId && x.IsActive && (x.EndsAtUtc == null || x.EndsAtUtc > now));
        if (poll is null) return NotFound(new { message = "این نظرسنجی فعال نیست یا مهلت آن پایان یافته است." });
        if (!poll.Options.Any(x => x.Id == request.OptionId)) return BadRequest(new { message = "گزینه انتخاب‌شده معتبر نیست." });
        var hash = VisitorHash();
        if (await db.PollVotes.AnyAsync(x => x.PollId == pollId && x.VisitorKeyHash == hash))
            return Conflict(new { message = "قبلاً در این نظرسنجی رأی داده‌اید." });
        db.PollVotes.Add(new PollVote { PollId = pollId, PollOptionId = request.OptionId, VisitorKeyHash = hash });
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException)
        {
            if (await db.PollVotes.AnyAsync(x => x.PollId == pollId && x.VisitorKeyHash == hash))
                return Conflict(new { message = "رأی شما قبلاً ثبت شده است." });
            throw;
        }
        return await Active();
    }
}
public sealed class PollVoteRequest { public int OptionId { get; set; } }
