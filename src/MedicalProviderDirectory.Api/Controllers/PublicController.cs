using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MedicalProviderDirectory.Core.DTOs;
using MedicalProviderDirectory.Core.Services;
using MedicalProviderDirectory.Data;

namespace MedicalProviderDirectory.Api.Controllers;

[ApiController]
[Route("api/public")]
public class PublicController : ControllerBase
{
    private readonly AppDbContext _db;

    public PublicController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>List published providers with optional filters.</summary>
    [HttpGet("providers")]
    public async Task<IActionResult> GetProviders(
        [FromQuery] int page = 1, [FromQuery] int limit = 20,
        [FromQuery] string? specialty = null, [FromQuery] string? state = null, [FromQuery] string? city = null)
    {
        page = Math.Max(1, page);
        limit = Math.Clamp(limit, 1, 100);

        var query = _db.Providers.Where(p => p.Status == "published");

        if (!string.IsNullOrEmpty(specialty))
            query = query.Where(p => p.SpecialtyGroup == specialty);
        if (!string.IsNullOrEmpty(state))
            query = query.Where(p => p.State == state.ToUpper());
        if (!string.IsNullOrEmpty(city))
            query = query.Where(p => p.City != null && p.City.ToLower() == city.ToLower());

        var total = await query.CountAsync();
        var providers = await query
            .OrderBy(p => p.LastName).ThenBy(p => p.FirstName)
            .Skip((page - 1) * limit).Take(limit)
            .Select(p => new ProviderDto
            {
                Npi = p.Npi, EntityType = p.EntityType,
                FirstName = p.FirstName, LastName = p.LastName, Credentials = p.Credentials,
                OrganizationName = p.OrganizationName, SexCode = p.SexCode,
                SpecialtyGroup = p.SpecialtyGroup, City = p.City, State = p.State,
                Zip = p.Zip, Phone = p.Phone, Status = p.Status,
                ImagePath = p.ProviderImages
                    .Where(pi => pi.Status == "published" && pi.IsPrimary)
                    .Select(pi => pi.FilePath).FirstOrDefault(),
                ImageFileName = p.ProviderImages
                    .Where(pi => pi.Status == "published" && pi.IsPrimary)
                    .Select(pi => pi.FileName).FirstOrDefault(),
            })
            .ToListAsync();

        return Ok(new
        {
            providers,
            pagination = new PaginationInfo { Page = page, Limit = limit, Total = total, TotalPages = (int)Math.Ceiling(total / (double)limit) },
        });
    }

    /// <summary>Get a single published provider by NPI.</summary>
    [HttpGet("providers/{npi}")]
    public async Task<IActionResult> GetProvider(string npi)
    {
        var provider = await _db.Providers
            .Where(p => p.Npi == npi && p.Status == "published")
            .Select(p => new ProviderDto
            {
                Npi = p.Npi, EntityType = p.EntityType,
                FirstName = p.FirstName, LastName = p.LastName, Credentials = p.Credentials,
                OrganizationName = p.OrganizationName, SexCode = p.SexCode,
                SpecialtyGroup = p.SpecialtyGroup, City = p.City, State = p.State,
                Zip = p.Zip, Phone = p.Phone, Status = p.Status,
                ImagePath = p.ProviderImages
                    .Where(pi => pi.Status == "published" && pi.IsPrimary)
                    .Select(pi => pi.FilePath).FirstOrDefault(),
            })
            .FirstOrDefaultAsync();

        if (provider == null) return NotFound(new { error = "Provider not found" });
        return Ok(new { provider });
    }

    /// <summary>List specialty groups with provider counts.</summary>
    [HttpGet("specialties")]
    public async Task<IActionResult> GetSpecialties()
    {
        var dbSpecs = await _db.Specialties
            .Select(s => new
            {
                s.Key, s.Name, s.Description, s.Icon,
                ProviderCount = _db.Providers.Count(p => p.SpecialtyGroup == s.Key && p.Status == "published"),
            })
            .OrderBy(s => s.Name)
            .ToListAsync();

        var specialties = dbSpecs.Select(s => new SpecialtyDto
        {
            Key = s.Key, Name = s.Name, Description = s.Description, Icon = s.Icon,
            ProviderCount = s.ProviderCount,
        }).ToList();

        return Ok(new { specialties });
    }

    /// <summary>Full-text search across published providers.</summary>
    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? q = null, [FromQuery] int page = 1, [FromQuery] int limit = 20)
    {
        if (string.IsNullOrWhiteSpace(q))
            return Ok(new { providers = new List<ProviderDto>(), total = 0 });

        page = Math.Max(1, page);
        limit = Math.Clamp(limit, 1, 100);
        var searchTerm = q.Trim().ToLower();

        var query = _db.Providers.Where(p =>
            p.Status == "published" && (
                (p.FirstName != null && p.FirstName.ToLower().Contains(searchTerm)) ||
                p.LastName.ToLower().Contains(searchTerm) ||
                (p.OrganizationName != null && p.OrganizationName.ToLower().Contains(searchTerm)) ||
                (p.SpecialtyGroup != null && p.SpecialtyGroup.ToLower().Contains(searchTerm)) ||
                (p.City != null && p.City.ToLower().Contains(searchTerm)) ||
                (p.State != null && p.State.ToLower().Contains(searchTerm))
            ));

        var total = await query.CountAsync();
        var providers = await query
            .OrderBy(p => p.LastName).ThenBy(p => p.FirstName)
            .Skip((page - 1) * limit).Take(limit)
            .Select(p => new ProviderDto
            {
                Npi = p.Npi, EntityType = p.EntityType,
                FirstName = p.FirstName, LastName = p.LastName, Credentials = p.Credentials,
                OrganizationName = p.OrganizationName, SpecialtyGroup = p.SpecialtyGroup,
                City = p.City, State = p.State, Zip = p.Zip, Phone = p.Phone,
                ImagePath = p.ProviderImages
                    .Where(pi => pi.Status == "published" && pi.IsPrimary)
                    .Select(pi => pi.FilePath).FirstOrDefault(),
            })
            .ToListAsync();

        return Ok(new
        {
            providers,
            pagination = new PaginationInfo { Page = page, Limit = limit, Total = total, TotalPages = (int)Math.Ceiling(total / (double)limit) },
        });
    }

    /// <summary>Public stats for directory header.</summary>
    [HttpGet("stats")]
    public async Task<IActionResult> Stats()
    {
        var stats = new PublicStatsResponse
        {
            Providers = await _db.Providers.CountAsync(p => p.Status == "published"),
            Specialties = await _db.Providers.Where(p => p.Status == "published")
                .Select(p => p.SpecialtyGroup).Distinct().CountAsync(),
            States = await _db.Providers.Where(p => p.Status == "published" && p.State != null)
                .Select(p => p.State).Distinct().CountAsync(),
        };
        return Ok(stats);
    }
}
