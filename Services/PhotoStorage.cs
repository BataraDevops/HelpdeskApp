namespace HelpdeskApp.Services;

// Foto disimpan di App_Data/uploads (di luar wwwroot) sehingga hanya bisa
// dibuka lewat aplikasi oleh pengguna yang berhak.
public class PhotoStorage
{
    private const long MaxBytes = 5 * 1024 * 1024;
    private readonly string _folder;

    public PhotoStorage(IWebHostEnvironment environment)
    {
        _folder = Path.Combine(environment.ContentRootPath, "App_Data", "uploads");
        Directory.CreateDirectory(_folder);
    }

    // Mengembalikan pesan kesalahan, atau null jika file valid.
    public async Task<string?> ValidateAsync(IFormFile file)
    {
        if (file.Length == 0) return "File foto kosong.";
        if (file.Length > MaxBytes) return "Ukuran foto maksimal 5 MB.";
        return await DetectExtensionAsync(file) is null ? "Foto harus berformat JPG, PNG, atau WEBP." : null;
    }

    public async Task<string> SaveAsync(IFormFile file)
    {
        var extension = await DetectExtensionAsync(file)
            ?? throw new InvalidOperationException("File bukan gambar yang didukung.");
        var fileName = Guid.NewGuid().ToString("N") + extension;

        await using var target = File.Create(Path.Combine(_folder, fileName));
        await file.CopyToAsync(target);
        return fileName;
    }

    public (string Path, string ContentType)? Find(string? fileName)
    {
        if (string.IsNullOrEmpty(fileName)) return null;

        var path = Path.Combine(_folder, Path.GetFileName(fileName));
        if (!File.Exists(path)) return null;

        var contentType = Path.GetExtension(path) switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };
        return (path, contentType);
    }

    public void Delete(string? fileName)
    {
        var found = Find(fileName);
        if (found is not null) File.Delete(found.Value.Path);
    }

    // Jenis file ditentukan dari isi file, bukan dari namanya.
    private static async Task<string?> DetectExtensionAsync(IFormFile file)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
        if (read < 12) return null;

        if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF) return ".jpg";
        if (header[0] == 0x89 && header[1] == 'P' && header[2] == 'N' && header[3] == 'G') return ".png";
        if (header.AsSpan(0, 4).SequenceEqual("RIFF"u8) && header.AsSpan(8, 4).SequenceEqual("WEBP"u8)) return ".webp";
        return null;
    }
}
