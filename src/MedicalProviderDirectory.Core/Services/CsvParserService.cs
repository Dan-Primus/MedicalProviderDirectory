using System.Globalization;
using System.Text.RegularExpressions;
using CsvHelper;
using CsvHelper.Configuration;
using MedicalProviderDirectory.Core.Models;

namespace MedicalProviderDirectory.Core.Services;

/// <summary>
/// Parses NPPES CSV files and extracts provider records.
/// </summary>
public class CsvParserService
{
    public record ParseResult(List<Provider> Providers, List<ParseError> Errors, int TotalRows);
    public record ParseError(int Row, string Error);

    public async Task<ParseResult> ParseNppesFileAsync(string filePath)
    {
        var providers = new List<Provider>();
        var errors = new List<ParseError>();
        int rowIndex = 0;

        using var reader = new StreamReader(filePath);
        using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            MissingFieldFound = null,
            HeaderValidated = null,
            BadDataFound = null,
            TrimOptions = TrimOptions.Trim,
        });

        await csv.ReadAsync();
        csv.ReadHeader();

        while (await csv.ReadAsync())
        {
            rowIndex++;
            try
            {
                var provider = ExtractProvider(csv, rowIndex);
                if (provider != null)
                    providers.Add(provider);
            }
            catch (Exception ex)
            {
                errors.Add(new ParseError(rowIndex, ex.Message));
            }
        }

        return new ParseResult(providers, errors, rowIndex);
    }

    private Provider? ExtractProvider(CsvReader csv, int rowIndex)
    {
        var npi = GetField(csv, "NPI")?.Trim();
        if (string.IsNullOrEmpty(npi) || npi.Length != 10)
            throw new Exception($"Invalid NPI at row {rowIndex}");

        var entityType = GetField(csv, "Entity Type Code") ?? "1";
        var isOrg = entityType == "2";

        string firstName = "", middleName = "", lastName, credentials = "", orgName = "";

        if (isOrg)
        {
            orgName = GetField(csv, "Provider Organization Name (Legal Business Name)") ?? "";
            lastName = orgName;
        }
        else
        {
            firstName = NormalizeCase(GetField(csv, "Provider First Name") ?? "");
            middleName = NormalizeCase(GetField(csv, "Provider Middle Name") ?? "");
            lastName = NormalizeCase(GetField(csv, "Provider Last Name (Legal Name)") ?? "");
            credentials = GetField(csv, "Provider Credential Text")?.Trim() ?? "";
        }

        var sexCode = (GetField(csv, "Provider Gender Code") ?? "U").ToUpper();
        var taxonomyCode = GetField(csv, "Healthcare Provider Taxonomy Code_1") ?? "";

        var address1 = GetField(csv, "Provider First Line Business Practice Location Address") ?? "";
        var address2 = GetField(csv, "Provider Second Line Business Practice Location Address") ?? "";
        var city = NormalizeCase(GetField(csv, "Provider Business Practice Location Address City Name") ?? "");
        var state = (GetField(csv, "Provider Business Practice Location Address State Name") ?? "").ToUpper();
        var zip = (GetField(csv, "Provider Business Practice Location Address Postal Code") ?? "");
        if (zip.Length > 5) zip = zip[..5];
        var phone = FormatPhone(GetField(csv, "Provider Business Practice Location Address Telephone Number") ?? "");

        var specialtyGroup = isOrg ? "ORGANIZATION" : TaxonomyMapper.MapToSpecialty(taxonomyCode);

        return new Provider
        {
            Npi = npi,
            EntityType = int.Parse(entityType),
            FirstName = firstName,
            MiddleName = middleName,
            LastName = lastName,
            Credentials = credentials,
            OrganizationName = isOrg ? orgName : null,
            SexCode = sexCode,
            TaxonomyCode = taxonomyCode.Trim(),
            SpecialtyGroup = specialtyGroup,
            AddressLine1 = address1.Trim(),
            AddressLine2 = address2.Trim(),
            City = city,
            State = state,
            Zip = zip,
            Phone = phone,
        };
    }

    private static string? GetField(CsvReader csv, string name)
    {
        try { return csv.GetField(name); }
        catch { return null; }
    }

    private static string NormalizeCase(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        return string.Join(" ", s.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => char.ToUpper(w[0]) + w[1..].ToLower()));
    }

    private static string FormatPhone(string phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return "";
        var digits = Regex.Replace(phone, @"\D", "");
        if (digits.Length == 10)
            return $"({digits[..3]}) {digits[3..6]}-{digits[6..]}";
        return phone.Trim();
    }
}
