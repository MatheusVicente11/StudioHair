namespace StudioHair.Services;

/// <summary>
/// Armazena as imagens dos serviços em wwwroot/images (galeria própria e uploads do administrador).
/// </summary>
public interface IImageStorageService
{
    Task<OperationResult<string>> SaveServiceImageAsync(IFormFile file, CancellationToken cancellationToken = default);

    void DeleteIfUploaded(string? imageUrl);

    IReadOnlyList<string> GetGalleryImages();

    bool IsGalleryImage(string? imageUrl);
}

public sealed class ImageStorageService(IWebHostEnvironment environment, ILogger<ImageStorageService> logger) : IImageStorageService
{
    public const string UploadsUrlPrefix = "/images/uploads/";
    public const string GalleryUrlPrefix = "/images/servicos/";
    public const long MaxFileBytes = 2 * 1024 * 1024;

    private static readonly string[] GalleryExtensions = [".svg", ".png", ".jpg", ".jpeg", ".webp"];

    public async Task<OperationResult<string>> SaveServiceImageAsync(IFormFile file, CancellationToken cancellationToken = default)
    {
        if (file.Length == 0)
        {
            return OperationResult<string>.Fail("O arquivo de imagem está vazio.");
        }

        if (file.Length > MaxFileBytes)
        {
            return OperationResult<string>.Fail("A imagem deve ter no máximo 2 MB.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp"))
        {
            return OperationResult<string>.Fail("Formato de imagem não suportado. Envie um arquivo JPG, PNG ou WEBP.");
        }

        var header = new byte[12];
        int read;
        await using (var stream = file.OpenReadStream())
        {
            read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        }

        if (!HasValidSignature(extension, header, read))
        {
            return OperationResult<string>.Fail("O arquivo enviado não é uma imagem válida.");
        }

        var folder = Path.Combine(WebRoot, "images", "uploads");
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid():N}{(extension == ".jpeg" ? ".jpg" : extension)}";
        var fullPath = Path.Combine(folder, fileName);

        await using (var target = File.Create(fullPath))
        {
            await file.CopyToAsync(target, cancellationToken);
        }

        return OperationResult<string>.Ok(UploadsUrlPrefix + fileName);
    }

    public void DeleteIfUploaded(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl) || !imageUrl.StartsWith(UploadsUrlPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        // Path.GetFileName impede caminhos relativos (../) fora da pasta de uploads.
        var fullPath = Path.Combine(WebRoot, "images", "uploads", Path.GetFileName(imageUrl));
        try
        {
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
        catch (IOException ex)
        {
            logger.LogWarning(ex, "Não foi possível remover a imagem {Path}.", fullPath);
        }
        catch (UnauthorizedAccessException ex)
        {
            logger.LogWarning(ex, "Sem permissão para remover a imagem {Path}.", fullPath);
        }
    }

    public IReadOnlyList<string> GetGalleryImages()
    {
        var folder = Path.Combine(WebRoot, "images", "servicos");
        if (!Directory.Exists(folder))
        {
            return [];
        }

        return Directory.EnumerateFiles(folder)
            .Where(path => GalleryExtensions.Contains(Path.GetExtension(path).ToLowerInvariant()))
            .Select(path => GalleryUrlPrefix + Path.GetFileName(path))
            .OrderBy(url => url, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public bool IsGalleryImage(string? imageUrl) =>
        !string.IsNullOrWhiteSpace(imageUrl) &&
        GetGalleryImages().Contains(imageUrl, StringComparer.OrdinalIgnoreCase);

    private string WebRoot => environment.WebRootPath
        ?? throw new InvalidOperationException("A pasta wwwroot não foi encontrada.");

    private static bool HasValidSignature(string extension, byte[] header, int length)
    {
        return extension switch
        {
            ".jpg" or ".jpeg" => length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => length >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                      && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
            ".webp" => length >= 12 && header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'F'
                       && header[8] == (byte)'W' && header[9] == (byte)'E' && header[10] == (byte)'B' && header[11] == (byte)'P',
            _ => false
        };
    }
}
