using HelpdeskApp.Data;
using HelpdeskApp.Models;
using HelpdeskApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpdeskApp.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class CategoriesController : Controller
{
    private readonly CategoryRepository _categories;

    public CategoriesController(CategoryRepository categories) => _categories = categories;

    public async Task<IActionResult> Index() => View(await _categories.GetAllAsync());

    [HttpGet]
    public IActionResult Create() => View("Form", new CategoryFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(CategoryFormViewModel model)
    {
        model.Id = 0;
        if (ModelState.IsValid && await _categories.NameExistsAsync(model.Name))
            ModelState.AddModelError(nameof(model.Name), "Nama kategori sudah ada.");
        if (!ModelState.IsValid) return View("Form", model);

        await _categories.CreateAsync(model.Name, model.Description);
        TempData["Success"] = "Kategori ditambahkan.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _categories.FindAsync(id);
        if (category is null) return NotFound();

        return View("Form", new CategoryFormViewModel
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model)
    {
        if (await _categories.FindAsync(id) is null) return NotFound();

        model.Id = id;
        if (ModelState.IsValid && await _categories.NameExistsAsync(model.Name, id))
            ModelState.AddModelError(nameof(model.Name), "Nama kategori sudah ada.");
        if (!ModelState.IsValid) return View("Form", model);

        await _categories.UpdateAsync(id, model.Name, model.Description);
        TempData["Success"] = "Kategori diperbarui.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _categories.FindAsync(id);
        if (category is null) return NotFound();

        if (category.TicketCount > 0)
        {
            TempData["Error"] = $"Kategori {category.Name} dipakai {category.TicketCount} tiket sehingga tidak bisa dihapus.";
        }
        else
        {
            await _categories.DeleteAsync(id);
            TempData["Success"] = $"Kategori {category.Name} dihapus.";
        }
        return RedirectToAction(nameof(Index));
    }
}
