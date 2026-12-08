using System.ComponentModel.DataAnnotations;
using HelpdeskApp.Data;
using HelpdeskApp.Models;

namespace HelpdeskApp.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Email wajib diisi.")]
    [EmailAddress(ErrorMessage = "Format email tidak valid.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Kata sandi wajib diisi.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";
}

public class ProfileViewModel
{
    [Required(ErrorMessage = "Nama wajib diisi.")]
    [StringLength(100, ErrorMessage = "Nama maksimal 100 karakter.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Nomor telepon wajib diisi.")]
    [RegularExpression(PhoneNumber.Pattern, ErrorMessage = PhoneNumber.Error)]
    [StringLength(20, ErrorMessage = "Nomor telepon maksimal 20 karakter.")]
    public string Phone { get; set; } = "";

    // Hanya admin yang bisa mengubah divisi/jabatan.
    [StringLength(100, ErrorMessage = "Maksimal 100 karakter.")]
    public string? Division { get; set; }

    // Hanya untuk ditampilkan.
    public string Email { get; set; } = "";
    public string Role { get; set; } = "";
}

public class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Kata sandi lama wajib diisi.")]
    public string CurrentPassword { get; set; } = "";

    [Required(ErrorMessage = "Kata sandi baru wajib diisi.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Kata sandi minimal 8 karakter.")]
    public string NewPassword { get; set; } = "";

    [Required(ErrorMessage = "Ulangi kata sandi baru.")]
    [Compare(nameof(NewPassword), ErrorMessage = "Konfirmasi tidak sama.")]
    public string ConfirmPassword { get; set; } = "";
}

public class TicketFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Judul wajib diisi.")]
    [StringLength(150, ErrorMessage = "Judul maksimal 150 karakter.")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Penjelasan masalah wajib diisi.")]
    [StringLength(4000, ErrorMessage = "Penjelasan maksimal 4000 karakter.")]
    public string Description { get; set; } = "";

    [Required(ErrorMessage = "Lokasi wajib diisi.")]
    [StringLength(150, ErrorMessage = "Lokasi maksimal 150 karakter.")]
    public string Location { get; set; } = "";

    [Required(ErrorMessage = "Pilih kategori.")]
    public int? CategoryId { get; set; }

    [Required(ErrorMessage = "Pilih prioritas.")]
    public string Priority { get; set; } = TicketPriority.Medium;

    public IFormFile? Photo { get; set; }

    public List<Category> Categories { get; set; } = new();
}

public class TicketListViewModel
{
    public TicketFilter Filter { get; set; } = new();
    public List<Ticket> Tickets { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
}

public class TicketDetailViewModel
{
    public Ticket Ticket { get; set; } = new();
    public List<TicketHistory> History { get; set; } = new();
    public List<User> Technicians { get; set; } = new();
}

public class DashboardViewModel
{
    public Dictionary<string, int> StatusCounts { get; set; } = new();
    public int Overdue { get; set; }
    public int Unassigned { get; set; }
    public List<Ticket> Tickets { get; set; } = new();
    public List<User> Technicians { get; set; } = new();
}

public class UserFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Nama wajib diisi.")]
    [StringLength(100, ErrorMessage = "Nama maksimal 100 karakter.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Email wajib diisi.")]
    [EmailAddress(ErrorMessage = "Format email tidak valid.")]
    [StringLength(150, ErrorMessage = "Email maksimal 150 karakter.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Nomor telepon wajib diisi.")]
    [RegularExpression(PhoneNumber.Pattern, ErrorMessage = PhoneNumber.Error)]
    [StringLength(20, ErrorMessage = "Nomor telepon maksimal 20 karakter.")]
    public string Phone { get; set; } = "";

    [Required(ErrorMessage = "Divisi atau jabatan wajib diisi.")]
    [StringLength(100, ErrorMessage = "Maksimal 100 karakter.")]
    public string Division { get; set; } = "";

    // Wajib saat membuat akun; saat edit boleh kosong (tidak diganti).
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Kata sandi minimal 8 karakter.")]
    public string? Password { get; set; }

    [Required(ErrorMessage = "Pilih peran.")]
    public int? RoleId { get; set; }

    public bool IsActive { get; set; } = true;
}

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Nama kategori wajib diisi.")]
    [StringLength(50, ErrorMessage = "Nama maksimal 50 karakter.")]
    public string Name { get; set; } = "";

    [StringLength(200, ErrorMessage = "Deskripsi maksimal 200 karakter.")]
    public string? Description { get; set; }
}
