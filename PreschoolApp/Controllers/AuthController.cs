using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PreschoolApp.DTO;
using PreschoolApp.Models;
using PreschoolApp.Requests;
using PreschoolApp.Services.Interfaces;

namespace PreschoolApp.Controllers
{
    [ApiController]
    [Route("/api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IUserService _userService;
        
        public AuthController(IAuthService authService, IUserService userService)
        {
            _authService = authService;
            _userService = userService;
        }
        
        [AllowAnonymous]
        [HttpPost]
        [ProducesResponseType(typeof(LoginDTO), 200)]
        [ProducesResponseType(401)]
        public async Task<ActionResult<LoginDTO>> Login([FromBody] LoginRequest loginRequest)
        {
            User? user = await _userService.GetUserAsync(loginRequest.Email);
            string? token = user is null
                ? null
                : await _authService.GenerateTokenAsync(user, loginRequest.Password);

            // The same answer in both cases, so it does not reveal which emails have an account.
            if (token is null)
            {
                return Unauthorized(new { message = "Invalid email or password" });
            }

            return new LoginDTO
            {
                Token = token
            };

        }
    }
}

