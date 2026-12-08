using HelpdeskApp.Models;
using MySqlConnector;

namespace HelpdeskApp.Data;

public class TicketFilter
{
    public string? Q { get; set; }
    public string? Status { get; set; }
    public int? CategoryId { get; set; }
    public string? Priority { get; set; }

    // "unassigned", "overdue", atau "unconfirmed"
    public string? Flag { get; set; }
}

public class TicketRepository
{
    private readonly Db _db;

    private const string Select =
        "SELECT t.*, c.Name AS CategoryName, rep.Name AS ReporterName, " +
        "rep.Phone AS ReporterPhone, rep.Division AS ReporterDivision, tech.Name AS TechnicianName " +
        "FROM Tickets t " +
        "JOIN Categories c ON c.Id = t.CategoryId " +
        "JOIN Users rep ON rep.Id = t.ReporterId " +
        "LEFT JOIN Users tech ON tech.Id = t.TechnicianId ";

    private const string OverdueCondition =
        "(t.Status <> 'Resolved' AND TIMESTAMPADD(HOUR, CASE t.Priority WHEN 'High' THEN 24 " +
        "WHEN 'Medium' THEN 72 ELSE 168 END, t.CreatedAt) < @now)";

    public TicketRepository(Db db) => _db = db;

    private static Ticket Map(MySqlDataReader r) => new()
    {
        Id = r.GetInt32("Id"),
        Title = r.GetString("Title"),
        Description = r.GetString("Description"),
        Location = r.GetString("Location"),
        CategoryId = r.GetInt32("CategoryId"),
        CategoryName = r.GetString("CategoryName"),
        Priority = r.GetString("Priority"),
        Status = r.GetString("Status"),
        ReporterId = r.GetInt32("ReporterId"),
        ReporterName = r.GetString("ReporterName"),
        ReporterPhone = r["ReporterPhone"] as string,
        ReporterDivision = r["ReporterDivision"] as string,
        TechnicianId = r["TechnicianId"] as int?,
        TechnicianName = r["TechnicianName"] as string,
        ProblemPhoto = r["ProblemPhoto"] as string,
        ResolutionNote = r["ResolutionNote"] as string,
        ResolutionPhoto = r["ResolutionPhoto"] as string,
        CreatedAt = r.GetDateTime("CreatedAt"),
        UpdatedAt = r.GetDateTime("UpdatedAt"),
        ResolvedAt = r["ResolvedAt"] as DateTime?,
        ConfirmedAt = r["ConfirmedAt"] as DateTime?
    };

    // Batasan data per peran: karyawan hanya tiketnya, teknisi hanya tugasnya.
    private static string Scope(string role) => role switch
    {
        RoleNames.Admin => "1 = 1",
        RoleNames.Teknisi => "t.TechnicianId = @me",
        _ => "t.ReporterId = @me"
    };

    public Task<List<Ticket>> SearchAsync(string role, int userId, TicketFilter filter, int limit = 500)
    {
        var where = new List<string> { Scope(role) };
        var parameters = new List<(string, object?)> { ("@me", userId), ("@now", DateTime.UtcNow), ("@limit", limit) };

        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var text = filter.Q.Trim();
            var escaped = text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            var condition = "t.Title LIKE @q OR t.Description LIKE @q OR t.Location LIKE @q OR rep.Name LIKE @q";
            parameters.Add(("@q", $"%{escaped}%"));

            // Pencarian dengan nomor tiket, mis. "TKT-0003".
            if (text.StartsWith("TKT-", StringComparison.OrdinalIgnoreCase) && int.TryParse(text[4..], out var id))
            {
                condition += " OR t.Id = @ticketId";
                parameters.Add(("@ticketId", id));
            }
            where.Add($"({condition})");
        }

        if (!string.IsNullOrEmpty(filter.Status))
        {
            where.Add("t.Status = @status");
            parameters.Add(("@status", filter.Status));
        }

        if (filter.CategoryId is not null)
        {
            where.Add("t.CategoryId = @category");
            parameters.Add(("@category", filter.CategoryId));
        }

        if (!string.IsNullOrEmpty(filter.Priority))
        {
            where.Add("t.Priority = @priority");
            parameters.Add(("@priority", filter.Priority));
        }

        if (filter.Flag == "unassigned") where.Add("t.TechnicianId IS NULL AND t.Status <> 'Resolved'");
        if (filter.Flag == "overdue") where.Add(OverdueCondition);
        if (filter.Flag == "unconfirmed") where.Add("t.Status = 'Resolved' AND t.ConfirmedAt IS NULL");

        // Teknisi melihat yang belum selesai dan paling mendesak lebih dulu.
        var order = role == RoleNames.Teknisi
            ? "t.Status = 'Resolved', FIELD(t.Priority, 'High', 'Medium', 'Low'), t.CreatedAt"
            : "t.CreatedAt DESC, t.Id DESC";

        return _db.QueryAsync($"{Select} WHERE {string.Join(" AND ", where)} ORDER BY {order} LIMIT @limit",
            Map, parameters.ToArray());
    }

    public async Task<Ticket?> FindAsync(int id) =>
        (await _db.QueryAsync(Select + "WHERE t.Id = @id", Map, ("@id", id))).FirstOrDefault();

    public async Task<Dictionary<string, int>> CountByStatusAsync(string role, int userId)
    {
        var rows = await _db.QueryAsync(
            $"SELECT t.Status, COUNT(*) AS Total FROM Tickets t WHERE {Scope(role)} GROUP BY t.Status",
            r => (Status: r.GetString("Status"), Total: Convert.ToInt32(r["Total"])), ("@me", userId));

        return TicketStatus.All.ToDictionary(s => s, s => rows.FirstOrDefault(x => x.Status == s).Total);
    }

    public Task<int> CountOverdueAsync(string role, int userId) =>
        _db.CountAsync($"SELECT COUNT(*) FROM Tickets t WHERE {Scope(role)} AND {OverdueCondition}",
            ("@me", userId), ("@now", DateTime.UtcNow));

    public Task<int> CountUnassignedAsync() =>
        _db.CountAsync("SELECT COUNT(*) FROM Tickets WHERE TechnicianId IS NULL AND Status <> 'Resolved'");

    public async Task<int> CreateAsync(Ticket ticket)
    {
        var now = DateTime.UtcNow;
        var id = await _db.InsertAsync(
            "INSERT INTO Tickets (Title, Description, Location, CategoryId, Priority, Status, ReporterId, ProblemPhoto, CreatedAt, UpdatedAt) " +
            "VALUES (@title, @description, @location, @category, @priority, @status, @reporter, @photo, @now, @now)",
            ("@title", ticket.Title), ("@description", ticket.Description), ("@location", ticket.Location), ("@category", ticket.CategoryId),
            ("@priority", ticket.Priority), ("@status", TicketStatus.Open), ("@reporter", ticket.ReporterId),
            ("@photo", ticket.ProblemPhoto), ("@now", now));

        await AddHistoryAsync(id, ticket.ReporterId, "Tiket dibuat.");
        return id;
    }

    // Menjalankan UPDATE tiket dan mencatat riwayatnya dalam satu transaksi.
    // Hasil false berarti kondisi WHERE tidak terpenuhi (data sudah berubah).
    public async Task<bool> UpdateWithHistoryAsync(int ticketId, int userId, string message,
        string setClause, string condition, params (string, object?)[] parameters)
    {
        await using var connection = await _db.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var now = DateTime.UtcNow;

        var all = parameters.Append(("@id", ticketId)).Append(("@now", now)).ToArray();
        await using var update = Db.Command(connection,
            $"UPDATE Tickets SET {setClause}, UpdatedAt = @now WHERE Id = @id AND {condition}", all);
        update.Transaction = transaction;

        if (await update.ExecuteNonQueryAsync() == 0)
            return false;

        await using var history = Db.Command(connection,
            "INSERT INTO TicketHistories (TicketId, UserId, Message, IsComment, CreatedAt) " +
            "VALUES (@ticket, @user, @message, FALSE, @now)",
            ("@ticket", ticketId), ("@user", userId), ("@message", Limit(message)), ("@now", now));
        history.Transaction = transaction;
        await history.ExecuteNonQueryAsync();

        await transaction.CommitAsync();
        return true;
    }

    public Task AddHistoryAsync(int ticketId, int userId, string message, bool isComment = false) =>
        _db.ExecuteAsync(
            "INSERT INTO TicketHistories (TicketId, UserId, Message, IsComment, CreatedAt) " +
            "VALUES (@ticket, @user, @message, @comment, @now)",
            ("@ticket", ticketId), ("@user", userId), ("@message", Limit(message)),
            ("@comment", isComment), ("@now", DateTime.UtcNow));

    public Task<List<TicketHistory>> GetHistoryAsync(int ticketId) =>
        _db.QueryAsync(
            "SELECT h.*, u.Name AS UserName FROM TicketHistories h JOIN Users u ON u.Id = h.UserId " +
            "WHERE h.TicketId = @ticket ORDER BY h.CreatedAt, h.Id",
            r => new TicketHistory
            {
                Id = r.GetInt32("Id"),
                TicketId = r.GetInt32("TicketId"),
                UserId = r.GetInt32("UserId"),
                UserName = r.GetString("UserName"),
                Message = r.GetString("Message"),
                IsComment = r.GetBoolean("IsComment"),
                CreatedAt = r.GetDateTime("CreatedAt")
            },
            ("@ticket", ticketId));

    public Task DeleteAsync(int id) => _db.ExecuteAsync("DELETE FROM Tickets WHERE Id = @id", ("@id", id));

    private static string Limit(string text) => text.Length <= 1000 ? text : text[..1000];
}
