using Authentication.API.DTOs;
using Authentication.API.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedLibrary.Responses;
using System.Security.Claims;

namespace Authentication.API.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthController(IUserRepository userRepo) : ControllerBase
    {
        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<ActionResult<Response>> Register([FromBody] RegisterUserDTO dto, CancellationToken cancellationToken)
        {
            var response = await userRepo.RegisterAsync(dto, cancellationToken);
            if (response.Status != "Success")
                return Conflict(response);

            return StatusCode(StatusCodes.Status201Created, response);
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult<AuthTokenDTO>> Login([FromBody] LoginDTO dto, CancellationToken cancellationToken)
        {
            var result = await userRepo.LoginAsync(dto, cancellationToken);
            if (result is null)
                return Unauthorized(new Response("Error", "Invalid email or password"));

            return Ok(result);
        }

        [HttpGet("{id:int}")]
        [Authorize]
        public async Task<ActionResult<UserProfileDTO>> GetUser(int id, CancellationToken cancellationToken)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!User.IsInRole("Admin") && (!int.TryParse(userIdClaim, out var callerId) || callerId != id))
                return Forbid();

            var user = await userRepo.GetUserAsync(id, cancellationToken);
            if (user is null)
                return NotFound(new Response("Error", $"User {id} not found"));

            return Ok(user);
        }
    }
}
