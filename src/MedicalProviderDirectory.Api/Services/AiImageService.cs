using System.Text.Json;
using System.Net.Http.Json;
using MedicalProviderDirectory.Core.Models;
using MedicalProviderDirectory.Core.Services;
using MedicalProviderDirectory.Data;
using Microsoft.Extensions.Configuration;

namespace MedicalProviderDirectory.Api.Services;

/// <summary>
/// Calls an external AI image generation model, saves the returned image to the pending images folder,
/// processes/resizes it and creates a ProviderImage record.
/// </summary>
public class AiImageService
{
    private readonly AppDbContext _db;
    private readonly ImageProcessorService _imageProcessor;
    private readonly IHttpClientFactory _httpFactory;
    private readonly IConfiguration _config;

    public AiImageService(
        AppDbContext db,
        ImageProcessorService imageProcessor,
        IHttpClientFactory httpFactory,
        IConfiguration config)
    {
        _db = db;
        _imageProcessor = imageProcessor;
        _httpFactory = httpFactory;
        _config = config;
    }

    public async Task<ProviderImage> GenerateImageForPromptAsync(ImagePrompt prompt)
    {
        var endpoint = _config["Ai:Endpoint"];
        if (string.IsNullOrEmpty(endpoint))
            throw new InvalidOperationException("AI endpoint not configured (Ai:Endpoint).");

        var apiKey = _config["Ai:ApiKey"];
        var uploadDir = _config["Upload:Directory"] ?? "uploads";
        var pendingDir = Path.Combine(uploadDir, "images", "pending");
        Directory.CreateDirectory(pendingDir);

        var client = _httpFactory.CreateClient();
        if (!string.IsNullOrEmpty(apiKey))
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

        var payload = new
        {
            prompt = prompt.PromptText,
            negative_prompt = prompt.NegativePrompt,
            width = 400,
            height = 300,
        };

        var resp = await client.PostAsJsonAsync(endpoint, payload);
        if (!resp.IsSuccessStatusCode)
        {
            var err = await resp.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"AI service returned {(int)resp.StatusCode}: {err}");
        }

        using var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync());
        string? b64 = null;

        if (doc.RootElement.ValueKind == JsonValueKind.Object)
        {
            if (doc.RootElement.TryGetProperty("data", out var dataEl) && dataEl.ValueKind == JsonValueKind.Array && dataEl.GetArrayLength() > 0)
            {
                var first = dataEl[0];
                if (first.TryGetProperty("b64_json", out var p) && p.ValueKind == JsonValueKind.String) b64 = p.GetString();
                else if (first.TryGetProperty("image_base64", out p) && p.ValueKind == JsonValueKind.String) b64 = p.GetString();
            }

            if (b64 == null && doc.RootElement.TryGetProperty("images", out var imgs) && imgs.ValueKind == JsonValueKind.Array && imgs.GetArrayLength() > 0)
            {
                var first = imgs[0];
                if (first.ValueKind == JsonValueKind.Object && first.TryGetProperty("b64_json", out var p) && p.ValueKind == JsonValueKind.String) b64 = p.GetString();
                else if (first.ValueKind == JsonValueKind.String) b64 = first.GetString();
            }

            if (b64 == null)
            {
                if (doc.RootElement.TryGetProperty("b64_json", out var topB64) && topB64.ValueKind == JsonValueKind.String) b64 = topB64.GetString();
                else if (doc.RootElement.TryGetProperty("image_base64", out var ib) && ib.ValueKind == JsonValueKind.String) b64 = ib.GetString();
                else if (doc.RootElement.TryGetProperty("base64", out var bb) && bb.ValueKind == JsonValueKind.String) b64 = bb.GetString();
            }
        }

        if (string.IsNullOrEmpty(b64))
            throw new InvalidOperationException("AI response did not contain a base64 image payload (expected b64_json / image_base64 / base64).");

        byte[] imageBytes = Convert.FromBase64String(b64);

        var tempPath = Path.Combine(pendingDir, $"{Guid.NewGuid():N}.png");
        await File.WriteAllBytesAsync(tempPath, imageBytes);

        var outputBase = $"{prompt.Npi}_{Guid.NewGuid():N}";
        var processed = await _imageProcessor.ProcessImageAsync(tempPath, pendingDir, outputBase);

        if (File.Exists(tempPath) && !string.Equals(Path.GetFullPath(tempPath), Path.GetFullPath(processed.FullPath), StringComparison.OrdinalIgnoreCase))
            File.Delete(tempPath);

        var fileInfo = new FileInfo(processed.FullPath);
        var providerImage = new ProviderImage
        {
            Npi = prompt.Npi,
            FileName = processed.FileName,
            OriginalFileName = "ai_generated.png",
            FilePath = $"/images/pending/{processed.FileName}",
            FileSize = fileInfo.Length,
            MimeType = "image/webp",
            Width = processed.Width,
            Height = processed.Height,
            Status = "pending",
            IsPrimary = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _db.ProviderImages.Add(providerImage);

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = prompt.ReviewedBy ?? 0,
            Action = "ai_generate_image",
            EntityType = "image",
            Details = JsonSerializer.Serialize(new { promptId = prompt.Id, npi = prompt.Npi, file = processed.FileName }),
        });

        await _db.SaveChangesAsync();

        return providerImage;
    }
}