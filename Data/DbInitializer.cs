using HelpdeskApp.Models;
using MySqlConnector;

namespace HelpdeskApp.Data;

// Membuat database, tabel, dan data awal saat aplikasi pertama kali dijalankan.
public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Db>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Db>>();

        try
        {
            await CreateDatabaseAsync(db.ConnectionString);
            await CreateTablesAsync(db);
            await AddMissingColumnsAsync(db);
        }
        catch (MySqlException exception)
        {
            logger.LogCritical("Gagal terhubung ke MySQL: {Message}. Pastikan MySQL Server menyala dan " +
                               "Password di appsettings.json sudah benar.", exception.Message);
            throw;
        }

        await SeedAsync(db, scope.ServiceProvider, configuration.GetValue<bool>("SeedDemoData"));
    }

    private static async Task CreateDatabaseAsync(string connectionString)
    {
        var builder = new MySqlConnectionStringBuilder(connectionString);
        var databaseName = builder.Database.Replace("`", "");
        builder.Database = "";

        await using var connection = new MySqlConnection(builder.ConnectionString);
        await connection.OpenAsync();
        await using var command = Db.Command(connection, $"CREATE DATABASE IF NOT EXISTS `{databaseName}` CHARACTER SET utf8mb4");
        await command.ExecuteNonQueryAsync();
    }

    private static async Task CreateTablesAsync(Db db)
    {
        await using var stream = typeof(DbInitializer).Assembly.GetManifestResourceStream("schema.sql")!;
        using var reader = new StreamReader(stream);

        var lines = (await reader.ReadToEndAsync()).Split('\n').Where(line => !line.TrimStart().StartsWith("--"));
        var statements = string.Join('\n', lines)
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(statement => statement.StartsWith("CREATE TABLE"));

        foreach (var statement in statements)
            await db.ExecuteAsync(statement);
    }

    // Database dari versi sebelumnya ditambah kolom baru tanpa menghapus data.
    private static async Task AddMissingColumnsAsync(Db db)
    {
        var columns = new[]
        {
            (Table: "Users", Column: "Phone", Definition: "VARCHAR(20) NULL AFTER Email"),
            (Table: "Users", Column: "Division", Definition: "VARCHAR(100) NULL AFTER Phone"),
            (Table: "Tickets", Column: "Location", Definition: "VARCHAR(150) NOT NULL DEFAULT '' AFTER Description")
        };

        foreach (var (table, column, definition) in columns)
        {
            var exists = await db.CountAsync(
                "SELECT COUNT(*) FROM information_schema.COLUMNS " +
                "WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @table AND COLUMN_NAME = @column",
                ("@table", table), ("@column", column)) > 0;

            if (!exists)
                await db.ExecuteAsync($"ALTER TABLE {table} ADD COLUMN {column} {definition}");
        }
    }

    private static async Task SeedAsync(Db db, IServiceProvider services, bool demoData)
    {
        await db.ExecuteAsync(
            "INSERT IGNORE INTO Roles (Id, Name) VALUES (@a, @an), (@t, @tn), (@k, @kn)",
            ("@a", RoleNames.AdminId), ("@an", RoleNames.Admin),
            ("@t", RoleNames.TeknisiId), ("@tn", RoleNames.Teknisi),
            ("@k", RoleNames.KaryawanId), ("@kn", RoleNames.Karyawan));

        if (await db.CountAsync("SELECT COUNT(*) FROM Users") > 0)
            return;

        var users = services.GetRequiredService<UserRepository>();
        await users.CreateAsync("Administrator", "admin@helpdesk.local", "Admin123!", RoleNames.AdminId, null, "IT");

        if (demoData)
        {
            await users.CreateAsync("Budi Teknisi", "teknisi@helpdesk.local", "Teknisi123!", RoleNames.TeknisiId, null, "IT Support");
            await users.CreateAsync("Sari Karyawan", "karyawan@helpdesk.local", "Karyawan123!", RoleNames.KaryawanId, null, "Keuangan");
        }

        await db.ExecuteAsync(
            "INSERT IGNORE INTO Categories (Name, Description) VALUES " +
            "('Hardware', 'Komputer, laptop, monitor, printer'), " +
            "('Software', 'Aplikasi dan sistem operasi'), " +
            "('Network', 'Internet, Wi-Fi, dan jaringan kantor')");
    }
}
