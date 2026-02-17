using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MedicalProviderDirectory.Core.DTOs;
using MedicalProviderDirectory.Core.Models;
using MedicalProviderDirectory.Core.Services;
using MedicalProviderDirectory.Data;

namespace MedicalProviderDirectory.Api.Controllers;

[ApiController]
[Route("api/images")]
[Authorize]
public class ImagesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ImageProcessorService _imageProcessor;
    private readonly IConfiguration _config;

    public ImagesController(AppDbContext db, ImageProcessorService imageProcessor, IConfiguration config)
    {
        _db = db;
        _imageProcessor = imageProcessor;
        _config = config;
    }

    /// <summary>Batch upload images. Filenames must contain 10-digit NPI.</summary>
    [HttpPost("upload")]
    [RequestSizeLimit(104_857_600)] // 100 MB total
    public async Task<IActionResult> Upload(List<IFormFile> images)
    {
        if (images == null || images.Count == 0)
            return BadRequest(new { error = "No image files provided" });

        var uploadDir = _config["Upload:Directory"] ?? "uploads";
        var pendingDir = Path.Combine(uploadDir, "images", "pending");
        Directory.CreateDirectory(pendingDir);

        var result = new ImageUploadResult();
        result.Message = $"Processed {images.Count} files";

        foreach (var file in images)
        {
            try
            {
                if (!ImageProcessorService.IsValidImageType(file.ContentType))
                {
                    result.Errors.Add(new ImageUploadError { File = file.FileName, Error = "Invalid image type" });
                    result.Unmatched++;
                    continue;
                }

                var npi = ImageProcessorService.ExtractNpiFromFileName(file.FileName);
                if (string.IsNullOrEmpty(npi))
                {
                    result.Errors.Add(new ImageUploadError { File = file.FileName, Error = "No NPI found in filename" });
                    result.Unmatched++;
                    continue;
                }

                // Check provider exists
                if (!await _db.Providers.AnyAsync(p => p.Npi == npi))
                {
                    result.Errors.Add(new ImageUploadError { File = file.FileName, Error = $"Provider NPI {npi} not found" });
                    result.Unmatched++;
                    continue;
                }

                // Save temp file
                var tempPath = Path.Combine(pendingDir, $"{Guid.NewGuid()}{Path.GetExtension(file.FileName)}");
                await using (var stream = new FileStream(tempPath, FileMode.Create))
                    await file.CopyToAsync(stream);

                // Process (resize/optimize)
                var processed = await _imageProcessor.ProcessImageAsync(tempPath, pendingDir, npi);

                // Clean up temp file
                if (System.IO.File.Exists(tempPath) && tempPath != processed.FullPath)
                    System.IO.File.Delete(tempPath);

                // Save to database
                var fileInfo = new FileInfo(processed.FullPath);
                _db.ProviderImages.Add(new ProviderImage
                {
                    Npi = npi,
                    FileName = processed.FileName,
                    OriginalFileName = file.FileName,
                    FilePath = $"/images/pending/{processed.FileName}",
                    FileSize = fileInfo.Length,
                    MimeType = "image/webp",
                    Width = processed.Width,
                    Height = processed.Height,
                    Status = "pending",
                });

                result.Matched++;
            }
            catch (Exception ex)
            {
                result.Errors.Add(new ImageUploadError { File = file.FileName, Error = ex.Message });
                result.Unmatched++;
            }
        }

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = GetUserId(),
            Action = "image_upload",
            EntityType = "image",
            Details = JsonSerializer.Serialize(new { total = images.Count, matched = result.Matched }),
        });

        await _db.SaveChangesAsync();
        result.Errors = result.Errors.Take(20).ToList();
        return Ok(result);
    }

    /// <summary>Get images with optional status filter.</summary>
    [HttpGet]
    public async Task<IActionResult> GetImages(
        [FromQuery] string? status = null, [FromQuery] int page = 1, [FromQuery] int limit = 20)
    {
        page = Math.Max(1, page);
        limit = Math.Clamp(limit, 1, 100);

        var query = _db.ProviderImages.Include(pi => pi.Provider).AsQueryable();
        if (!string.IsNullOrEmpty(status))
            query = query.Where(pi => pi.Status == status);

        var total = await query.CountAsync();
        var images = await query
            .OrderByDescending(pi => pi.CreatedAt)
            .Skip((page - 1) * limit).Take(limit)
            .Select(pi => new ImageDto
            {
                Id = pi.Id, Npi = pi.Npi, FileName = pi.FileName,
                OriginalFileName = pi.OriginalFileName, FilePath = pi.FilePath,
                FileSize = pi.FileSize, Status = pi.Status, Notes = pi.Notes,
                CreatedAt = pi.CreatedAt,
                FirstName = pi.Provider!.FirstName, LastName = pi.Provider.LastName,
                Credentials = pi.Provider.Credentials,
                SpecialtyGroup = pi.Provider.SpecialtyGroup,
                OrganizationName = pi.Provider.OrganizationName,
                EntityType = pi.Provider.EntityType,
            })
            .ToListAsync();

        return Ok(new
        {
            images,
            pagination = new PaginationInfo { Page = page, Limit = limit, Total = total, TotalPages = (int)Math.Ceiling(total / (double)limit) },
        });
    }

    /// <summary>Get pending images.</summary>
    [HttpGet("pending")]
    public Task<IActionResult> GetPending([FromQuery] int page = 1, [FromQuery] int limit = 20)
        => GetImages("pending", page, limit);

    /// <summary>Approve an image.</summary>
    [HttpPut("{id:int}/approve")]
    public async Task<IActionResult> Approve(int id)
    {
        var image = await _db.ProviderImages.FindAsync(id);
        if (image == null) return NotFound(new { error = "Image not found" });

        image.Status = "approved";
        image.IsPrimary = true;
        image.ReviewedBy = GetUserId();
        image.ReviewedAt = DateTime.UtcNow;

        // Update provider flag
        var provider = await _db.Providers.FirstOrDefaultAsync(p => p.Npi == image.Npi);
        if (provider != null) provider.HasApprovedImage = true;

        await _db.SaveChangesAsync();
        return Ok(new { image });
    }

    /// <summary>Reject an image.</summary>
    [HttpPut("{id:int}/reject")]
    public async Task<IActionResult> Reject(int id, [FromBody] ImageRejectRequest? request)
    {
        var image = await _db.ProviderImages.FindAsync(id);
        if (image == null) return NotFound(new { error = "Image not found" });

        image.Status = "rejected";
        image.ReviewedBy = GetUserId();
        image.ReviewedAt = DateTime.UtcNow;
        image.Notes = request?.Notes;
        await _db.SaveChangesAsync();
        return Ok(new { image });
    }

    /// <summary>Mark image for regeneration.</summary>
    [HttpPost("{id:int}/regenerate")]
    public async Task<IActionResult> Regenerate(int id, [FromBody] ImageRejectRequest? request)
    {
        var image = await _db.ProviderImages.FindAsync(id);
        if (image == null) return NotFound(new { error = "Image not found" });

        image.Status = "rejected";
        image.Notes = request?.Notes ?? "Needs regeneration";
        image.ReviewedBy = GetUserId();
        image.ReviewedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(new { image, message = "Image marked for regeneration" });
    }

    /// <summary>Approve all pending images.</summary>
    [HttpPost("approve-all")]
    public async Task<IActionResult> ApproveAll()
    {
        var userId = GetUserId();
        var pending = await _db.ProviderImages.Where(pi => pi.Status == "pending").ToListAsync();

        var npis = new HashSet<string>();
        foreach (var img in pending)
        {
            img.Status = "approved";
            img.IsPrimary = true;
            img.ReviewedBy = userId;
            img.ReviewedAt = DateTime.UtcNow;
            npis.Add(img.Npi);
        }

        // Update provider flags
        var providers = await _db.Providers.Where(p => npis.Contains(p.Npi)).ToListAsync();
        foreach (var p in providers)
            p.HasApprovedImage = true;

        await _db.SaveChangesAsync();
        return Ok(new { message = $"{pending.Count} images approved", count = pending.Count });
    }

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
}
