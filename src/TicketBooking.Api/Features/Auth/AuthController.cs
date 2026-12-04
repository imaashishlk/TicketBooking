using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TicketBooking.Api.Features.Auth.Contracts;
using TicketBooking.Api.Features.Users;
using Microsoft.AspNetCore.Authorization;

namespace TicketBooking.Api.Features.Auth
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController(UserManager<User> userManager, SignInManager<User> signInManager, JwtTokenService jwtTokenService) : ControllerBase
    {
        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterRequest request)
        {
            var user = new User
            {
                Name = request.Name,
                Email = request.Email,
                UserName = request.Email
            };

            var result = await userManager.CreateAsync(
                user, request.Password);

            if (!result.Succeeded)
            {
                return BadRequest(result.Errors.Select(e => new
                {
                    e.Code,
                    e.Description
                }));
            }

            var response = new RegisterResponse(
                user.Id,
                user.Name,
                user.Email!
            );

            // Defaulting role to Customer; AppRoles.Customer
            var roleResult = await userManager.AddToRoleAsync(user, AppRoles.Customer);

            if(!roleResult.Succeeded)
            {
                return BadRequest(roleResult.Errors.Select(e => new
                {
                    e.Code,
                    e.Description
                }));
            } 

            return StatusCode(StatusCodes.Status201Created, response);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest request)
        {
            var user = await userManager.FindByEmailAsync(request.Email);

            if (user is null) return Unauthorized("Invalid email or password.");

            var passwordValid = await userManager.CheckPasswordAsync(user, request.Password);

            // Password check with lockout
            var result = await signInManager.CheckPasswordSignInAsync(
                user,
                request.Password,
                lockoutOnFailure: true);

            if (!result.Succeeded) return Unauthorized("Invalid email or password.");

            var roles = await userManager.GetRolesAsync(user);

            var token = jwtTokenService.GenerateToken(user, roles);

            return Ok(new
            {
                AccessToken = token,
                TokenType = "Bearer",
                ExpiresIn = 900, // 15 minutes in seconds
            });
        }

        [Authorize]
        [HttpGet("test")]
        public IActionResult Test()
        {
            return Ok(
                new
                {
                    Message = "You are authenticated",
                    IsAuthenticated = User.Identity?.IsAuthenticated
                });
        }
    }
}
