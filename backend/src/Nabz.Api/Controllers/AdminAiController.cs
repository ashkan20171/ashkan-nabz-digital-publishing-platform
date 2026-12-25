using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;
using Nabz.Api.Services;

namespace Nabz.Api.Controllers;

[ApiController, Authorize(Roles = "Admin,Editor"), EnableRateLimiting("ai-assist"), Route("api/admin/ai")]
public sealed class AdminAiController(NabzDbContext db, IAiContentService ai, IConfiguration configuration) : ControllerBase
{
    [HttpPost("reindex")]
    public async Task<IActionResult> Reindex(CancellationToken ct)
    {
        var embeddingModel = configuration["AI:EmbeddingModel"] ?? "text-embedding-3-small";
        var stories = await db.Stories.AsNoTracking()
            .Where(x => x.IsPublished && x.PublishedAtUtc <= DateTime.UtcNow &&
                !db.StoryEmbeddings.Any(e => e.StoryId == x.Id && e.Model == embeddingModel && e.IndexedAtUtc >= x.UpdatedAtUtc))
            .OrderByDescending(x => x.UpdatedAtUtc).Take(10)
            .Select(x => new { x.Id, x.Title, x.Excerpt, x.Content }).ToListAsync(ct);
        if (stories.Count == 0) return Ok(new { indexed = 0, message = "مقاله منتشرشده‌ای برای نمایه‌سازی وجود ندارد." });
        var indexed = 0;
        foreach (var story in stories)
        {
            var plain = System.Text.RegularExpressions.Regex.Replace(story.Content ?? "", "<[^>]+>", " ");
            var source = $"عنوان: {story.Title}\nخلاصه: {story.Excerpt}\nمتن: {plain}";
            var vector = await ai.CreateEmbeddingAsync(source, ct);
            if (vector is null) continue;
            var entity = await db.StoryEmbeddings.SingleOrDefaultAsync(x => x.StoryId == story.Id, ct);
            if (entity is null) db.StoryEmbeddings.Add(new Nabz.Api.Models.StoryEmbedding { StoryId = story.Id, VectorJson = System.Text.Json.JsonSerializer.Serialize(vector), Model = embeddingModel, IndexedAtUtc = DateTime.UtcNow });
            else { entity.VectorJson = System.Text.Json.JsonSerializer.Serialize(vector); entity.Model = embeddingModel; entity.IndexedAtUtc = DateTime.UtcNow; }
            indexed++;
        }
        await db.SaveChangesAsync(ct);
        return Ok(new { indexed, batchSize = stories.Count, hasMore = stories.Count == 10, message = $"{indexed} مقاله در این نوبت نمایه‌سازی شد. {(stories.Count == 10 ? "برای ادامه دوباره دکمه نمایه‌سازی را بزنید." : "نمایه‌سازی مقالات منتشرشده تکمیل شد.")} " });
    }

    [HttpPost("stories/{id:int}/summary")]
    public async Task<IActionResult> Summarize(int id, CancellationToken ct)
    {
        var story = await db.Stories.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (story is null) return NotFound();
        if (string.IsNullOrWhiteSpace(story.Content)) return BadRequest(new { message = "متن مقاله خالی است." });
        var result = await ai.GenerateAsync("شما دستیار تحریریه فارسی هستید. فقط بر اساس متن ارائه‌شده، خلاصه‌ای دقیق و بی‌طرف در ۳ تا ۵ جمله بنویس. هیچ واقعیت جدیدی اضافه نکن.", $"عنوان: {story.Title}\n\nمتن مقاله:\n{story.Content[..Math.Min(story.Content.Length, 18000)]}", ct);
        return result is null ? StatusCode(503, new { message = "سرویس هوش مصنوعی پیکربندی نشده یا در دسترس نیست." }) : Ok(new { summary = result });
    }
}
