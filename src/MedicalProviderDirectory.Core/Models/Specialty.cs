using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MedicalProviderDirectory.Core.Models;

[Table("Specialties")]
public class Specialty
{
    [Key]
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string Key { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    [MaxLength(10)]
    public string? Icon { get; set; }

    public string? Setting { get; set; }
    public string? Props { get; set; }
    public string? Colors { get; set; }
    public string? Mood { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
