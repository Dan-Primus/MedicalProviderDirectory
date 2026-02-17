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
[Route("api/providers")]
[Authorize]
public class ProvidersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly CsvParserService _csvParser;
    private readonly IConfiguration _config;

    public ProvidersController(AppDbContext db, CsvParserService csvParser, IConfiguration config)
    {
        _db = db;
        _csvParser = csvParser;
        _config = config;
    }

    /// <summary>Upload and parse an NPPES CSV file.</summary>
    [HttpPost("upload")]
    [RequestSizeLimit(52_428_800)] // 50 MB
    public async Task<IActionResult> UploadCsv(IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { error = "No CSV file provided" });

        if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "Only CSV files are allowed" });

        var uploadDir = Path.Combine(_config["Upload:Directory"] ?? "uploads", "csv");
        Directory.CreateDirectory(uploadDir);
        var filePath = Path.Combine(uploadDir, $"{DateTime.UtcNow:yyyyMMddHHmmss}-{file.FileName}");

        await using (var stream = new FileStream(filePath, FileMode.Create))
            await file.CopyToAsync(stream);

        try
        {
            var result = await _csvParser.ParseNppesFileAsync(filePath);

            if (result.Providers.Count == 0)
                return BadRequest(new { error = "No valid providers found in CSV", errors = result.Errors.Take(20) });

            int inserted = 0, updated = 0;
            using var tx = await _db.Database.BeginTransactionAsync();

            foreach (var p in result.Providers)
            {
                var existing = await _db.Providers.FirstOrDefaultAsync(x => x.Npi == p.Npi);
                if (existing == null)
                {
                    _db.Providers.Add(p);
                    inserted++;
                }
                else
                {
                    existing.EntityType = p.EntityType;
                    existing.FirstName = p.FirstName;
                    existing.MiddleName = p.MiddleName;
                    existing.LastName = p.LastName;
                    existing.Credentials = p.Credentials;
                    existing.OrganizationName = p.OrganizationName;
                    existing.SexCode = p.SexCode;
                    existing.TaxonomyCode = p.TaxonomyCode;
                    existing.SpecialtyGroup = p.SpecialtyGroup;
                    existing.AddressLine1 = p.AddressLine1;
                    existing.AddressLine2 = p.AddressLine2;
                    existing.City = p.City;
                    existing.State = p.State;
                    existing.Zip = p.Zip;
                    existing.Phone = p.Phone;
                    updated++;
                }
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            // Audit
            _db.AuditLogs.Add(new AuditLog
            {
                UserId = GetUserId(),
                Action = "csv_upload",
                EntityType = "provider",
                Details = JsonSerializer.Serialize(new { filename = file.FileName, totalRows = result.TotalRows, inserted, updated, errors = result.Errors.Count }),
            });
            await _db.SaveChangesAsync();

            return Ok(new CsvUploadResult
            {
                Message = "CSV processed successfully",
                Summary = new CsvUploadSummary
                {
                    TotalRows = result.TotalRows,
                    Parsed = result.Providers.Count,
                    Inserted = inserted,
                    Updated = updated,
                    Errors = result.Errors.Count,
                },
                Errors = result.Errors.Take(20).Select(e => new CsvError { Row = e.Row, Error = e.Error }).ToList(),
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = $"Failed to process CSV: {ex.Message}" });
        }
    }

    /// <summary>List providers with pagination and filters.</summary>
    [HttpGet]
    public async Task<IActionResult> GetProviders(
        [FromQuery] int page = 1, [FromQuery] int limit = 20,
        [FromQuery] string? status = null, [FromQuery] string? specialty = null)
    {
        page = Math.Max(1, page);
        limit = Math.Clamp(limit, 1, 100);

        var query = _db.Providers.AsQueryable();
        if (!string.IsNullOrEmpty(status)) query = query.Where(p => p.Status == status);
        if (!string.IsNullOrEmpty(specialty)) query = query.Where(p => p.SpecialtyGroup == specialty);

        var total = await query.CountAsync();
        var providers = await query
            .OrderBy(p => p.LastName).ThenBy(p => p.FirstName)
            .Skip((page - 1) * limit).Take(limit)
            .Select(p => new ProviderDto
            {
                Id = p.Id, Npi = p.Npi, EntityType = p.EntityType,
                FirstName = p.FirstName, LastName = p.LastName, Credentials = p.Credentials,
                OrganizationName = p.OrganizationName, SexCode = p.SexCode,
                SpecialtyGroup = p.SpecialtyGroup, City = p.City, State = p.State,
                Zip = p.Zip, Phone = p.Phone, Status = p.Status,
                HasApprovedImage = p.HasApprovedImage,
                HasPrompt = p.ImagePrompts.Count(ip => ip.Status == "approved"),
                ImageCount = p.ProviderImages.Count(pi => pi.Status == "approved" || pi.Status == "published"),
            })
            .ToListAsync();

        return Ok(new
        {
            providers,
            pagination = new PaginationInfo { Page = page, Limit = limit, Total = total, TotalPages = (int)Math.Ceiling(total / (double)limit) },
        });
    }

    /// <summary>Update a provider's information.</summary>
    [HttpPut("{npi}")]
    public async Task<IActionResult> UpdateProvider(string npi, [FromBody] ProviderUpdateRequest request)
    {
        var provider = await _db.Providers.FirstOrDefaultAsync(p => p.Npi == npi);
        if (provider == null) return NotFound(new { error = "Provider not found" });

        if (request.FirstName != null) provider.FirstName = request.FirstName;
        if (request.LastName != null) provider.LastName = request.LastName;
        if (request.Credentials != null) provider.Credentials = request.Credentials;
        if (request.Phone != null) provider.Phone = request.Phone;
        if (request.SpecialtyGroup != null) provider.SpecialtyGroup = request.SpecialtyGroup;
        if (request.Status != null) provider.Status = request.Status;

        await _db.SaveChangesAsync();
        return Ok(new { provider });
    }

    /// <summary>Deactivate a provider (soft delete).</summary>
    [HttpDelete("{npi}")]
    public async Task<IActionResult> DeactivateProvider(string npi)
    {
        var provider = await _db.Providers.FirstOrDefaultAsync(p => p.Npi == npi);
        if (provider == null) return NotFound(new { error = "Provider not found" });

        provider.Status = "inactive";
        await _db.SaveChangesAsync();
        return Ok(new { message = "Provider deactivated", npi });
    }

    /// <summary>Publish all approved providers to the public directory.</summary>
    [HttpPost("publish")]
    public async Task<IActionResult> PublishProviders()
    {
        // Find providers with approved images
        var npisWithImages = await _db.ProviderImages
            .Where(pi => pi.Status == "approved")
            .Select(pi => pi.Npi)
            .Distinct()
            .ToListAsync();

        var published = await _db.Providers
            .Where(p => npisWithImages.Contains(p.Npi) && p.Status != "inactive")
            .ToListAsync();

        foreach (var p in published)
            p.Status = "published";

        // Update images to published
        var images = await _db.ProviderImages
            .Where(pi => npisWithImages.Contains(pi.Npi) && pi.Status == "approved")
            .ToListAsync();

        foreach (var img in images)
            img.Status = "published";

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = GetUserId(),
            Action = "publish_providers",
            EntityType = "provider",
            Details = JsonSerializer.Serialize(new { count = published.Count }),
        });

        await _db.SaveChangesAsync();
        return Ok(new { message = $"{published.Count} providers published", npis = published.Select(p => p.Npi) });
    }

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
}
