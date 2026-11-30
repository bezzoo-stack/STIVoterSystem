using System.Text.RegularExpressions;

namespace STI_VoterSystem.Helpers;

/// <summary>
/// Produces the canonical form used to match names against the official
/// student master list: trimmed, uppercase, collapsed spaces and no space
/// after the comma. Accented characters (e.g. Ñ) are preserved.
/// </summary>
public static class StudentNameNormalizer
{
    public static string Normalize(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return string.Empty;

        var normalized = Regex.Replace(name.Trim(), @"\s+", " ");
        normalized = Regex.Replace(normalized, @"\s*,\s*", ",");

        return normalized.ToUpperInvariant();
    }
}
