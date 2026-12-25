using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nabz.Api.Models;

namespace Nabz.Api.Controllers;
[ApiController, Authorize(Roles="Admin"), Route("api/admin/users")]
public sealed class AdminUsersController(UserManager<ApplicationUser> users) : ControllerBase
{
    private static readonly string[] AllowedRoles = ["Admin", "Editor", "Author", "Reporter"];
    [HttpGet]
    public async Task<IActionResult> Get() { var result=new List<object>(); foreach(var u in await users.Users.OrderBy(x=>x.Email).ToListAsync()) result.Add(new {u.Id,u.Email,u.DisplayName,Roles=await users.GetRolesAsync(u),u.CreatedAtUtc}); return Ok(result); }
    [HttpPut("{id}/roles")]
    public async Task<IActionResult> SetRoles(string id,[FromBody] SetRolesRequest request)
    {
        var user=await users.FindByIdAsync(id); if(user is null)return NotFound();
        var desired=(request.Roles ?? []).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if(desired.Any(x=>!AllowedRoles.Contains(x,StringComparer.OrdinalIgnoreCase)))return BadRequest(new{message="نقش انتخاب‌شده معتبر نیست."});
        var current=await users.GetRolesAsync(user);
        if(current.Contains("Admin") && !desired.Contains("Admin",StringComparer.OrdinalIgnoreCase)) { var admins=await users.GetUsersInRoleAsync("Admin"); if(admins.Count<=1)return Conflict(new{message="حداقل یک مدیر باید در سامانه باقی بماند."}); }
        var addRoles=desired.Except(current,StringComparer.OrdinalIgnoreCase).ToArray();
        var removeRoles=current.Except(desired,StringComparer.OrdinalIgnoreCase).ToArray();
        if(addRoles.Length>0){var add=await users.AddToRolesAsync(user,addRoles);if(!add.Succeeded)return BadRequest(new{errors=add.Errors.Select(x=>x.Description)});}
        if(removeRoles.Length>0){var remove=await users.RemoveFromRolesAsync(user,removeRoles);if(!remove.Succeeded)return BadRequest(new{errors=remove.Errors.Select(x=>x.Description)});}
        return NoContent();
    }
}
public sealed class SetRolesRequest { public string[] Roles { get; set; } = []; }
