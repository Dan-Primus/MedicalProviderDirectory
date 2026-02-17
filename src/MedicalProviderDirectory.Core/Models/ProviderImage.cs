using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MedicalProviderDirectory.Core.Models;

[Table("ProviderImages")]
public class ProviderImage
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(10)]
    public string Npi { get; set; } = string.Empty;

    [Required, MaxLength(255)]
    public string FileName { get; set; } = string.Empty;

    [MaxLength(255)]
    public string? OriginalFileName { get; set; }

    [Required, MaxLength(500)]
    public string FilePath { get; set; } = string.Empty;

    public long? FileSize { get; set; }

    [MaxLength(50)]
    public string? MimeType { get; set; }

    public int? Width { get; set; }
    public int? Height { get; set; }

    [MaxLength(20)]
    public string Status { get; set; } = "pending"; // pending, approved, rejected, published

    public bool IsPrimary { get; set; } = false;

    public int? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    [ForeignKey("Npi")]
    public Provider? Provider { get; set; }

    [ForeignKey("ReviewedBy")]
    public User? Reviewer { get; set; }
}
