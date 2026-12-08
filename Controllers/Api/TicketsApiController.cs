using System.ComponentModel.DataAnnotations;
using HelpdeskApp.Data;
using HelpdeskApp.Models;
using HelpdeskApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpdeskApp.Controllers.Api;

public class TicketRequest
{
    [Required] public string Title { get; set; } = "";
    [Required] public string Description { get; set; } = "";
    [Required] public string Location { get; set; } = "";
    [Required] public int? CategoryId { get; set; }
    [Required] public string Priority { get; set; } = TicketPriority.Medium;
}

[ApiController]
[Route("api/tickets")]
[Authorize]
[IgnoreAntiforgeryToken]
public class TicketsApiController : ControllerBase
{
    private readonly TicketService _service;
    private readonly TicketRepository _tickets;

    public TicketsApiController(TicketService service, TicketRepository tickets)
    {
        _service = service;
        _tickets = tickets;
    }

    // GET /api/tickets?q=&status=&categoryId=
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] TicketFilter filter) =>
        Ok((await _tickets.SearchAsync(User.Role(), User.Id(), filter)).Select(ToDto));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var ticket = await _service.GetForUserAsync(id, User);
        return ticket is null ? NotFound() : Ok(ToDto(ticket));
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Karyawan)]
    public async Task<IActionResult> Create([FromBody] TicketRequest request)
    {
        var result = await _service.CreateAsync(User.Id(), request.Title, request.Description,
            request.Location, request.CategoryId!.Value, request.Priority, photo: null);
        if (!result.Success) return BadRequest(new { message = result.Message });

        var ticket = (await _tickets.FindAsync(result.Id))!;
        return CreatedAtAction(nameof(Get), new { id = ticket.Id }, ToDto(ticket));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Update(int id, [FromBody] TicketRequest request)
    {
        var ticket = await _tickets.FindAsync(id);
        if (ticket is null) return NotFound();

        var result = await _service.UpdateAsync(ticket, User.Id(), request.Title, request.Description,
            request.Location, request.CategoryId!.Value, request.Priority);
        if (!result.Success) return BadRequest(new { message = result.Message });

        return Ok(ToDto((await _tickets.FindAsync(id))!));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var ticket = await _tickets.FindAsync(id);
        if (ticket is null) return NotFound();

        await _service.DeleteAsync(ticket);
        return NoContent();
    }

    private static object ToDto(Ticket t) => new
    {
        t.Id,
        t.Code,
        t.Title,
        t.Description,
        t.Location,
        t.CategoryId,
        category = t.CategoryName,
        t.Priority,
        t.Status,
        reporter = t.ReporterName,
        reporterPhone = t.ReporterPhone,
        reporterDivision = t.ReporterDivision,
        technician = t.TechnicianName,
        t.ResolutionNote,
        createdAt = DateTime.SpecifyKind(t.CreatedAt, DateTimeKind.Utc),
        t.IsOverdue
    };
}
