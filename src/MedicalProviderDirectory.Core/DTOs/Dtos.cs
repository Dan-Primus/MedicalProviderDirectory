namespace MedicalProviderDirectory.Core.DTOs;

// --- Auth ---
public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class LoginResponse
{
    public string Message { get; set; } = "Login successful";
    public UserDto User { get; set; } = null!;
    public string Token { get; set; } = string.Empty;
}

public class UserDto
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? Name { get; set; }
}

// --- Providers ---
public class ProviderDto
{
    public int Id { get; set; }
    public string Npi { get; set; } = string.Empty;
    public int EntityType { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Credentials { get; set; }
    public string? OrganizationName { get; set; }
    public string? SexCode { get; set; }
    public string? SpecialtyGroup { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? Zip { get; set; }
    public string? Phone { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool HasApprovedImage { get; set; }
    public string? ImagePath { get; set; }
    public string? ImageFileName { get; set; }
    public int HasPrompt { get; set; }
    public int ImageCount { get; set; }
}

public class ProviderUpdateRequest
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Credentials { get; set; }
    public string? Phone { get; set; }
    public string? SpecialtyGroup { get; set; }
    public string? Status { get; set; }
}

// --- CSV Upload ---
public class CsvUploadResult
{
    public string Message { get; set; } = string.Empty;
    public CsvUploadSummary Summary { get; set; } = new();
    public List<CsvError> Errors { get; set; } = new();
}

public class CsvUploadSummary
{
    public int TotalRows { get; set; }
    public int Parsed { get; set; }
    public int Inserted { get; set; }
    public int Updated { get; set; }
    public int Errors { get; set; }
}

public class CsvError
{
    public int Row { get; set; }
    public string Error { get; set; } = string.Empty;
}

// --- Prompts ---
public class PromptDto
{
    public int Id { get; set; }
    public string Npi { get; set; } = string.Empty;
    public string? Template { get; set; }
    public string? SpecialtyGroup { get; set; }
    public string PromptText { get; set; } = string.Empty;
    public string? NegativePrompt { get; set; }
    public string? Metadata { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }

    // Provider info
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Credentials { get; set; }
    public string? OrganizationName { get; set; }
    public int EntityType { get; set; }
    public string? SexCode { get; set; }
}

public class PromptEditRequest
{
    public string PromptText { get; set; } = string.Empty;
    public string? NegativePrompt { get; set; }
}

public class PromptRejectRequest
{
    public string? Notes { get; set; }
}

// --- Images ---
public class ImageDto
{
    public int Id { get; set; }
    public string Npi { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string? OriginalFileName { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public long? FileSize { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }

    // Provider info
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Credentials { get; set; }
    public string? SpecialtyGroup { get; set; }
    public string? OrganizationName { get; set; }
    public int EntityType { get; set; }
}

public class ImageUploadResult
{
    public string Message { get; set; } = string.Empty;
    public int Matched { get; set; }
    public int Unmatched { get; set; }
    public List<ImageUploadError> Errors { get; set; } = new();
}

public class ImageUploadError
{
    public string File { get; set; } = string.Empty;
    public string Error { get; set; } = string.Empty;
}

public class ImageRejectRequest
{
    public string? Notes { get; set; }
}

// --- Dashboard ---
public class DashboardResponse
{
    public DashboardStats Providers { get; set; } = new();
    public DashboardStats Prompts { get; set; } = new();
    public DashboardStats Images { get; set; } = new();
    public List<AuditLogDto> RecentActivity { get; set; } = new();
}

public class DashboardStats
{
    public int Total { get; set; }
    public int Active { get; set; }
    public int Published { get; set; }
    public int Inactive { get; set; }
    public int Pending { get; set; }
    public int Approved { get; set; }
    public int Rejected { get; set; }
    public int WithImages { get; set; }
}

public class AuditLogDto
{
    public string Action { get; set; } = string.Empty;
    public string? EntityType { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; }
}

// --- Pagination ---
public class PaginatedResponse<T>
{
    public List<T> Items { get; set; } = new();
    public PaginationInfo Pagination { get; set; } = new();
}

public class PaginationInfo
{
    public int Page { get; set; }
    public int Limit { get; set; }
    public int Total { get; set; }
    public int TotalPages { get; set; }
}

// --- Public ---
public class PublicStatsResponse
{
    public int Providers { get; set; }
    public int Specialties { get; set; }
    public int States { get; set; }
}

public class SpecialtyDto
{
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Icon { get; set; }
    public int ProviderCount { get; set; }
}

// --- Generate Prompts ---
public class GeneratePromptsRequest
{
    public List<string>? Npis { get; set; }
}

public class GeneratePromptsResponse
{
    public string Message { get; set; } = string.Empty;
    public int Generated { get; set; }
}
