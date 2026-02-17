using MedicalProviderDirectory.Core.Models;
using System.Text.Json;

namespace MedicalProviderDirectory.Core.Services;

/// <summary>
/// Generates AI image prompts for providers based on their specialty, gender, and role.
/// Uses the "Friendly Cartoon" template.
/// </summary>
public class PromptGeneratorService
{
    public record PromptResult(
        string Npi, string Template, string SpecialtyGroup,
        string PromptText, string NegativePrompt, string Metadata);

    public PromptResult GeneratePrompt(Provider provider)
    {
        var specialty = TaxonomyMapper.GetSpecialtyInfo(provider.SpecialtyGroup);
        var gender = MapGender(provider.SexCode);
        var role = GetRoleDescription(provider);

        var promptText = BuildPositivePrompt(gender, role, specialty);
        var negativePrompt = BuildNegativePrompt();
        var metadata = JsonSerializer.Serialize(new
        {
            gender,
            role,
            specialtyName = specialty.Name,
            providerName = provider.DisplayName,
        });

        return new PromptResult(
            provider.Npi,
            "friendly_cartoon_v1",
            provider.SpecialtyGroup,
            promptText,
            negativePrompt,
            metadata);
    }

    public List<PromptResult> GeneratePromptsBatch(IEnumerable<Provider> providers)
        => providers.Select(GeneratePrompt).ToList();

    private static string MapGender(string? sexCode) => sexCode?.ToUpper() switch
    {
        "M" => "male",
        "F" => "female",
        _ => "gender-neutral",
    };

    private static string GetRoleDescription(Provider provider)
    {
        if (provider.EntityType == 2) return "healthcare facility";

        return provider.SpecialtyGroup switch
        {
            "PRIMARY_CARE" => "family doctor",
            "PEDIATRICS" => "pediatrician",
            "OBGYN" => "women's health specialist",
            "SURGERY_ORTHO" => "surgeon",
            "CARDIOLOGY" => "cardiologist",
            "MENTAL_HEALTH" => "therapist",
            "DENTISTRY" => "dentist",
            "PHYSICAL_THERAPY" => "physical therapist",
            "RADIOLOGY" => "radiologist",
            "NURSING" => "nurse",
            "PHARMACY" => "pharmacist",
            "EMERGENCY" => "emergency physician",
            _ => "healthcare provider",
        };
    }

    private static string BuildPositivePrompt(
        string gender, string role, TaxonomyMapper.SpecialtyGroupInfo specialty)
    {
        var genderDesc = gender == "gender-neutral" ? "" : $"{gender} ";

        var parts = new List<string>
        {
            $"Simple cartoon illustration of a warm {genderDesc}{role}",
            $"in a {specialty.Setting},",
            "wearing appropriate professional attire,",
        };

        if (!string.IsNullOrEmpty(specialty.Props))
            parts.Add($"with {specialty.Props},");

        parts.AddRange(new[]
        {
            $"{specialty.Colors} color palette,",
            $"{specialty.Mood},",
            "cartoon style with cheerful colors,",
            "very approachable and non-threatening,",
            "professional healthcare setting,",
            "simple clean background,",
            "friendly smile, welcoming body language",
        });

        return string.Join(" ", parts);
    }

    private static string BuildNegativePrompt()
    {
        return string.Join(", ", new[]
        {
            "unprofessional", "scary", "intimidating", "overly complex",
            "photographic", "realistic photograph", "named individuals",
            "copyrighted characters", "violent", "graphic medical procedures",
            "blood", "needles in use", "distressed patients",
            "dark or gloomy", "cluttered background", "text or watermarks",
        });
    }
}
