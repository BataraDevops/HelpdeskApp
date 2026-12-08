using HelpdeskApp.Data;
using HelpdeskApp.Models;
using HelpdeskApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;

namespace HelpdeskApp.Controllers;

// Admin mengelola akun Karyawan dan Teknisi. Akun Admin tidak diubah dari sini.
[Authorize(Roles = RoleNames.Admin)]
public class UsersController : Controller
{
    private readonly UserRepository _users;

    public UsersController(UserRepository users) => _users = users;

    public async Task<IActionResult> Index() => View(await _users.GetAllAsync());

    [HttpGet]
    public IActionResult Create() => View("Form", new UserFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(UserFormViewModel model)
    {
        model.Id = 0;
        if (string.IsNullOrWhiteSpace(model.Password))
            ModelState.AddModelError(nameof(model.Password), "Kata sandi wajib diisi.");
        await ValidateAsync(model);
        if (!ModelState.IsValid) return View("Form", model);

        try
        {
            await _users.CreateAsync(model.Name, model.Email, model.Password!, model.RoleId!.Value,
                model.Phone, model.Division);
        }
        catch (MySqlException exception) when (exception.ErrorCode == MySqlErrorCode.DuplicateKeyEntry)
        {
            ModelState.AddModelError(nameof(model.Email), "Email sudah dipakai.");
            return View("Form", model);
        }

        TempData["Success"] = "Akun berhasil dibuat.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var user = await FindEditableAsync(id);
        if (user is null) return NotFound();

        return View("Form", new UserFormViewModel
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email,
            Phone = user.Phone ?? "",
            Division = user.Division ?? "",
            RoleId = user.RoleId,
            IsActive = user.IsActive
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, UserFormViewModel model)
    {
        var user = await FindEditableAsync(id);
        if (user is null) return NotFound();

        model.Id = id;
        await ValidateAsync(model);

        if (model.RoleId != user.RoleId && await _users.HasTicketDataAsync(id))
            ModelState.AddModelError(nameof(model.RoleId), "Peran tidak bisa diubah karena akun sudah punya riwayat tiket.");
        if (!model.IsActive && user.ActiveTickets > 0)
            ModelState.AddModelError(nameof(model.IsActive),
                $"Teknisi masih memegang {user.ActiveTickets} tiket. Pindahkan dulu ke teknisi lain.");

        if (!ModelState.IsValid) return View("Form", model);

        user.Name = model.Name;
        user.Email = model.Email;
        user.Phone = model.Phone;
        user.Division = model.Division;
        user.RoleId = model.RoleId!.Value;
        user.IsActive = model.IsActive;
        await _users.UpdateAsync(user);

        if (!string.IsNullOrWhiteSpace(model.Password))
            await _users.SetPasswordAsync(id, model.Password);

        TempData["Success"] = "Akun berhasil diperbarui.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await FindEditableAsync(id);
        if (user is null) return NotFound();

        if (await _users.HasTicketDataAsync(id))
        {
            TempData["Error"] = $"{user.Name} punya riwayat tiket sehingga tidak bisa dihapus. Nonaktifkan lewat menu Edit.";
        }
        else
        {
            await _users.DeleteAsync(id);
            TempData["Success"] = $"Akun {user.Name} dihapus.";
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task<User?> FindEditableAsync(int id)
    {
        var user = await _users.FindAsync(id);
        return user is null || user.RoleId == RoleNames.AdminId ? null : user;
    }

    private async Task ValidateAsync(UserFormViewModel model)
    {
        if (model.RoleId is not (RoleNames.TeknisiId or RoleNames.KaryawanId))
            ModelState.AddModelError(nameof(model.RoleId), "Pilih Teknisi atau Karyawan.");

        if (!string.IsNullOrWhiteSpace(model.Email))
        {
            var existing = await _users.FindByEmailAsync(model.Email);
            if (existing is not null && existing.Id != model.Id)
                ModelState.AddModelError(nameof(model.Email), "Email sudah dipakai.");
        }
    }
}
