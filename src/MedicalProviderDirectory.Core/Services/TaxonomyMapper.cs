namespace MedicalProviderDirectory.Core.Services;

/// <summary>
/// Maps NPPES taxonomy codes to specialty groups.
/// Each group has visual context for AI image prompt generation.
/// </summary>
public static class TaxonomyMapper
{
    public record SpecialtyGroupInfo(
        string Key, string Name, string Description, string Icon,
        string Setting, string Props, string Colors, string Mood);

    public static readonly Dictionary<string, SpecialtyGroupInfo> SpecialtyGroups = new()
    {
        //["PRIMARY_CARE"] = new("PRIMARY_CARE", "Primary Care",
        //    "Family doctors, internal medicine, general practice", "🩺",
        //    "warm family clinic exam room",
        //    "stethoscope, blood pressure cuff, family photos on wall",
        //    "warm greens and earth tones",
        //    "welcoming, trusted family doctor feel"),

        ["PRIMARY_CARE"] = new("PRIMARY_CARE", "Primary Care",
            "Family doctors, internal medicine, general practice", "🩺",
            "warm family clinic exam room",
            "",
            "warm greens and earth tones",
            "welcoming, trusted family doctor feel"),

        ["PEDIATRICS"] = new("PEDIATRICS", "Pediatrics",
            "Children's doctors", "👶",
            "bright colorful children's exam room",
            "fun stethoscope, toys, children's artwork on walls, growth chart, stuffed animal",
            "bright sky blue, cheerful primary colors",
            "playful, gentle, child-friendly"),

        ["OBGYN"] = new("OBGYN", "Women's Health",
            "OB/GYN, women's health specialists", "🤰",
            "modern comfortable women's health clinic",
            "ultrasound machine in background, soft lighting, plant",
            "soft pinks, lavender, calming tones",
            "caring, supportive, empowering"),

        ["SURGERY_ORTHO"] = new("SURGERY_ORTHO", "Surgery & Orthopedics",
            "Surgeons, orthopedic surgeons", "🔬",
            "modern surgical consultation office",
            "anatomical models, X-ray images on lightbox, medical reference books",
            "professional blues, clean whites",
            "confident, skilled, reassuring"),

        ["CARDIOLOGY"] = new("CARDIOLOGY", "Cardiology",
            "Heart specialists", "❤️",
            "cardiology consultation room",
            "heart model, EKG machine, heart monitor display",
            "deep reds, professional navy",
            "expert, caring, attentive"),

        ["MENTAL_HEALTH"] = new("MENTAL_HEALTH", "Mental Health",
            "Psychiatrists, therapists, counselors", "🧠",
            "warm comfortable therapy office",
            "comfortable chairs, soft lighting, bookshelf, plant, peaceful artwork",
            "calming greens, warm earth tones, soft blues",
            "calm, empathetic, safe, non-judgmental"),

        ["DENTISTRY"] = new("DENTISTRY", "Dentistry",
            "Dentists, dental hygienists", "🦷",
            "modern friendly dental office",
            "dental mirror, tooth model, bright overhead light, dental chair",
            "clean whites, fresh mint greens",
            "friendly, gentle, modern, clean"),

        ["PHYSICAL_THERAPY"] = new("PHYSICAL_THERAPY", "Physical Therapy",
            "Physical therapists, occupational therapists", "🏃",
            "bright physical therapy gym",
            "exercise bands, therapy ball, mat, balance equipment",
            "energetic oranges, active blues",
            "encouraging, active, supportive, motivating"),

        ["RADIOLOGY"] = new("RADIOLOGY", "Radiology",
            "Radiologists, imaging technologists", "📡",
            "modern radiology reading room",
            "multiple screens with X-ray images, darkened room, medical imaging displays",
            "cool blues, tech grays, screen glow",
            "analytical, precise, technical expertise"),

        ["NURSING"] = new("NURSING", "Nursing",
            "Nurse practitioners, RNs, CNSs", "👩‍⚕️",
            "hospital nursing station or clinic room",
            "clipboard, stethoscope, medication cart, patient chart",
            "caring blues, compassionate purples",
            "compassionate, dedicated, hands-on care"),

        ["PHARMACY"] = new("PHARMACY", "Pharmacy",
            "Pharmacists", "💊",
            "modern pharmacy counter",
            "prescription bottles, medication shelves, computer, pill counter",
            "professional whites, pharmacy greens",
            "knowledgeable, careful, helpful, accessible"),

        ["EMERGENCY"] = new("EMERGENCY", "Emergency Medicine",
            "Emergency medicine physicians", "🚑",
            "emergency department entrance or triage area",
            "medical equipment, scrubs, emergency signage",
            "urgent reds, clinical whites, alert yellows",
            "ready, capable, calm under pressure"),

        ["ORGANIZATION"] = new("ORGANIZATION", "Healthcare Organization",
            "Healthcare facilities, medical groups", "🏥",
            "modern healthcare facility exterior or lobby",
            "building facade, reception desk, welcome area, directory board",
            "professional blues, trust-building greens",
            "professional, welcoming, institutional trust"),
    };

    // Taxonomy code prefix → specialty group mapping
    private static readonly Dictionary<string, string> TaxonomyPrefixMap = new()
    {
        // PRIMARY_CARE
        ["207Q"] = "PRIMARY_CARE",
        ["207R"] = "PRIMARY_CARE",
        ["208D"] = "PRIMARY_CARE",
        ["363L"] = "PRIMARY_CARE",
        ["363A"] = "PRIMARY_CARE",

        // PEDIATRICS
        ["2080"] = "PEDIATRICS",
        ["208100"] = "PEDIATRICS",

        // OBGYN
        ["207V"] = "OBGYN",
        ["174400000X"] = "OBGYN",

        // SURGERY & ORTHO
        ["207X"] = "SURGERY_ORTHO",
        ["208600"] = "SURGERY_ORTHO",
        ["2086"] = "SURGERY_ORTHO",
        ["204C"] = "SURGERY_ORTHO",

        // CARDIOLOGY
        ["207RC"] = "CARDIOLOGY",
        ["2080P0205X"] = "CARDIOLOGY",

        // MENTAL HEALTH
        ["2084"] = "MENTAL_HEALTH",
        ["101Y"] = "MENTAL_HEALTH",
        ["1041"] = "MENTAL_HEALTH",
        ["103T"] = "MENTAL_HEALTH",
        ["106H"] = "MENTAL_HEALTH",

        // DENTISTRY
        ["1223"] = "DENTISTRY",
        ["122300000X"] = "DENTISTRY",
        ["1240"] = "DENTISTRY",
        ["124Q"] = "DENTISTRY",

        // PHYSICAL THERAPY
        ["225100000X"] = "PHYSICAL_THERAPY",
        ["2251"] = "PHYSICAL_THERAPY",
        ["225X"] = "PHYSICAL_THERAPY",
        ["2255"] = "PHYSICAL_THERAPY",

        // RADIOLOGY
        ["2085"] = "RADIOLOGY",
        ["247100000X"] = "RADIOLOGY",

        // NURSING
        ["163W"] = "NURSING",
        ["364S"] = "NURSING",
        ["367A"] = "NURSING",
        ["367H"] = "NURSING",

        // PHARMACY
        ["1835"] = "PHARMACY",
        ["183500000X"] = "PHARMACY",

        // EMERGENCY
        ["207P"] = "EMERGENCY",
    };

    /// <summary>
    /// Map a taxonomy code to a specialty group key.
    /// Tries progressively shorter prefixes for flexible matching.
    /// </summary>
    public static string MapToSpecialty(string? taxonomyCode)
    {
        if (string.IsNullOrWhiteSpace(taxonomyCode))
            return "PRIMARY_CARE";

        var code = taxonomyCode.Trim();

        // Try exact match
        if (TaxonomyPrefixMap.TryGetValue(code, out var exact))
            return exact;

        // Try progressively shorter prefixes (10, 8, 6, 4 chars)
        for (int len = Math.Min(10, code.Length); len >= 4; len--)
        {
            var prefix = code[..len];
            if (TaxonomyPrefixMap.TryGetValue(prefix, out var match))
                return match;
        }

        return "PRIMARY_CARE";
    }

    /// <summary>
    /// Get full specialty group info for a given group key.
    /// </summary>
    public static SpecialtyGroupInfo GetSpecialtyInfo(string groupKey)
    {
        return SpecialtyGroups.GetValueOrDefault(groupKey, SpecialtyGroups["PRIMARY_CARE"]);
    }
}
