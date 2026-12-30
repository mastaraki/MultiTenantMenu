namespace MultiTenantMenu.Services;

public sealed class MenuImageStorageService
{
    public const long MaximumImageBytes = 40 * 1024;
    public const string MaximumImageSizeError = "حجم عکس نباید بیشتر از ۴۰ کیلوبایت باشد.";
    private readonly IWebHostEnvironment _environment;

    public MenuImageStorageService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public async Task<string> SaveWebpAsync(
        IFormFile? image,
        string relativeFolder,
        string publicFolder,
        string? fileNameBase,
        CancellationToken cancellationToken = default)
    {
        if (image is null || image.Length == 0)
            throw new InvalidDataException("تصویری برای ذخیره ارسال نشده است.");

        ValidateMaximumSize(image);

        if (!await IsWebpAsync(image, cancellationToken))
            throw new InvalidDataException("تصویر آماده‌شده WebP معتبر نیست. لطفاً تصویر را دوباره انتخاب و آماده کنید.");

        if (!await IsSquareWebpAsync(image, cancellationToken))
            throw new InvalidDataException("تصویر باید قبل از ذخیره به شکل مربع آماده شده باشد.");

        var folder = Path.Combine(_environment.WebRootPath, relativeFolder.Trim('/', '\\'));
        Directory.CreateDirectory(folder);

        var safeBaseName = SanitizeFileNamePart(fileNameBase);
        var fileName = $"{safeBaseName}_{Guid.NewGuid():N}.webp";
        var fullPath = Path.Combine(folder, fileName);

        try
        {
            await using var source = image.OpenReadStream();
            await using var destination = new FileStream(
                fullPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                81920,
                useAsync: true);

            await source.CopyToAsync(destination, cancellationToken);
        }
        catch
        {
            if (File.Exists(fullPath))
                File.Delete(fullPath);
            throw;
        }

        return $"/{publicFolder.Trim('/', '\\')}/{fileName}";
    }

    public void ValidateMaximumSize(IFormFile? image)
    {
        if (image is { Length: > MaximumImageBytes })
            throw new InvalidDataException(MaximumImageSizeError);
    }

    public void DeleteLocalImage(string? publicPath)
    {
        if (string.IsNullOrWhiteSpace(publicPath))
            return;

        var normalizedPath = publicPath.StartsWith('/') ? publicPath : "/" + publicPath;
        if (!normalizedPath.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
            return;

        var relativePath = normalizedPath.TrimStart('/')
            .Replace('/', Path.DirectorySeparatorChar);
        var webRoot = Path.GetFullPath(_environment.WebRootPath);
        var fullPath = Path.GetFullPath(Path.Combine(webRoot, relativePath));
        var rootPrefix = webRoot.EndsWith(Path.DirectorySeparatorChar)
            ? webRoot
            : webRoot + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
            return;

        if (File.Exists(fullPath))
            File.Delete(fullPath);
    }

    private static async Task<bool> IsWebpAsync(
        IFormFile image,
        CancellationToken cancellationToken)
    {
        if (image.Length < 12)
            return false;

        var header = new byte[12];
        await using var stream = image.OpenReadStream();
        var read = await stream.ReadAsync(header.AsMemory(), cancellationToken);

        return read == header.Length &&
               header[0] == (byte)'R' &&
               header[1] == (byte)'I' &&
               header[2] == (byte)'F' &&
               header[3] == (byte)'F' &&
               header[8] == (byte)'W' &&
               header[9] == (byte)'E' &&
               header[10] == (byte)'B' &&
               header[11] == (byte)'P';
    }

    private static string SanitizeFileNamePart(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "menu-image";

        var builder = new System.Text.StringBuilder();
        var separatorPending = false;

        foreach (var character in value.Trim())
        {
            if (char.IsLetterOrDigit(character))
            {
                if (separatorPending && builder.Length > 0)
                    builder.Append('-');

                builder.Append(character);
                separatorPending = false;
                continue;
            }

            if (character is '-' or '_' or '.' || char.IsWhiteSpace(character))
                separatorPending = true;
        }

        var result = builder.ToString().Trim('-', '_', '.');
        if (result.Length == 0)
            return "menu-image";

        return result.Length <= 80 ? result : result[..80].TrimEnd('-', '_', '.');
    }

    private static async Task<bool> IsSquareWebpAsync(
        IFormFile image,
        CancellationToken cancellationToken)
    {
        var header = new byte[64];
        await using var stream = image.OpenReadStream();
        var read = await stream.ReadAsync(header.AsMemory(), cancellationToken);
        if (read < 30)
            return false;

        var chunk = new string(new[]
        {
            (char)header[12], (char)header[13], (char)header[14], (char)header[15]
        });

        int width;
        int height;

        if (chunk == "VP8X" && read >= 30)
        {
            width = 1 + header[24] + (header[25] << 8) + (header[26] << 16);
            height = 1 + header[27] + (header[28] << 8) + (header[29] << 16);
        }
        else if (chunk == "VP8L" && read >= 25 && header[20] == 0x2F)
        {
            width = 1 + header[21] + ((header[22] & 0x3F) << 8);
            height = 1 + ((header[22] >> 6) | (header[23] << 2) | ((header[24] & 0x0F) << 10));
        }
        else if (chunk == "VP8 " && read >= 30 &&
                 header[23] == 0x9D && header[24] == 0x01 && header[25] == 0x2A)
        {
            width = header[26] | ((header[27] & 0x3F) << 8);
            height = header[28] | ((header[29] & 0x3F) << 8);
        }
        else
        {
            return false;
        }

        return width > 0 && width == height;
    }
}
