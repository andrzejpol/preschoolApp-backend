using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PreschoolApp.DTO;
using PreschoolApp.Models;
using PreschoolApp.Requests;
using PreschoolApp.Services.Interfaces;
using PreschoolApp.Tools;

namespace PreschoolApp.Controllers;

[ApiController]
[Authorize(Roles = Roles.Admin)]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    
    public UsersController(IUserService userService)
    {
        _userService = userService;
    }
    
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult> RegisterUser([FromBody] RegisterUserRequest registerUserRequest)
    {
        await _userService.RegisterUserAsync(registerUserRequest);
        return Ok();
    }

    [HttpGet]
    public async Task<IActionResult> GetAllUsers()
    {
        var users = await _userService.GetUsersAsync();
        return Ok(users.Select(UserResponse.From));
    }

    [HttpPut("{id}/role")]
    public async Task<IActionResult> UpdateRole(int id, [FromBody] UpdateRoleRequest request)
    {
        // Otherwise the last admin could lock everyone out of this page.
        if (id == User.GetUserId())
        {
            return BadRequest(new { message = "You cannot change your own role." });
        }

        return await _userService.UpdateRoleAsync(id, request.Role!.Value) switch
        {
            UpdateRoleResult.UserNotFound => NotFound(),
            UpdateRoleResult.HasChildren => Conflict(new { message = "A parent with children cannot get another role." }),
            _ => NoContent()
        };
    }
}
