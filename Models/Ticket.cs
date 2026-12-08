namespace HelpdeskApp.Models;

public class Ticket
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Location { get; set; } = "";
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public string Priority { get; set; } = TicketPriority.Medium;
    public string Status { get; set; } = TicketStatus.Open;
    public int ReporterId { get; set; }
    public string ReporterName { get; set; } = "";
    public string? ReporterPhone { get; set; }
    public string? ReporterDivision { get; set; }
    public int? TechnicianId { get; set; }
    public string? TechnicianName { get; set; }
    public string? ProblemPhoto { get; set; }
    public string? ResolutionNote { get; set; }
    public string? ResolutionPhoto { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime? ConfirmedAt { get; set; }

    public string Code => $"TKT-{Id:D4}";
    public DateTime DueAt => CreatedAt.AddHours(TicketPriority.TargetHours(Priority));
    public bool IsOverdue => (ResolvedAt ?? DateTime.UtcNow) > DueAt;
    public bool AwaitingConfirmation => Status == TicketStatus.Resolved && ConfirmedAt is null;
}
