using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Nabz.Api.Contracts;
using Nabz.Api.Models;
using Nabz.Api.Services;

namespace Nabz.Api.Controllers;
[ApiController,Route("api/[controller]")]
public sealed class AuthController(UserManager<ApplicationUser> users,RoleManager<IdentityRole> roles,ITokenService tokens) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var user=new ApplicationUser{UserName=request.Email,Email=request.Email,DisplayName=request.DisplayName};
        var result=await users.CreateAsync(user,request.Password);
        if(!result.Succeeded) return BadRequest(new{errors=result.Errors.Select(x=>x.Description)});
        if (!await roles.RoleExistsAsync("Member")) await roles.CreateAsync(new IdentityRole("Member"));
        await users.AddToRoleAsync(user, "Member");
        return StatusCode(201,new{message="حساب کاربری ایجاد شد. اکنون می‌توانید وارد شوید."});
    }
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var user=await users.FindByEmailAsync(request.Email);
        if(user is null||!await users.CheckPasswordAsync(user,request.Password)) return Unauthorized(new{message="ایمیل یا گذرواژه صحیح نیست."});
        return Ok(new AuthResponse(await tokens.CreateAsync(user),user.Email!,user.DisplayName,(await users.GetRolesAsync(user)).ToArray()));
    }
}
