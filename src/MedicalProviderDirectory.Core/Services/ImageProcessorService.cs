using System.Text.RegularExpressions;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Formats.Webp;

namespace MedicalProviderDirectory.Core.Services;

/// <summary>
/// Processes uploaded images: validates, resizes, and converts to WebP.
/// </summary>
public class ImageProcessorService
{
    private const int TargetWidth = 400;
    private const int TargetHeight = 300;
    private const int Quality = 85;

    public record ProcessResult(string FileName, string FullPath, int Width, int Height);

    /// <summary>
    /// Process an uploaded image: resize and convert to WebP.
    /// </summary>
    public async Task<ProcessResult> ProcessImageAsync(string inputPath, string outputDir, string npi)
    {
        Directory.CreateDirectory(outputDir);

        var outputFileName = $"{npi}.webp";
        var outputPath = Path.Combine(outputDir, outputFileName);

        using var image = await Image.LoadAsync(inputPath);
        image.Mutate(x => x.Resize(new ResizeOptions
        {
            Size = new Size(TargetWidth, TargetHeight),
            Mode = ResizeMode.Crop,
            Position = AnchorPositionMode.Center,
        }));

        await image.SaveAsync(outputPath, new WebpEncoder { Quality = Quality });

        return new ProcessResult(outputFileName, outputPath, TargetWidth, TargetHeight);
    }

    /// <summary>
    /// Extract the 10-digit NPI from a filename.
    /// Supports: 1234567890.png, 1234567890_v2.png, NPI_1234567890.jpg
    /// </summary>
    public static string? ExtractNpiFromFileName(string fileName)
    {
        var match = Regex.Match(fileName, @"(\d{10})");
        return match.Success ? match.Groups[1].Value : null;
    }

    /// <summary>
    /// Check if a MIME type is an acceptable image format.
    /// </summary>
    public static bool IsValidImageType(string? mimeType)
    {
        if (string.IsNullOrEmpty(mimeType)) return false;
        return mimeType is "image/png" or "image/jpeg" or "image/jpg" or "image/webp";
    }
}
