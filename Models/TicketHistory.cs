namespace HelpdeskApp.Models;

public class TicketHistory
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = "";
    public string Message { get; set; } = "";
    public bool IsComment { get; set; }
    public DateTime CreatedAt { get; set; }
}
