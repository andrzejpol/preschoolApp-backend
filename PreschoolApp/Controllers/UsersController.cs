using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PreschoolApp.Requests;
using PreschoolApp.Services.Interfaces;

namespace PreschoolApp.Controllers;

[ApiController]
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
}
