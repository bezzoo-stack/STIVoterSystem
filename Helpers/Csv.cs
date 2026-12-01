using System.Buffers;
using System.Text;

namespace STI_VoterSystem.Helpers;

/// <summary>
/// Small helpers for producing RFC 4180 style CSV content. Values containing a
/// comma, quote or newline are wrapped in quotes with embedded quotes doubled.
/// The output is UTF-8 with a BOM so Excel opens accented names correctly.
/// </summary>
public static class Csv
{
    private static readonly SearchValues<char> SpecialChars = SearchValues.Create(",\"\r\n");

    public static string Escape(string? value)
    {
        value ??= string.Empty;

        if (value.AsSpan().IndexOfAny(SpecialChars) >= 0)
            return "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";

        return value;
    }

    public static string Row(params string?[] cells)
        => string.Join(",", cells.Select(Escape));

    public static byte[] ToUtf8(IEnumerable<string> lines)
    {
        var body = Encoding.UTF8.GetBytes(string.Join("\r\n", lines));
        var preamble = Encoding.UTF8.GetPreamble();

        var bytes = new byte[preamble.Length + body.Length];
        Buffer.BlockCopy(preamble, 0, bytes, 0, preamble.Length);
        Buffer.BlockCopy(body, 0, bytes, preamble.Length, body.Length);

        return bytes;
    }
}
