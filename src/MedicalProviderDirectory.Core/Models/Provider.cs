using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MedicalProviderDirectory.Core.Models;

[Table("Providers")]
public class Provider
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(10)]
    public string Npi { get; set; } = string.Empty;

    public int EntityType { get; set; } = 1; // 1=Individual, 2=Organization

    [MaxLength(100)]
    public string? FirstName { get; set; }

    [MaxLength(100)]
    public string? MiddleName { get; set; }

    [Required, MaxLength(200)]
    public string LastName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Credentials { get; set; }

    [MaxLength(300)]
    public string? OrganizationName { get; set; }

    [MaxLength(1)]
    public string SexCode { get; set; } = "U";

    [MaxLength(20)]
    public string? TaxonomyCode { get; set; }

    [MaxLength(50)]
    public string SpecialtyGroup { get; set; } = "PRIMARY_CARE";

    [MaxLength(200)]
    public string? AddressLine1 { get; set; }

    [MaxLength(200)]
    public string? AddressLine2 { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(2)]
    public string? State { get; set; }

    [MaxLength(10)]
    public string? Zip { get; set; }

    [MaxLength(20)]
    public string? Phone { get; set; }

    [MaxLength(20)]
    public string Status { get; set; } = "active"; // active, inactive, published

    public bool HasApprovedImage { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ICollection<ImagePrompt> ImagePrompts { get; set; } = new List<ImagePrompt>();
    public ICollection<ProviderImage> ProviderImages { get; set; } = new List<ProviderImage>();

    [NotMapped]
    public string DisplayName => EntityType == 2
        ? (OrganizationName ?? LastName)
        : $"{FirstName} {LastName}".Trim();
}
