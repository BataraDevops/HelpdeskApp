using HelpdeskApp.Data;
using HelpdeskApp.Models;
using HelpdeskApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpdeskApp.Controllers.Api;

[ApiController]
[Route("api/categories")]
[Authorize]
[IgnoreAntiforgeryToken]
public class CategoriesApiController : ControllerBase
{
    private readonly CategoryRepository _categories;

    public CategoriesApiController(CategoryRepository categories) => _categories = categories;

    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await _categories.GetAllAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var category = await _categories.FindAsync(id);
        return category is null ? NotFound() : Ok(category);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Create([FromBody] CategoryFormViewModel request)
    {
        if (await _categories.NameExistsAsync(request.Name))
            return Conflict(new { message = "Nama kategori sudah ada." });

        var id = await _categories.CreateAsync(request.Name, request.Description);
        return CreatedAtAction(nameof(Get), new { id }, await _categories.FindAsync(id));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Update(int id, [FromBody] CategoryFormViewModel request)
    {
        if (await _categories.FindAsync(id) is null) return NotFound();
        if (await _categories.NameExistsAsync(request.Name, id))
            return Conflict(new { message = "Nama kategori sudah ada." });

        await _categories.UpdateAsync(id, request.Name, request.Description);
        return Ok(await _categories.FindAsync(id));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _categories.FindAsync(id);
        if (category is null) return NotFound();
        if (category.TicketCount > 0)
            return Conflict(new { message = "Kategori masih dipakai tiket." });

        await _categories.DeleteAsync(id);
        return NoContent();
    }
}
