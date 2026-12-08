using HelpdeskApp.Models;
using Microsoft.AspNetCore.Identity;
using MySqlConnector;

namespace HelpdeskApp.Data;

public class UserRepository
{
    private static readonly PasswordHasher<User> Hasher = new();
    private readonly Db _db;

    private const string Select =
        "SELECT u.Id, u.Name, u.Email, u.Phone, u.Division, u.PasswordHash, u.RoleId, r.Name AS RoleName, u.IsActive, " +
        "u.SecurityStamp, u.CreatedAt, " +
        "(SELECT COUNT(*) FROM Tickets t WHERE t.TechnicianId = u.Id AND t.Status <> 'Resolved') AS ActiveTickets " +
        "FROM Users u JOIN Roles r ON r.Id = u.RoleId ";

    public UserRepository(Db db) => _db = db;

    private static User Map(MySqlDataReader r) => new()
    {
        Id = r.GetInt32("Id"),
        Name = r.GetString("Name"),
        Email = r.GetString("Email"),
        Phone = r["Phone"] as string,
        Division = r["Division"] as string,
        PasswordHash = r.GetString("PasswordHash"),
        RoleId = r.GetInt32("RoleId"),
        RoleName = r.GetString("RoleName"),
        IsActive = r.GetBoolean("IsActive"),
        SecurityStamp = r.GetString("SecurityStamp"),
        CreatedAt = r.GetDateTime("CreatedAt"),
        ActiveTickets = Convert.ToInt32(r["ActiveTickets"])
    };

    public Task<List<User>> GetAllAsync() =>
        _db.QueryAsync(Select + "ORDER BY u.RoleId, u.Name", Map);

    public Task<List<User>> GetActiveTechniciansAsync() =>
        _db.QueryAsync(Select + "WHERE u.RoleId = @role AND u.IsActive = TRUE ORDER BY u.Name",
            Map, ("@role", RoleNames.TeknisiId));

    public async Task<User?> FindAsync(int id) =>
        (await _db.QueryAsync(Select + "WHERE u.Id = @id", Map, ("@id", id))).FirstOrDefault();

    public async Task<User?> FindByEmailAsync(string email) =>
        (await _db.QueryAsync(Select + "WHERE u.Email = @email", Map, ("@email", email.Trim()))).FirstOrDefault();

    public async Task<User?> ValidateLoginAsync(string email, string password)
    {
        var user = await FindByEmailAsync(email);
        if (user is null || !user.IsActive) return null;

        var result = Hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        return result == PasswordVerificationResult.Failed ? null : user;
    }

    public bool VerifyPassword(User user, string password) =>
        Hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;

    public async Task<string?> GetAdminPhoneAsync() =>
        (await _db.QueryAsync(
            "SELECT Phone FROM Users WHERE RoleId = @role AND IsActive = TRUE AND Phone IS NOT NULL ORDER BY Id LIMIT 1",
            r => r.GetString("Phone"), ("@role", RoleNames.AdminId))).FirstOrDefault();

    public Task<int> CreateAsync(string name, string email, string password, int roleId,
        string? phone, string? division) =>
        _db.InsertAsync(
            "INSERT INTO Users (Name, Email, Phone, Division, PasswordHash, RoleId, IsActive, SecurityStamp, CreatedAt) " +
            "VALUES (@name, @email, @phone, @division, @hash, @role, TRUE, @stamp, @now)",
            ("@name", name.Trim()), ("@email", email.Trim().ToLowerInvariant()),
            ("@phone", phone?.Trim()), ("@division", division?.Trim()),
            ("@hash", Hasher.HashPassword(new User(), password)), ("@role", roleId),
            ("@stamp", NewStamp()), ("@now", DateTime.UtcNow));

    // Stamp diganti supaya sesi lama pengguna tersebut tidak berlaku lagi.
    public Task UpdateAsync(User user) =>
        _db.ExecuteAsync(
            "UPDATE Users SET Name = @name, Email = @email, Phone = @phone, Division = @division, " +
            "RoleId = @role, IsActive = @active, " +
            "SecurityStamp = @stamp WHERE Id = @id",
            ("@name", user.Name.Trim()), ("@email", user.Email.Trim().ToLowerInvariant()),
            ("@phone", user.Phone?.Trim()), ("@division", user.Division?.Trim()),
            ("@role", user.RoleId), ("@active", user.IsActive), ("@stamp", NewStamp()), ("@id", user.Id));

    // Perubahan oleh pemilik akun sendiri; sesi login tetap berlaku.
    public Task UpdateProfileAsync(int id, string name, string phone, string? division) =>
        _db.ExecuteAsync("UPDATE Users SET Name = @name, Phone = @phone, Division = @division WHERE Id = @id",
            ("@name", name.Trim()), ("@phone", phone.Trim()), ("@division", division?.Trim()), ("@id", id));

    public Task SetPasswordAsync(int id, string password) =>
        _db.ExecuteAsync("UPDATE Users SET PasswordHash = @hash, SecurityStamp = @stamp WHERE Id = @id",
            ("@hash", Hasher.HashPassword(new User(), password)), ("@stamp", NewStamp()), ("@id", id));

    public async Task<bool> HasTicketDataAsync(int id) =>
        await _db.CountAsync(
            "SELECT (SELECT COUNT(*) FROM Tickets WHERE ReporterId = @id OR TechnicianId = @id) + " +
            "(SELECT COUNT(*) FROM TicketHistories WHERE UserId = @id)", ("@id", id)) > 0;

    public Task DeleteAsync(int id) =>
        _db.ExecuteAsync("DELETE FROM Users WHERE Id = @id", ("@id", id));

    private static string NewStamp() => Guid.NewGuid().ToString("N");
}
