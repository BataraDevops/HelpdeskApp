namespace HelpdeskApp.Models;

public static class PhoneNumber
{
    // Angka, boleh diawali +, boleh pakai spasi atau tanda hubung.
    public const string Pattern = @"^\+?(?:[ -]?\d){9,15}$";
    public const string Error = "Nomor telepon tidak valid. Contoh: 081234567890.";

    // Tautan WhatsApp memakai format internasional: 0812... menjadi 62812...
    public static string? WhatsAppLink(string? phone, string? message = null)
    {
        var digits = new string((phone ?? "").Where(char.IsAsciiDigit).ToArray());
        if (digits.Length < 9) return null;

        if (digits.StartsWith('0')) digits = "62" + digits[1..];
        else if (digits.StartsWith('8')) digits = "62" + digits;

        var link = $"https://wa.me/{digits}";
        return message is null ? link : $"{link}?text={Uri.EscapeDataString(message)}";
    }
}
