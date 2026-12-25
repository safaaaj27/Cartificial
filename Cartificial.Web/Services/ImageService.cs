namespace Cartificial.Web.Services;

// Checks and stores uploaded product pictures.
public class ImageService
{
    public const int MaxBytes = 2 * 1024 * 1024; // 2 MB
    private const string UploadFolder = "/images/uploads/";

    private readonly IWebHostEnvironment _environment;

    public ImageService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    // Returns an error message, or null if the file is acceptable.
    public async Task<string?> ValidateAsync(IFormFile file)
    {
        if (file.Length == 0)
        {
            return "The image file is empty.";
        }
        if (file.Length > MaxBytes)
        {
            return "The image can be at most 2 MB.";
        }
        return await FindExtensionAsync(file) == null ? "The image must be a real JPG, PNG or WebP file." : null;
    }

    // Saves the file and returns its address on the site.
    public async Task<string> SaveAsync(IFormFile file)
    {
        // The name is created here. The name sent by the browser is never used,
        // so it cannot overwrite a file or point to another folder.
        var path = UploadFolder + Guid.NewGuid().ToString("N") + await FindExtensionAsync(file);
        var fullPath = FullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        await using var stream = new FileStream(fullPath, FileMode.CreateNew);
        await file.CopyToAsync(stream);
        return path;
    }

    // Deletes a replaced picture, but never the original demo pictures.
    public void DeleteUpload(string path)
    {
        if (path.StartsWith(UploadFolder))
        {
            File.Delete(FullPath(path));
        }
    }

    // Looks at the first bytes. A renamed program or HTML file is not accepted.
    private static async Task<string?> FindExtensionAsync(IFormFile file)
    {
        var start = new byte[12];
        await using var stream = file.OpenReadStream();
        await stream.ReadAtLeastAsync(start, start.Length, throwOnEndOfStream: false);

        if (start.AsSpan().StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }))
        {
            return ".jpg";
        }
        if (start.AsSpan().StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        {
            return ".png";
        }
        if (start.AsSpan(0, 4).SequenceEqual("RIFF"u8) && start.AsSpan(8, 4).SequenceEqual("WEBP"u8))
        {
            return ".webp";
        }
        return null;
    }

    private string FullPath(string path)
    {
        return Path.Combine(_environment.WebRootPath, path.TrimStart('/'));
    }
}
