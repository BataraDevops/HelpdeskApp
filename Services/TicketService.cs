using System.Security.Claims;
using HelpdeskApp.Data;
using HelpdeskApp.Models;

namespace HelpdeskApp.Services;

public record ServiceResult(bool Success, string Message, int Id = 0)
{
    public static ServiceResult Ok(string message, int id = 0) => new(true, message, id);
    public static ServiceResult Fail(string message) => new(false, message);
}

// Seluruh aturan alur tiket ada di sini dan dipakai oleh halaman MVC maupun REST API:
// Open -> In Progress -> Resolved (wajib bukti foto) -> dikonfirmasi pelapor.
public class TicketService
{
    private readonly TicketRepository _tickets;
    private readonly CategoryRepository _categories;
    private readonly UserRepository _users;
    private readonly PhotoStorage _photos;

    private const string Stale = "Tiket sudah berubah. Muat ulang halaman lalu coba lagi.";

    public TicketService(TicketRepository tickets, CategoryRepository categories,
        UserRepository users, PhotoStorage photos)
    {
        _tickets = tickets;
        _categories = categories;
        _users = users;
        _photos = photos;
    }

    // null jika tiket tidak ada atau pengguna tidak berhak melihatnya.
    public async Task<Ticket?> GetForUserAsync(int ticketId, ClaimsPrincipal user)
    {
        var ticket = await _tickets.FindAsync(ticketId);
        if (ticket is null) return null;

        var allowed = user.IsInRole(RoleNames.Admin)
            || (user.IsInRole(RoleNames.Teknisi) && ticket.TechnicianId == user.Id())
            || (user.IsInRole(RoleNames.Karyawan) && ticket.ReporterId == user.Id());

        return allowed ? ticket : null;
    }

    public async Task<ServiceResult> CreateAsync(int reporterId, string title, string description,
        string location, int categoryId, string priority, IFormFile? photo)
    {
        var error = await ValidateFieldsAsync(title, description, location, categoryId, priority);
        if (error is not null) return ServiceResult.Fail(error);

        if (photo is not null && await _photos.ValidateAsync(photo) is { } photoError)
            return ServiceResult.Fail(photoError);

        var id = await _tickets.CreateAsync(new Ticket
        {
            Title = title.Trim(),
            Description = description.Trim(),
            Location = location.Trim(),
            CategoryId = categoryId,
            Priority = priority,
            ReporterId = reporterId,
            ProblemPhoto = photo is null ? null : await _photos.SaveAsync(photo)
        });

        return ServiceResult.Ok("Tiket berhasil dibuat.", id);
    }

    public async Task<ServiceResult> UpdateAsync(Ticket ticket, int adminId, string title,
        string description, string location, int categoryId, string priority)
    {
        var error = await ValidateFieldsAsync(title, description, location, categoryId, priority);
        if (error is not null) return ServiceResult.Fail(error);

        var changes = new List<string>();
        if (ticket.Title != title.Trim()) changes.Add("judul");
        if (ticket.Description != description.Trim()) changes.Add("penjelasan");
        if (ticket.Location != location.Trim()) changes.Add($"lokasi menjadi {location.Trim()}");
        if (ticket.CategoryId != categoryId)
        {
            var category = await _categories.FindAsync(categoryId);
            changes.Add($"kategori menjadi {category!.Name}");
        }
        if (ticket.Priority != priority) changes.Add($"prioritas menjadi {TicketPriority.Label(priority)}");

        if (changes.Count == 0) return ServiceResult.Ok("Tidak ada perubahan.", ticket.Id);

        await _tickets.UpdateWithHistoryAsync(ticket.Id, adminId, $"Admin mengubah {string.Join(", ", changes)}.",
            "Title = @title, Description = @description, Location = @location, CategoryId = @category, Priority = @priority", "1 = 1",
            ("@title", title.Trim()), ("@description", description.Trim()), ("@location", location.Trim()),
            ("@category", categoryId), ("@priority", priority));

        return ServiceResult.Ok("Tiket berhasil diperbarui.", ticket.Id);
    }

    public async Task<ServiceResult> AssignAsync(Ticket ticket, int adminId, int technicianId)
    {
        if (ticket.Status == TicketStatus.Resolved)
            return ServiceResult.Fail("Tiket yang sudah selesai tidak bisa dipindahkan.");

        var technician = await _users.FindAsync(technicianId);
        if (technician is null || !technician.IsActive || technician.RoleId != RoleNames.TeknisiId)
            return ServiceResult.Fail("Pilih teknisi yang aktif.");

        if (ticket.TechnicianId == technicianId)
            return ServiceResult.Fail($"Tiket sudah ditugaskan ke {technician.Name}.");

        // Teknisi baru harus memulai sendiri, jadi status kembali ke Open.
        var ok = await _tickets.UpdateWithHistoryAsync(ticket.Id, adminId, $"Ditugaskan ke {technician.Name}.",
            "TechnicianId = @technician, Status = 'Open'", "Status <> 'Resolved'",
            ("@technician", technicianId));

        return ok ? ServiceResult.Ok($"Tiket ditugaskan ke {technician.Name}.") : ServiceResult.Fail(Stale);
    }

    public async Task<ServiceResult> StartAsync(Ticket ticket, int technicianId)
    {
        var ok = await _tickets.UpdateWithHistoryAsync(ticket.Id, technicianId, "Mulai dikerjakan (In Progress).",
            "Status = 'In Progress'", "Status = 'Open' AND TechnicianId = @technician",
            ("@technician", technicianId));

        return ok ? ServiceResult.Ok("Status diubah menjadi In Progress.") : ServiceResult.Fail(Stale);
    }

    public async Task<ServiceResult> ResolveAsync(Ticket ticket, int technicianId, string? note, IFormFile? photo)
    {
        if (ticket.Status != TicketStatus.InProgress)
            return ServiceResult.Fail("Hanya tiket berstatus In Progress yang bisa diselesaikan.");
        if (string.IsNullOrWhiteSpace(note))
            return ServiceResult.Fail("Tulis tindakan perbaikan yang dilakukan.");
        if (note.Length > 900)
            return ServiceResult.Fail("Catatan perbaikan maksimal 900 karakter.");
        if (photo is null)
            return ServiceResult.Fail("Foto bukti penyelesaian wajib diunggah.");
        if (await _photos.ValidateAsync(photo) is { } photoError)
            return ServiceResult.Fail(photoError);

        var fileName = await _photos.SaveAsync(photo);
        var ok = await _tickets.UpdateWithHistoryAsync(ticket.Id, technicianId, $"Diselesaikan: {note.Trim()}",
            "Status = 'Resolved', ResolutionNote = @note, ResolutionPhoto = @photo, ResolvedAt = @now",
            "Status = 'In Progress' AND TechnicianId = @technician",
            ("@note", note.Trim()), ("@photo", fileName), ("@technician", technicianId));

        if (!ok)
        {
            _photos.Delete(fileName);
            return ServiceResult.Fail(Stale);
        }

        _photos.Delete(ticket.ResolutionPhoto); // bukti lama dari tiket yang pernah dibuka kembali
        return ServiceResult.Ok("Tiket diselesaikan. Menunggu konfirmasi pelapor.");
    }

    public async Task<ServiceResult> ConfirmAsync(Ticket ticket, int reporterId)
    {
        var ok = await _tickets.UpdateWithHistoryAsync(ticket.Id, reporterId, "Pelapor mengonfirmasi masalah sudah selesai.",
            "ConfirmedAt = @now", "Status = 'Resolved' AND ConfirmedAt IS NULL");

        return ok ? ServiceResult.Ok("Terima kasih, tiket sudah dikonfirmasi.") : ServiceResult.Fail(Stale);
    }

    public async Task<ServiceResult> ReopenAsync(Ticket ticket, int reporterId, string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            return ServiceResult.Fail("Jelaskan apa yang masih bermasalah.");
        if (reason.Length > 900)
            return ServiceResult.Fail("Alasan maksimal 900 karakter.");

        // Jika teknisi lama sudah nonaktif, tiket kembali ke antrean admin.
        var technician = ticket.TechnicianId is null ? null : await _users.FindAsync(ticket.TechnicianId.Value);
        var technicianAvailable = technician is { IsActive: true };

        var set = technicianAvailable
            ? "Status = 'In Progress', ResolvedAt = NULL"
            : "Status = 'Open', TechnicianId = NULL, ResolvedAt = NULL";

        var ok = await _tickets.UpdateWithHistoryAsync(ticket.Id, reporterId, $"Dibuka kembali: {reason.Trim()}",
            set, "Status = 'Resolved' AND ConfirmedAt IS NULL");

        return ok ? ServiceResult.Ok("Tiket dibuka kembali.") : ServiceResult.Fail(Stale);
    }

    public async Task<ServiceResult> CommentAsync(Ticket ticket, int userId, string? message)
    {
        if (string.IsNullOrWhiteSpace(message)) return ServiceResult.Fail("Komentar masih kosong.");
        if (message.Length > 1000) return ServiceResult.Fail("Komentar maksimal 1000 karakter.");

        await _tickets.AddHistoryAsync(ticket.Id, userId, message.Trim(), isComment: true);
        return ServiceResult.Ok("Komentar ditambahkan.");
    }

    public async Task DeleteAsync(Ticket ticket)
    {
        await _tickets.DeleteAsync(ticket.Id);
        _photos.Delete(ticket.ProblemPhoto);
        _photos.Delete(ticket.ResolutionPhoto);
    }

    private async Task<string?> ValidateFieldsAsync(string title, string description,
        string location, int categoryId, string priority)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 150) return "Judul wajib diisi (maksimal 150 karakter).";
        if (string.IsNullOrWhiteSpace(description) || description.Length > 4000) return "Penjelasan wajib diisi (maksimal 4000 karakter).";
        if (string.IsNullOrWhiteSpace(location) || location.Trim().Length > 150) return "Lokasi wajib diisi (maksimal 150 karakter).";
        if (!TicketPriority.All.Contains(priority)) return "Prioritas tidak valid.";
        if (await _categories.FindAsync(categoryId) is null) return "Kategori tidak ditemukan.";
        return null;
    }
}
