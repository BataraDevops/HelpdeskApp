using System.Globalization;
using System.Security.Claims;

namespace HelpdeskApp.Services;

public static class Extensions
{
    private static readonly CultureInfo Indonesian = new("id-ID");

    public static int Id(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static string Role(this ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.Role)!;

    // Waktu disimpan dalam UTC, ditampilkan sebagai WIB.
    public static string ToWib(this DateTime utc) =>
        utc.AddHours(7).ToString("dd MMM yyyy, HH.mm", Indonesian) + " WIB";
}
