using HelpdeskApp.Data;
using HelpdeskApp.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace HelpdeskApp.Controllers.Api;

[ApiController]
[Route("api/auth")]
[IgnoreAntiforgeryToken]
public class AuthApiController : ControllerBase
{
    private readonly UserRepository _users;

    public AuthApiController(UserRepository users) => _users = users;

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginViewModel model)
    {
        var user = await _users.ValidateLoginAsync(model.Email, model.Password);
        if (user is null) return Unauthorized(new { message = "Email atau kata sandi salah." });

        await AccountController.SignInAsync(HttpContext, user);
        return Ok(new { user.Id, user.Name, role = user.RoleName });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return NoContent();
    }
}
