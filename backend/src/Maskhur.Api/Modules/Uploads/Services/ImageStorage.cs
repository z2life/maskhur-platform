using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Uploads.Services;

/// <summary>
/// Saves pictures uploaded from the portal (offer pictures, banners, business logos) on the server's disk under /uploads.
/// The file type is checked from the file's own first bytes, not from its name, and the stored name is random.
/// </summary>
public class ImageStorage
{
    public const long MaxBytes = 5 * 1024 * 1024;
    private readonly IWebHostEnvironment _env;

    public ImageStorage(IWebHostEnvironment env) => _env = env;

    public string Folder => Path.Combine(_env.ContentRootPath, "uploads");

    public async Task<string> SaveAsync(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) throw new BadRequestException("Choose a picture to upload.");
        if (file.Length > MaxBytes) throw new BadRequestException("The picture is larger than 5 MB. Choose a smaller one.");

        var head = new byte[12];
        await using (var s = file.OpenReadStream())
        {
            var read = 0;
            while (read < head.Length) { var n = await s.ReadAsync(head.AsMemory(read, head.Length - read), ct); if (n == 0) break; read += n; }
        }
        var ext = Detect(head) ?? throw new BadRequestException("Only JPG, PNG, WEBP or GIF pictures are allowed.");

        Directory.CreateDirectory(Folder);
        var name = $"{Guid.NewGuid():N}{ext}";
        await using (var target = File.Create(Path.Combine(Folder, name)))
            await file.CopyToAsync(target, ct);
        return $"/uploads/{name}";
    }

    private static string? Detect(byte[] b)
    {
        if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return ".jpg";
        if (b.Length >= 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return ".png";
        if (b.Length >= 6 && b[0] == 0x47 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x38) return ".gif";
        if (b.Length >= 12 && b[0] == 0x52 && b[1] == 0x49 && b[2] == 0x46 && b[3] == 0x46 && b[8] == 0x57 && b[9] == 0x45 && b[10] == 0x42 && b[11] == 0x50) return ".webp";
        return null;
    }
}

public static class PublicUrl
{
    /// <summary>Set once at start-up so JSON can turn "/uploads/x.jpg" into a full address for whoever is asking.</summary>
    public static IHttpContextAccessor? Accessor { get; set; }

    /// <summary>What we store: a picture that lives in our uploads folder is kept as "/uploads/x.jpg" whatever address it came back with, so it keeps working when the server's address changes.</summary>
    public static string? ToStored(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return url;
        var u = url.Trim();
        if (Uri.TryCreate(u, UriKind.Absolute, out var abs) && abs.AbsolutePath.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
            return abs.AbsolutePath;
        return u;
    }

    /// <summary>Pictures are stored as "/uploads/x.jpg". Whoever asks (portal, phone on the Wi-Fi, website) gets a full address that works from where they are.</summary>
    public static string? Absolute(IHttpContextAccessor http, string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored)) return stored;
        if (!stored.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase)) return stored;
        var r = http.HttpContext?.Request;
        return r is null ? stored : $"{r.Scheme}://{r.Host}{stored}";
    }
}

public class UploadUrlConverter : System.Text.Json.Serialization.JsonConverter<string>
{
    public override string? Read(ref System.Text.Json.Utf8JsonReader reader, Type typeToConvert, System.Text.Json.JsonSerializerOptions options) => reader.GetString();

    public override void Write(System.Text.Json.Utf8JsonWriter writer, string value, System.Text.Json.JsonSerializerOptions options) =>
        writer.WriteStringValue(PublicUrl.Accessor is null ? value : PublicUrl.Absolute(PublicUrl.Accessor, value));
}
