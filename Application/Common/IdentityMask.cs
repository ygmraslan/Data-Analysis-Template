using System.Text.RegularExpressions;

namespace DataAnalysis.Application.Common;

/// <summary>Kimlik ve vergi numarasını kayıtlara açık yazmaz: 12345678901 → 123******01.</summary>
public static partial class IdentityMask
{
    [GeneratedRegex(@"(?<!\d)(\d{3})(\d{5,6})(\d{2})(?!\d)")]
    private static partial Regex Number();

    public static string Apply(string text) =>
        Number().Replace(text, m => m.Groups[1].Value + new string('*', m.Groups[2].Length) + m.Groups[3].Value);
}
