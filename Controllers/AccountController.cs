using System.Security.Claims;
using HelpdeskApp.Data;
using HelpdeskApp.Models;
using HelpdeskApp.Services;
using HelpdeskApp.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpdeskApp.Controllers;

public class AccountController : Controller
{
    private readonly UserRepository _users;

    public AccountController(UserRepository users) => _users = users;

    [HttpGet]
    public async Task<IActionResult> Login()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Dashboard");

        await LoadAdminContactAsync();
        return View(new LoginViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl)
    {
        await LoadAdminContactAsync();
        if (!ModelState.IsValid) return View(model);

        var user = await _users.ValidateLoginAsync(model.Email, model.Password);
        if (user is null)
        {
            ModelState.AddModelError("", "Email atau kata sandi salah, atau akun nonaktif.");
            return View(model);
        }

        await SignInAsync(HttpContext, user);
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction("Index", "Dashboard");
    }

    [HttpPost, Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet, Authorize]
    public async Task<IActionResult> Profile()
    {
        var user = (await _users.FindAsync(User.Id()))!;
        return View(new ProfileViewModel
        {
            Name = user.Name,
            Phone = user.Phone ?? "",
            Division = user.Division,
            Email = user.Email,
            Role = user.RoleName
        });
    }

    [HttpPost, Authorize]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var user = (await _users.FindAsync(User.Id()))!;
        var isAdmin = user.RoleId == RoleNames.AdminId;
        model.Email = user.Email;
        model.Role = user.RoleName;
        if (!isAdmin) model.Division = user.Division;

        if (!ModelState.IsValid) return View(model);

        await _users.UpdateProfileAsync(user.Id, model.Name, model.Phone, model.Division);
        await SignInAsync(HttpContext, (await _users.FindAsync(user.Id))!);

        TempData["Success"] = "Profil berhasil disimpan.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet, Authorize]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost, Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = (await _users.FindAsync(User.Id()))!;
        if (!_users.VerifyPassword(user, model.CurrentPassword))
        {
            ModelState.AddModelError(nameof(model.CurrentPassword), "Kata sandi lama salah.");
            return View(model);
        }

        await _users.SetPasswordAsync(user.Id, model.NewPassword);
        await SignInAsync(HttpContext, (await _users.FindAsync(user.Id))!);

        TempData["Success"] = "Kata sandi berhasil diganti.";
        return RedirectToAction(nameof(Profile));
    }

    public IActionResult AccessDenied() => View();

    // Tombol "Hubungi admin" memakai nomor di profil admin.
    private async Task LoadAdminContactAsync() =>
        ViewData["AdminWhatsApp"] = PhoneNumber.WhatsAppLink(await _users.GetAdminPhoneAsync(),
            "Halo Admin, saya belum punya akun Helpdesk IT.");

    public static Task SignInAsync(HttpContext context, User user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Role, user.RoleName),
            new Claim("stamp", user.SecurityStamp)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return context.SignInAsync(new ClaimsPrincipal(identity));
    }
}
