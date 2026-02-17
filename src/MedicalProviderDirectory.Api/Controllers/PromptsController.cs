using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MedicalProviderDirectory.Core.DTOs;
using MedicalProviderDirectory.Core.Models;
using MedicalProviderDirectory.Core.Services;
using MedicalProviderDirectory.Data;
using MedicalProviderDirectory.Api.Services;

namespace MedicalProviderDirectory.Api.Controllers;

[ApiController]
[Route("api/prompts")]
[Authorize]
public class PromptsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly PromptGeneratorService _promptGen;
    private readonly AiImageService _aiImageService;

    public PromptsController(AppDbContext db, PromptGeneratorService promptGen, AiImageService aiImageService)
    {
        _db = db;
        _promptGen = promptGen;
        _aiImageService = aiImageService;
    }

    /// <summary>Generate prompts for providers without them.</summary>
    [HttpPost("generate")]
    public async Task<IActionResult> Generate([FromBody] GeneratePromptsRequest? request)
    {
        IQueryable<Core.Models.Provider> query;

        if (request?.Npis?.Any() == true)
        {
            query = _db.Providers.Where(p => request.Npis.Contains(p.Npi) && p.Status != "inactive");
        }
        else
        {
            // All providers that don't have a prompt yet
            var npisWithPrompts = _db.ImagePrompts.Select(ip => ip.Npi).Distinct();
            query = _db.Providers.Where(p => !npisWithPrompts.Contains(p.Npi) && p.Status != "inactive");
        }

        var providers = await query.OrderBy(p => p.LastName).ToListAsync();

        if (providers.Count == 0)
            return Ok(new GeneratePromptsResponse { Message = "No providers need prompts", Generated = 0 });

        var prompts = _promptGen.GeneratePromptsBatch(providers);
        int generated = 0;

        foreach (var pr in prompts)
        {
            // Skip if prompt already exists for this NPI
            if (await _db.ImagePrompts.AnyAsync(ip => ip.Npi == pr.Npi))
                continue;

            _db.ImagePrompts.Add(new ImagePrompt
            {
                Npi = pr.Npi,
                Template = pr.Template,
                SpecialtyGroup = pr.SpecialtyGroup,
                PromptText = pr.PromptText,
                NegativePrompt = pr.NegativePrompt,
                Metadata = pr.Metadata,
                Status = "pending",
            });
            generated++;
        }

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = GetUserId(),
            Action = "generate_prompts",
            EntityType = "prompt",
            Details = JsonSerializer.Serialize(new { count = generated }),
        });

        await _db.SaveChangesAsync();
        return Ok(new GeneratePromptsResponse { Message = $"{generated} prompts generated", Generated = generated });
    }

    /// <summary>Delete all existing prompts, then generate new prompts.</summary>
    [HttpPost("regenerate")]
    public async Task<IActionResult> Regenerate([FromBody] GeneratePromptsRequest? request)
    {
        // Delete all existing prompts efficiently (EF Core ExecuteDeleteAsync)
        var deletedCount = await _db.ImagePrompts.ExecuteDeleteAsync();

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = GetUserId(),
            Action = "regenerate_prompts",
            EntityType = "prompt",
            Details = JsonSerializer.Serialize(new { deleted = deletedCount }),
        });

        // Persist deletion audit
        await _db.SaveChangesAsync();

        // Reuse Generate to create new prompts
        return await Generate(request);
    }

    /// <summary>Get prompts with optional status filter.</summary>
    [HttpGet]
    public async Task<IActionResult> GetPrompts(
        [FromQuery] string? status = null, [FromQuery] int page = 1, [FromQuery] int limit = 20)
    {
        page = Math.Max(1, page);
        limit = Math.Clamp(limit, 1, 100);

        var query = _db.ImagePrompts
            .Include(ip => ip.Provider)
            .AsQueryable();

        if (!string.IsNullOrEmpty(status))
            query = query.Where(ip => ip.Status == status);

        var total = await query.CountAsync();
        var prompts = await query
            .OrderByDescending(ip => ip.CreatedAt)
            .Skip((page - 1) * limit).Take(limit)
            .Select(ip => new PromptDto
            {
                Id = ip.Id, Npi = ip.Npi, Template = ip.Template,
                SpecialtyGroup = ip.SpecialtyGroup, PromptText = ip.PromptText,
                NegativePrompt = ip.NegativePrompt, Metadata = ip.Metadata,
                Status = ip.Status, Notes = ip.Notes, CreatedAt = ip.CreatedAt,
                FirstName = ip.Provider!.FirstName, LastName = ip.Provider.LastName,
                Credentials = ip.Provider.Credentials,
                OrganizationName = ip.Provider.OrganizationName,
                EntityType = ip.Provider.EntityType, SexCode = ip.Provider.SexCode,
            })
            .ToListAsync();

        return Ok(new
        {
            prompts,
            pagination = new PaginationInfo { Page = page, Limit = limit, Total = total, TotalPages = (int)Math.Ceiling(total / (double)limit) },
        });
    }

    /// <summary>Get pending prompts.</summary>
    [HttpGet("pending")]
    public Task<IActionResult> GetPending([FromQuery] int page = 1, [FromQuery] int limit = 20)
        => GetPrompts("pending", page, limit);

    /// <summary>Approve a prompt.</summary>
    [HttpPut("{id:int}/approve")]
    public async Task<IActionResult> Approve(int id)
    {
        var prompt = await _db.ImagePrompts.FindAsync(id);
        if (prompt == null) return NotFound(new { error = "Prompt not found" });

        prompt.Status = "approved";
        prompt.ReviewedBy = GetUserId();
        prompt.ReviewedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        // Attempt to generate an AI image for this approved prompt. If generation fails, return prompt with warning.
        try
        {
            var image = await _aiImageService.GenerateImageForPromptAsync(prompt);
            return Ok(new { prompt, image });
        }
        catch (Exception ex)
        {
            _db.AuditLogs.Add(new AuditLog
            {
                UserId = GetUserId(),
                Action = "ai_generate_failed",
                EntityType = "image",
                Details = JsonSerializer.Serialize(new { promptId = prompt.Id, error = ex.Message }),
            });
            await _db.SaveChangesAsync();
            return Ok(new { prompt, warning = "Image generation failed", error = ex.Message });
        }
    }

    /// <summary>Reject a prompt.</summary>
    [HttpPut("{id:int}/reject")]
    public async Task<IActionResult> Reject(int id, [FromBody] PromptRejectRequest? request)
    {
        var prompt = await _db.ImagePrompts.FindAsync(id);
        if (prompt == null) return NotFound(new { error = "Prompt not found" });

        prompt.Status = "rejected";
        prompt.ReviewedBy = GetUserId();
        prompt.ReviewedAt = DateTime.UtcNow;
        prompt.Notes = request?.Notes;
        await _db.SaveChangesAsync();
        return Ok(new { prompt });
    }

    /// <summary>Edit a prompt.</summary>
    [HttpPut("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id, [FromBody] PromptEditRequest request)
    {
        if (string.IsNullOrEmpty(request.PromptText))
            return BadRequest(new { error = "PromptText is required" });

        var prompt = await _db.ImagePrompts.FindAsync(id);
        if (prompt == null) return NotFound(new { error = "Prompt not found" });

        prompt.PromptText = request.PromptText;
        prompt.NegativePrompt = request.NegativePrompt;
        prompt.Status = "edited";
        prompt.ReviewedBy = GetUserId();
        prompt.ReviewedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(new { prompt });
    }

    /// <summary>Approve all pending prompts.</summary>
    [HttpPost("approve-all")]
    public async Task<IActionResult> ApproveAll()
    {
        var userId = GetUserId();
        var pending = await _db.ImagePrompts.Where(ip => ip.Status == "pending").ToListAsync();

        foreach (var p in pending)
        {
            p.Status = "approved";
            p.ReviewedBy = userId;
            p.ReviewedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        return Ok(new { message = $"{pending.Count} prompts approved", count = pending.Count });
    }

    private int GetUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
}
