namespace HelpdeskApp.Models;

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public int TicketCount { get; set; }
}
