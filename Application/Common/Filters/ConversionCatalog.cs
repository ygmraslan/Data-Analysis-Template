namespace DataAnalysis.Application.Common.Filters;

/// <summary>
/// TEMPLATE: codes and limits of the conversion report. The cancellation types and sort keys
/// below are samples; map them to your own source values in the repository.
/// </summary>
public static class ConversionCatalog
{
    /// <summary>Poliçe adedinden düşülebilen iptal türü.</summary>
    public sealed record IptalTuru(string Kod, string Ad);

    public static readonly IReadOnlyList<IptalTuru> IptalTurleri =
    [
        new("FROM_START", "Baştan iptal"),
        new("SALE", "Satış iptali"),
        new("OTHER", "Diğer iptal"),
    ];

    /// <summary>Bilinmeyen kodlar sessizce atılır; sorguya yalnızca katalogdakiler gider.</summary>
    public static string[] ResolveIptalKodlari(IEnumerable<string>? kodlar) =>
        kodlar is null
            ? []
            : kodlar.Select(k => k?.Trim() ?? "")
                    .Where(k => IptalTurleri.Any(t => t.Kod == k))
                    .Distinct(StringComparer.Ordinal)
                    .ToArray();

    public static string[] TumIptalKodlari => IptalTurleri.Select(t => t.Kod).ToArray();

    /// <summary>Baştan iptal: hiç satılmamış sayılabilir.</summary>
    public const string MebdeIptalKodu = "FROM_START";

    /// <summary>Düşülecek iptal türleri. Baştan iptaller dahil edilirse o tür düşülmez.</summary>
    public static string[] DusulecekKodlar(bool mebdeDahil) =>
        mebdeDahil
            ? TumIptalKodlari.Where(k => k != MebdeIptalKodu).ToArray()
            : TumIptalKodlari;

    public static readonly IReadOnlySet<string> SortAllowed =
        new HashSet<string>(StringComparer.Ordinal) { "CUSTOMER", "VEHICLE" };

    public const string DefaultSortBy = "CUSTOMER";

    public static bool IsValidSort(string? column) =>
        !string.IsNullOrWhiteSpace(column) && SortAllowed.Contains(column);

    public const int MaxExcelRows     = 1_000_000;
    public const int MaxDateRangeDays = 92;
    public const int DetailPageSize   = 50;

    public static void ValidateConfiguration()
    {
        if (!SortAllowed.Contains(DefaultSortBy))
            throw new InvalidOperationException(
                $"ConversionCatalog.DefaultSortBy izin verilmeyen değer: {DefaultSortBy}");
    }
}
