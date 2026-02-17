using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MedicalProviderDirectory.Core.DTOs;
using MedicalProviderDirectory.Data;

namespace MedicalProviderDirectory.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _db;

    public DashboardController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Admin dashboard overview stats.</summary>
    [HttpGet]
    public async Task<IActionResult> GetDashboard()
    {
        var providerStats = new DashboardStats
        {
            Total = await _db.Providers.CountAsync(),
            Active = await _db.Providers.CountAsync(p => p.Status == "active"),
            Published = await _db.Providers.CountAsync(p => p.Status == "published"),
            Inactive = await _db.Providers.CountAsync(p => p.Status == "inactive"),
            WithImages = await _db.Providers.CountAsync(p => p.HasApprovedImage),
        };

        var promptStats = new DashboardStats
        {
            Total = await _db.ImagePrompts.CountAsync(),
            Pending = await _db.ImagePrompts.CountAsync(ip => ip.Status == "pending"),
            Approved = await _db.ImagePrompts.CountAsync(ip => ip.Status == "approved"),
            Rejected = await _db.ImagePrompts.CountAsync(ip => ip.Status == "rejected"),
        };

        var imageStats = new DashboardStats
        {
            Total = await _db.ProviderImages.CountAsync(),
            Pending = await _db.ProviderImages.CountAsync(pi => pi.Status == "pending"),
            Approved = await _db.ProviderImages.CountAsync(pi => pi.Status == "approved"),
            Published = await _db.ProviderImages.CountAsync(pi => pi.Status == "published"),
            Rejected = await _db.ProviderImages.CountAsync(pi => pi.Status == "rejected"),
        };

        var recentActivity = await _db.AuditLogs
            .OrderByDescending(a => a.CreatedAt)
            .Take(10)
            .Select(a => new AuditLogDto
            {
                Action = a.Action,
                EntityType = a.EntityType,
                Details = a.Details,
                CreatedAt = a.CreatedAt,
            })
            .ToListAsync();

        return Ok(new DashboardResponse
        {
            Providers = providerStats,
            Prompts = promptStats,
            Images = imageStats,
            RecentActivity = recentActivity,
        });
    }
}
