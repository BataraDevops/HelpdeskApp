using MySqlConnector;

namespace HelpdeskApp.Data;

// Pembungkus kecil untuk MySqlConnector. Semua nilai dikirim sebagai parameter
// sehingga aman dari SQL injection.
public class Db
{
    public string ConnectionString { get; }

    public Db(IConfiguration configuration)
    {
        ConnectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default belum diisi.");
    }

    public async Task<MySqlConnection> OpenAsync()
    {
        var connection = new MySqlConnection(ConnectionString);
        await connection.OpenAsync();
        return connection;
    }

    public async Task<List<T>> QueryAsync<T>(string sql, Func<MySqlDataReader, T> map, params (string, object?)[] parameters)
    {
        await using var connection = await OpenAsync();
        await using var command = Command(connection, sql, parameters);
        await using var reader = await command.ExecuteReaderAsync();

        var result = new List<T>();
        while (await reader.ReadAsync())
            result.Add(map(reader));
        return result;
    }

    public async Task<int> ExecuteAsync(string sql, params (string, object?)[] parameters)
    {
        await using var connection = await OpenAsync();
        await using var command = Command(connection, sql, parameters);
        return await command.ExecuteNonQueryAsync();
    }

    public async Task<int> CountAsync(string sql, params (string, object?)[] parameters)
    {
        await using var connection = await OpenAsync();
        await using var command = Command(connection, sql, parameters);
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    public async Task<int> InsertAsync(string sql, params (string, object?)[] parameters)
    {
        await using var connection = await OpenAsync();
        await using var command = Command(connection, sql, parameters);
        await command.ExecuteNonQueryAsync();
        return (int)command.LastInsertedId;
    }

    public static MySqlCommand Command(MySqlConnection connection, string sql, params (string, object?)[] parameters)
    {
        var command = new MySqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return command;
    }
}
