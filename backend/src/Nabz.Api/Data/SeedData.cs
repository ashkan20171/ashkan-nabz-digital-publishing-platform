using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Models;

namespace Nabz.Api.Data;
public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<NabzDbContext>();
        if (!await db.Categories.AnyAsync())
        {
            var names = new[] { "جامعه", "فناوری", "فرهنگ", "زندگی", "محیط‌زیست" };
            foreach (var n in names)
                db.Categories.Add(new Category { Name = n, Slug = Slug(n) });
            await db.SaveChangesAsync();
        }
        if (!await db.Stories.AnyAsync())
        {
            var category = await db.Categories.ToDictionaryAsync(x => x.Name);
            var samples = new[]
            {
                ("calmer-cities","شهرهای آرام‌تر، زندگی‌های پررنگ‌تر؛ آینده از پیاده‌رو می‌گذرد","نگاهی تازه به ایده‌ای قدیمی: وقتی خیابان را به آدم‌ها برمی‌گردانیم، چه چیزی در زندگی روزمره تغییر می‌کند؟","مینا رستگار","/assets/images/hero-city.jpg","جامعه",8,true),
                ("ai-native-language","هوش مصنوعی وقتی به زبان مادری حرف می‌زند","فناوری زمانی فراگیر می‌شود که فاصله‌ی میان انسان و ابزار را کمتر کند.","سارا نیک‌پی","/assets/images/story-tech.jpg","فناوری",5,false),
                ("small-bookshops","کتاب‌فروشی‌های کوچک، پناهگاه‌های بزرگ محله","در محله‌هایی که همه‌چیز با شتاب عوض می‌شود، کتاب‌فروشی کوچک هنوز جایی برای مکث است.","آرش شریفی","/assets/images/story-art.jpg","فرهنگ",6,false),
                ("art-of-less","هنرِ کم‌کردن؛ خانه‌ای برای چیزهای مهم","گاهی بهتر زندگی‌کردن از کنارگذاشتن چیزهایی آغاز می‌شود که دیگر به آن‌ها نیاز نداریم.","نازنین فرهمند","/assets/images/story-work.jpg","زندگی",4,false),
                ("living-coasts","دریا را از نو بشنو؛ روایت ساحل‌هایی که زنده می‌مانند","ساحل زیست‌بومی زنده است که آینده‌ی آن به تصمیم‌های امروز ما وابسته است.","مریم دریایی","/assets/images/story-coast.jpg","محیط‌زیست",7,false)
            };
            foreach (var s in samples)
                db.Stories.Add(new Story { Slug=s.Item1, Title=s.Item2, Excerpt=s.Item3, Content=$"<p>{s.Item3}</p><p>این متن نمونه برای راه‌اندازی اولیه‌ی محیط توسعه است. محتوای تحریریه باید از پنل مدیریت جایگزین شود.</p>", AuthorName=s.Item4, ImageUrl=s.Item5, ImageAlt=s.Item2, CategoryId=category[s.Item6].Id, ReadTimeMinutes=s.Item7, IsFeatured=s.Item8, IsPublished=true, WorkflowStatus="Published", PublishedAtUtc=DateTime.UtcNow });
            await db.SaveChangesAsync();
        }
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach(var role in new[] { "Admin", "Editor", "Author", "Reporter", "Member" })
            if (!await roleManager.RoleExistsAsync(role)) await roleManager.CreateAsync(new IdentityRole(role));
        // Intentionally do not create a hard-coded administrator account.
    }
    private static string Slug(string value) => value switch {
        "جامعه"=>"society","فناوری"=>"technology","فرهنگ"=>"culture","زندگی"=>"life","محیط‌زیست"=>"environment",_=>"category"
    };
}
