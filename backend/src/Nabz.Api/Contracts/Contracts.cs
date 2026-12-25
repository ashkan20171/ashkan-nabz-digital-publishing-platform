using System.ComponentModel.DataAnnotations;

namespace Nabz.Api.Contracts;
public sealed record StoryDto(int Id,string Slug,string Title,string Excerpt,string Content,string Category,string Author,string Date,int ReadTime,string Image,string ImageAlt,bool Featured,string[] Tags,string MetaTitle,string MetaDescription,string CanonicalUrl,string SocialImageUrl,bool RobotsNoIndex,long Views,string[]? Contributors=null,string? AuthorId=null,bool IsPremiumOnly=false,bool IsLocked=false);
public sealed class StoryUpsertRequest
{
    [Required,MaxLength(180)] public string Slug { get; set; } = "";
    [Required,MaxLength(240)] public string Title { get; set; } = "";
    [Required,MaxLength(500)] public string Excerpt { get; set; } = "";
    [Required] public string Content { get; set; } = "";
    [Required,MaxLength(80)] public string Category { get; set; } = "";
    [Required,MaxLength(120)] public string Author { get; set; } = "";
    [MaxLength(300)] public string Image { get; set; } = "";
    [MaxLength(300)] public string ImageAlt { get; set; } = "";
    [Range(1,90)] public int ReadTime { get; set; } = 5;
    public bool Featured { get; set; }
    public bool Published { get; set; }
    public DateTime? ScheduledAtUtc { get; set; }
    [MaxLength(70)] public string MetaTitle { get; set; } = "";
    [MaxLength(320)] public string MetaDescription { get; set; } = "";
    [MaxLength(500)] public string CanonicalUrl { get; set; } = "";
    [MaxLength(500)] public string SocialImageUrl { get; set; } = "";
    public bool RobotsNoIndex { get; set; }
    public bool IsPremiumOnly { get; set; }
    public string[] Tags { get; set; } = [];
}
public sealed class RegisterRequest
{
    [Required,EmailAddress] public string Email { get; set; } = "";
    [Required,MinLength(10)] public string Password { get; set; } = "";
    [Required,MaxLength(120)] public string DisplayName { get; set; } = "";
}
public sealed class LoginRequest
{
    [Required,EmailAddress] public string Email { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}
public sealed record AuthResponse(string AccessToken,string Email,string DisplayName,string[] Roles);
public sealed class NewsletterRequest { [Required,EmailAddress] public string Email { get; set; } = ""; }
public sealed class CommentRequest
{
    [Required,MaxLength(100)] public string Name { get; set; } = "";
    [Required,EmailAddress] public string Email { get; set; } = "";
    [Required,MinLength(3),MaxLength(2000)] public string Body { get; set; } = "";
}
