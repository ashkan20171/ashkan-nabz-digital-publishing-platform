using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Models;

namespace Nabz.Api.Controllers;

[ApiController, Authorize(Roles = "Admin,Editor"), Route("api/admin/polls")]
public sealed class AdminPollsController(NabzDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List() => Ok(await db.Polls.AsNoTracking().Include(x => x.Options)
        .OrderByDescending(x => x.CreatedAtUtc).Select(x => new { x.Id, x.Question, x.IsActive, x.CreatedAtUtc, x.EndsAtUtc,
            totalVotes = db.PollVotes.Count(v => v.PollId == x.Id), options = x.Options.OrderBy(o => o.SortOrder).Select(o => new { o.Id, o.Text }) }).ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SavePollRequest request)
    {
        var validation = Validate(request); if (validation is not null) return BadRequest(new { message = validation });
        var poll = new Poll { Question = request.Question.Trim(), IsActive = request.IsActive, EndsAtUtc = request.EndsAtUtc,
            Options = request.Options.Select((text, index) => new PollOption { Text = text.Trim(), SortOrder = index }).ToList() };
        if (poll.IsActive)
        {
            var activePolls = await db.Polls.Where(x => x.IsActive).ToListAsync();
            foreach (var active in activePolls) active.IsActive = false;
        }
        db.Polls.Add(poll); await db.SaveChangesAsync(); return Created($"/api/admin/polls/{poll.Id}", new { poll.Id });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] SavePollRequest request)
    {
        var validation = Validate(request); if (validation is not null) return BadRequest(new { message = validation });
        var poll = await db.Polls.Include(x => x.Options).FirstOrDefaultAsync(x => x.Id == id); if (poll is null) return NotFound();
        if (await db.PollVotes.AnyAsync(x => x.PollId == id) && !poll.Options.Select(x => x.Text).SequenceEqual(request.Options.Select(x => x.Trim())))
            return Conflict(new { message = "پس از ثبت رأی، گزینه‌ها قابل تغییر نیستند؛ برای گزینه‌های جدید نظرسنجی تازه بسازید." });
        if (request.IsActive)
        {
            var otherActive = await db.Polls.Where(x => x.IsActive && x.Id != id).ToListAsync();
            foreach (var active in otherActive) active.IsActive = false;
        }
        poll.Question = request.Question.Trim(); poll.IsActive = request.IsActive; poll.EndsAtUtc = request.EndsAtUtc;
        if (!await db.PollVotes.AnyAsync(x => x.PollId == id)) { db.PollOptions.RemoveRange(poll.Options); poll.Options = request.Options.Select((text, index) => new PollOption { Text = text.Trim(), SortOrder = index }).ToList(); }
        await db.SaveChangesAsync(); return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var poll = await db.Polls.Include(x => x.Options).FirstOrDefaultAsync(x => x.Id == id); if (poll is null) return NotFound();
        db.PollVotes.RemoveRange(db.PollVotes.Where(x => x.PollId == id)); db.Polls.Remove(poll); await db.SaveChangesAsync(); return NoContent();
    }

    [HttpGet("{id:int}/results")]
    public async Task<IActionResult> Results(int id)
    {
        var poll = await db.Polls.AsNoTracking().Include(x => x.Options).FirstOrDefaultAsync(x => x.Id == id); if (poll is null) return NotFound();
        var results = await db.PollVotes.Where(x => x.PollId == id).GroupBy(x => x.PollOptionId)
            .Select(g => new { optionId = g.Key, votes = g.Count() }).ToListAsync();
        var total = results.Sum(x => x.votes);
        return Ok(new { poll.Id, poll.Question, totalVotes = total, options = poll.Options.OrderBy(x => x.SortOrder)
            .Select(o => new { o.Id, o.Text, votes = results.FirstOrDefault(r => r.optionId == o.Id)?.votes ?? 0,
                percentage = total == 0 ? 0 : Math.Round(100d * (results.FirstOrDefault(r => r.optionId == o.Id)?.votes ?? 0) / total, 1) }) });
    }

    internal static string? Validate(SavePollRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Question) || request.Question.Trim().Length > 240) return "متن پرسش الزامی و حداکثر ۲۴۰ کاراکتر است.";
        if (request.Options is null || request.Options.Count is < 2 or > 10) return "هر نظرسنجی باید بین ۲ تا ۱۰ گزینه داشته باشد.";
        if (request.Options.Any(x => string.IsNullOrWhiteSpace(x) || x.Trim().Length > 180)) return "متن هر گزینه الزامی و حداکثر ۱۸۰ کاراکتر است.";
        if (request.Options.Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != request.Options.Count) return "گزینه‌های تکراری مجاز نیستند.";
        if (request.EndsAtUtc.HasValue && request.EndsAtUtc.Value <= DateTime.UtcNow) return "زمان پایان باید در آینده باشد.";
        return null;
    }
}
public sealed class SavePollRequest
{
    public string Question { get; set; } = "";
    public List<string> Options { get; set; } = [];
    public bool IsActive { get; set; }
    public DateTime? EndsAtUtc { get; set; }
}
