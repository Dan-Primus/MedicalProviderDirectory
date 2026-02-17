using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MedicalProviderDirectory.Core.Models;

[Table("ImagePrompts")]
public class ImagePrompt
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(10)]
    public string Npi { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Template { get; set; } = "friendly_cartoon_v1";

    [MaxLength(50)]
    public string? SpecialtyGroup { get; set; }

    [Required]
    public string PromptText { get; set; } = string.Empty;

    public string? NegativePrompt { get; set; }

    public string? Metadata { get; set; } // JSON string

    [MaxLength(20)]
    public string Status { get; set; } = "pending"; // pending, approved, rejected, edited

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
