using HelpdeskApp.Data;
using HelpdeskApp.Models;
using HelpdeskApp.Services;
using HelpdeskApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpdeskApp.Controllers;

[Authorize]
public class TicketsController : Controller
{
    private readonly TicketService _service;
    private readonly TicketRepository _tickets;
    private readonly CategoryRepository _categories;
    private readonly UserRepository _users;
    private readonly PhotoStorage _photos;

    public TicketsController(TicketService service, TicketRepository tickets,
        CategoryRepository categories, UserRepository users, PhotoStorage photos)
    {
        _service = service;
        _tickets = tickets;
        _categories = categories;
        _users = users;
        _photos = photos;
    }

    public async Task<IActionResult> Index([FromQuery] TicketFilter filter) => View(new TicketListViewModel
    {
        Filter = filter,
        Tickets = await _tickets.SearchAsync(User.Role(), User.Id(), filter),
        Categories = await _categories.GetAllAsync()
    });

    public async Task<IActionResult> Detail(int id)
    {
        var ticket = await _service.GetForUserAsync(id, User);
        if (ticket is null) return NotFound();

        return View(new TicketDetailViewModel
        {
            Ticket = ticket,
            History = await _tickets.GetHistoryAsync(id),
            Technicians = User.IsInRole(RoleNames.Admin) ? await _users.GetActiveTechniciansAsync() : new()
        });
    }

    public async Task<IActionResult> Photo(int id, string type)
    {
        var ticket = await _service.GetForUserAsync(id, User);
        var photo = _photos.Find(type == "resolution" ? ticket?.ResolutionPhoto : ticket?.ProblemPhoto);
        return photo is null ? NotFound() : PhysicalFile(photo.Value.Path, photo.Value.ContentType);
    }

    // ---- Karyawan ----

    [HttpGet, Authorize(Roles = RoleNames.Karyawan)]
    public async Task<IActionResult> Create() =>
        View(new TicketFormViewModel { Categories = await _categories.GetAllAsync() });

    [HttpPost, Authorize(Roles = RoleNames.Karyawan)]
    public async Task<IActionResult> Create(TicketFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var result = await _service.CreateAsync(User.Id(), model.Title, model.Description,
                model.Location, model.CategoryId!.Value, model.Priority, model.Photo);

            if (result.Success)
            {
                TempData["Success"] = result.Message;
                return RedirectToAction(nameof(Detail), new { id = result.Id });
            }
            ModelState.AddModelError("", result.Message);
        }

        model.Categories = await _categories.GetAllAsync();
        return View(model);
    }

    [HttpPost, Authorize(Roles = RoleNames.Karyawan)]
    public Task<IActionResult> Confirm(int id) =>
        ActAsync(id, ticket => _service.ConfirmAsync(ticket, User.Id()));

    [HttpPost, Authorize(Roles = RoleNames.Karyawan)]
    public Task<IActionResult> Reopen(int id, string? reason) =>
        ActAsync(id, ticket => _service.ReopenAsync(ticket, User.Id(), reason));

    // ---- Teknisi ----

    [HttpPost, Authorize(Roles = RoleNames.Teknisi)]
    public Task<IActionResult> Start(int id) =>
        ActAsync(id, ticket => _service.StartAsync(ticket, User.Id()));

    [HttpPost, Authorize(Roles = RoleNames.Teknisi)]
    public Task<IActionResult> Resolve(int id, string? note, IFormFile? photo) =>
        ActAsync(id, ticket => _service.ResolveAsync(ticket, User.Id(), note, photo));

    // ---- Admin ----

    [HttpPost, Authorize(Roles = RoleNames.Admin)]
    public Task<IActionResult> Assign(int id, int technicianId) =>
        ActAsync(id, ticket => _service.AssignAsync(ticket, User.Id(), technicianId));

    [HttpGet, Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var ticket = await _tickets.FindAsync(id);
        if (ticket is null) return NotFound();

        return View(new TicketFormViewModel
        {
            Id = ticket.Id,
            Title = ticket.Title,
            Description = ticket.Description,
            Location = ticket.Location,
            CategoryId = ticket.CategoryId,
            Priority = ticket.Priority,
            Categories = await _categories.GetAllAsync()
        });
    }

    [HttpPost, Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Edit(int id, TicketFormViewModel model)
    {
        var ticket = await _tickets.FindAsync(id);
        if (ticket is null) return NotFound();

        if (ModelState.IsValid)
        {
            var result = await _service.UpdateAsync(ticket, User.Id(), model.Title, model.Description,
                model.Location, model.CategoryId!.Value, model.Priority);

            if (result.Success)
            {
                TempData["Success"] = result.Message;
                return RedirectToAction(nameof(Detail), new { id });
            }
            ModelState.AddModelError("", result.Message);
        }

        model.Id = id;
        model.Categories = await _categories.GetAllAsync();
        return View(model);
    }

    [HttpPost, Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var ticket = await _tickets.FindAsync(id);
        if (ticket is null) return NotFound();

        await _service.DeleteAsync(ticket);
        TempData["Success"] = $"Tiket {ticket.Code} dihapus.";
        return RedirectToAction(nameof(Index));
    }

    // ---- Semua peran ----

    [HttpPost]
    public Task<IActionResult> Comment(int id, string? message) =>
        ActAsync(id, ticket => _service.CommentAsync(ticket, User.Id(), message));

    // Cek hak akses, jalankan aksi, lalu kembali ke halaman detail dengan pesannya.
    private async Task<IActionResult> ActAsync(int id, Func<Ticket, Task<ServiceResult>> action)
    {
        var ticket = await _service.GetForUserAsync(id, User);
        if (ticket is null) return NotFound();

        var result = await action(ticket);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Detail), new { id });
    }
}
