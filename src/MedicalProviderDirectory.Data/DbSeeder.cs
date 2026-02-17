using Microsoft.EntityFrameworkCore;
using MedicalProviderDirectory.Core.Models;
using MedicalProviderDirectory.Core.Services;

namespace MedicalProviderDirectory.Data;

/// <summary>
/// Seeds the database with initial admin user, specialties, and default settings.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, string adminEmail, string adminPasswordHash)
    {
        // 1. Create admin user
        var existing = await db.Users.FirstOrDefaultAsync(u => u.Email == adminEmail);
        if (existing == null)
        {
            db.Users.Add(new User
            {
                Email = adminEmail,
                PasswordHash = adminPasswordHash,
                Role = "super_admin",
                Name = "System Admin",
            });
        }
        else
        {
            existing.PasswordHash = adminPasswordHash;
        }

        // 2. Seed specialties
        foreach (var (key, info) in TaxonomyMapper.SpecialtyGroups)
        {
            var spec = await db.Specialties.FirstOrDefaultAsync(s => s.Key == key);
            if (spec == null)
            {
                db.Specialties.Add(new Specialty
                {
                    Key = key,
                    Name = info.Name,
                    Description = info.Description,
                    Icon = info.Icon,
                    Setting = info.Setting,
                    Props = info.Props,
                    Colors = info.Colors,
                    Mood = info.Mood,
                });
            }
            else
            {
                spec.Name = info.Name;
                spec.Description = info.Description;
                spec.Icon = info.Icon;
                spec.Setting = info.Setting;
                spec.Props = info.Props;
                spec.Colors = info.Colors;
                spec.Mood = info.Mood;
            }
        }

        // 3. Seed default settings
        var defaults = new Dictionary<string, (string Value, string Desc)>
        {
            ["image_target_width"] = ("400", "Target width for processed images"),
            ["image_target_height"] = ("300", "Target height for processed images"),
            ["prompt_template"] = ("friendly_cartoon_v1", "Default prompt template"),
            ["items_per_page"] = ("20", "Default pagination size"),
        };

        foreach (var (settingKey, (value, desc)) in defaults)
        {
            var s = await db.Settings.FindAsync(settingKey);
            if (s == null)
                db.Settings.Add(new Setting { Key = settingKey, Value = value, Description = desc });
            else
                s.Value = value;
        }

        await db.SaveChangesAsync();
    }
}
