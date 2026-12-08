namespace HelpdeskApp.Models;

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Phone { get; set; }
    public string? Division { get; set; } // divisi atau jabatan
    public string PasswordHash { get; set; } = "";
    public int RoleId { get; set; }
    public string RoleName { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public string SecurityStamp { get; set; } = "";
    public DateTime CreatedAt { get; set; }

    // Jumlah tiket belum selesai yang sedang dipegang (untuk teknisi).
    public int ActiveTickets { get; set; }
}
