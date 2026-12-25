using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Nabz.Api.Models;

namespace Nabz.Api.Services;
public interface ITokenService { Task<string> CreateAsync(ApplicationUser user); }
public sealed class TokenService(IConfiguration config, UserManager<ApplicationUser> users) : ITokenService
{
    public async Task<string> CreateAsync(ApplicationUser user)
    {
        var section=config.GetSection("Jwt");
        var claims=new List<Claim>{new(JwtRegisteredClaimNames.Sub,user.Id),new(JwtRegisteredClaimNames.Email,user.Email ?? ""),new(ClaimTypes.Name,user.DisplayName),new(JwtRegisteredClaimNames.Jti,Guid.NewGuid().ToString())};
        claims.AddRange((await users.GetRolesAsync(user)).Select(r=>new Claim(ClaimTypes.Role,r)));
        var key=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(section["Key"]!));
        var token=new JwtSecurityToken(section["Issuer"],section["Audience"],claims,DateTime.UtcNow,DateTime.UtcNow.AddMinutes(45),new SigningCredentials(key,SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
