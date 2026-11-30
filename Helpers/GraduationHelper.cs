namespace STI_VoterSystem.Helpers;

public static class GraduationHelper
{
    /// <summary>
    /// A student is treated as graduating when the year level is the final year
    /// (4th/5th year) or is explicitly marked as graduated/graduating.
    /// </summary>
    public static bool IsGraduatingYearLevel(string? yearLevel)
    {
        if (string.IsNullOrWhiteSpace(yearLevel))
            return false;

        var value = yearLevel.Trim();
        var compact = new string(value.Where(c => !char.IsWhiteSpace(c)).ToArray());

        if (value.Contains("grad", StringComparison.OrdinalIgnoreCase))
            return true;

        if (value.Contains("fourth", StringComparison.OrdinalIgnoreCase)
            || value.Contains("fifth", StringComparison.OrdinalIgnoreCase)
            || value.Contains("twelfth", StringComparison.OrdinalIgnoreCase))
            return true;

        // Senior high graduates (Grade 12) and final college years (4th/5th).
        if (compact.Equals("12", StringComparison.OrdinalIgnoreCase)
            || compact.StartsWith("12Y", StringComparison.OrdinalIgnoreCase)
            || compact.StartsWith("grade12", StringComparison.OrdinalIgnoreCase)
            || compact.Contains("12th", StringComparison.OrdinalIgnoreCase))
            return true;

        return value.StartsWith("4", StringComparison.Ordinal)
            || value.StartsWith("5", StringComparison.Ordinal);
    }
}
