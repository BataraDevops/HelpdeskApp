using HelpdeskApp.Models;
using MySqlConnector;

namespace HelpdeskApp.Data;

public class CategoryRepository
{
    private readonly Db _db;

    private const string Select =
        "SELECT c.Id, c.Name, c.Description, " +
        "(SELECT COUNT(*) FROM Tickets t WHERE t.CategoryId = c.Id) AS TicketCount FROM Categories c ";

    public CategoryRepository(Db db) => _db = db;

    private static Category Map(MySqlDataReader r) => new()
    {
        Id = r.GetInt32("Id"),
        Name = r.GetString("Name"),
        Description = r["Description"] as string,
        TicketCount = Convert.ToInt32(r["TicketCount"])
    };

    public Task<List<Category>> GetAllAsync() => _db.QueryAsync(Select + "ORDER BY c.Name", Map);

    public async Task<Category?> FindAsync(int id) =>
        (await _db.QueryAsync(Select + "WHERE c.Id = @id", Map, ("@id", id))).FirstOrDefault();

    public async Task<bool> NameExistsAsync(string name, int exceptId = 0) =>
        await _db.CountAsync("SELECT COUNT(*) FROM Categories WHERE Name = @name AND Id <> @id",
            ("@name", name.Trim()), ("@id", exceptId)) > 0;

    public Task<int> CreateAsync(string name, string? description) =>
        _db.InsertAsync("INSERT INTO Categories (Name, Description) VALUES (@name, @description)",
            ("@name", name.Trim()), ("@description", description?.Trim()));

    public Task UpdateAsync(int id, string name, string? description) =>
        _db.ExecuteAsync("UPDATE Categories SET Name = @name, Description = @description WHERE Id = @id",
            ("@name", name.Trim()), ("@description", description?.Trim()), ("@id", id));

    public Task DeleteAsync(int id) =>
        _db.ExecuteAsync("DELETE FROM Categories WHERE Id = @id", ("@id", id));
}
