namespace HelpdeskApp.Models;

public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Teknisi = "Teknisi";
    public const string Karyawan = "Karyawan";

    public const int AdminId = 1;
    public const int TeknisiId = 2;
    public const int KaryawanId = 3;
}

public static class TicketStatus
{
    public const string Open = "Open";
    public const string InProgress = "In Progress";
    public const string Resolved = "Resolved";

    public static readonly string[] All = { Open, InProgress, Resolved };
}

public static class TicketPriority
{
    public const string Low = "Low";
    public const string Medium = "Medium";
    public const string High = "High";

    public static readonly string[] All = { Low, Medium, High };

    public static string Label(string priority) => priority switch
    {
        High => "Tinggi",
        Medium => "Sedang",
        _ => "Rendah"
    };

    // Batas waktu penyelesaian (jam) sejak tiket dibuat.
    public static int TargetHours(string priority) => priority switch
    {
        High => 24,
        Medium => 72,
        _ => 168
    };
}
