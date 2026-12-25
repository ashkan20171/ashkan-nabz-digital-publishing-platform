using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Data;

namespace Nabz.Api.Controllers;
[ApiController, Authorize(Roles="Admin,Editor,Author,Reporter"), Route("api/admin/media")]
public sealed class MediaController(IWebHostEnvironment environment, NabzDbContext db) : ControllerBase
{
    private static readonly HashSet<string> Allowed = [".jpg", ".jpeg", ".png", ".webp"];
    [HttpGet, Authorize(Roles="Admin,Editor")]
    public IActionResult List()
    {
        var folder = Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), "uploads");
        if (!Directory.Exists(folder)) return Ok(Array.Empty<object>());
        var files = Directory.EnumerateFiles(folder).Select(path => new FileInfo(path))
            .Where(x => Allowed.Contains(x.Extension.ToLowerInvariant()))
            .OrderByDescending(x => x.CreationTimeUtc).Take(500)
            .Select(x => new { fileName = x.Name, url = $"/uploads/{x.Name}", size = x.Length, createdAtUtc = x.CreationTimeUtc });
        return Ok(files);
    }
    [HttpDelete("{fileName}"), Authorize(Roles="Admin,Editor")]
    public async Task<IActionResult> Delete(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) || fileName != Path.GetFileName(fileName)) return BadRequest();
        var ext = Path.GetExtension(fileName).ToLowerInvariant(); if (!Allowed.Contains(ext)) return BadRequest();
        var folder = Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), "uploads");
        var path = Path.Combine(folder, fileName); if (!System.IO.File.Exists(path)) return NotFound();
        var url = $"/uploads/{fileName}";
        if (await db.Stories.AnyAsync(x => x.ImageUrl == url || x.SocialImageUrl == url) || await db.Advertisements.AnyAsync(x => x.ImageUrl == url) || await db.Users.AnyAsync(x => x.AvatarUrl == url))
            return Conflict(new { message = "این تصویر در محتوای منتشرشده یا پروفایل‌ها استفاده شده و قابل حذف نیست." });
        System.IO.File.Delete(path); return NoContent();
    }
    [HttpPost("upload"), RequestSizeLimit(5_500_000)]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        if(file is null || file.Length==0)return BadRequest(new{message="فایلی انتخاب نشده است."});
        if(file.Length>5*1024*1024)return BadRequest(new{message="حداکثر حجم مجاز ۵ مگابایت است."});
        var ext=Path.GetExtension(file.FileName).ToLowerInvariant();
        if(!Allowed.Contains(ext) || !new[]{"image/jpeg","image/png","image/webp"}.Contains(file.ContentType,StringComparer.OrdinalIgnoreCase))return BadRequest(new{message="فقط تصاویر JPG، PNG و WebP مجاز هستند."});
        await using(var input=file.OpenReadStream()){
            var header=new byte[12];var read=await input.ReadAsync(header);var valid=ext switch{
                ".png"=>read>=8&&header[0]==0x89&&header[1]==0x50&&header[2]==0x4E&&header[3]==0x47,
                ".jpg" or ".jpeg"=>read>=3&&header[0]==0xFF&&header[1]==0xD8&&header[2]==0xFF,
                ".webp"=>read>=12&&System.Text.Encoding.ASCII.GetString(header,0,4)=="RIFF"&&System.Text.Encoding.ASCII.GetString(header,8,4)=="WEBP",
                _=>false};if(!valid)return BadRequest(new{message="محتوای فایل با فرمت تصویر اعلام‌شده مطابقت ندارد."});
        }
        var folder=Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath,"wwwroot"),"uploads");Directory.CreateDirectory(folder);
        var name=$"{Guid.NewGuid():N}{ext}";var path=Path.Combine(folder,name);
        await using(var stream=System.IO.File.Create(path))await file.CopyToAsync(stream);
        return Ok(new{url=$"/uploads/{name}",fileName=name,size=file.Length});
    }
}
