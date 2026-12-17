namespace VetKlinik.Services.Implementations;

/// <summary>Evcil hayvan fotoğraflarını güvenli biçimde wwwroot/uploads/pets altına kaydeder.</summary>
public class LocalPhotoStorage
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    public const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    private readonly IWebHostEnvironment _env;

    public LocalPhotoStorage(IWebHostEnvironment env)
    {
        _env = env;
    }

    public static bool IsValidImage(IFormFile file, out string? errorMessage)
    {
        if (file.Length == 0)
        {
            errorMessage = "Yüklenen dosya boş olamaz.";
            return false;
        }

        if (file.Length > MaxFileSizeBytes)
        {
            errorMessage = "Fotoğraf boyutu en fazla 5 MB olabilir.";
            return false;
        }

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrEmpty(ext) || !AllowedExtensions.Contains(ext))
        {
            errorMessage = "Yalnızca .jpg, .jpeg, .png veya .webp uzantılı fotoğraflar yüklenebilir.";
            return false;
        }

        errorMessage = null;
        return true;
    }

    public async Task<string> SavePetPhotoAsync(IFormFile file)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var folder = Path.Combine(webRoot, "uploads", "pets");
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(folder, fileName);

        await using var stream = File.Create(fullPath);
        await file.CopyToAsync(stream);

        return $"/uploads/pets/{fileName}";
    }

    public void DeleteIfExists(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            return;

        if (!relativePath.StartsWith("/uploads/pets/", StringComparison.OrdinalIgnoreCase))
            return;

        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var normalized = relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(webRoot, normalized));
        var allowedRoot = Path.GetFullPath(Path.Combine(webRoot, "uploads", "pets"));

        if (fullPath.StartsWith(allowedRoot, StringComparison.OrdinalIgnoreCase) && File.Exists(fullPath))
            File.Delete(fullPath);
    }
}
