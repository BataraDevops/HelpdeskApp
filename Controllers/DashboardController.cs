using HelpdeskApp.Data;
using HelpdeskApp.Models;
using HelpdeskApp.Services;
using HelpdeskApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpdeskApp.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly TicketRepository _tickets;
    private readonly UserRepository _users;

    public DashboardController(TicketRepository tickets, UserRepository users)
    {
        _tickets = tickets;
        _users = users;
    }

    public async Task<IActionResult> Index()
    {
        var role = User.Role();
        var model = new DashboardViewModel
        {
            StatusCounts = await _tickets.CountByStatusAsync(role, User.Id()),
            Overdue = await _tickets.CountOverdueAsync(role, User.Id())
        };

        var filter = new TicketFilter();
        if (role == RoleNames.Admin)
        {
            filter.Flag = "unassigned";
            ViewData["AdminPhoneMissing"] = await _users.GetAdminPhoneAsync() is null;
            model.Unassigned = await _tickets.CountUnassignedAsync();
            model.Technicians = await _users.GetActiveTechniciansAsync();
        }

        model.Tickets = await _tickets.SearchAsync(role, User.Id(), filter, limit: 8);
        return View(model);
    }
}
