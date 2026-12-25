namespace DataAnalysis.Application.Features.Reporting.Models;

/// <summary>
/// Bir rapor sorgusu: hangi rapor, hangi filtrelerle, hangi kırılımlarla.
/// Kolonlar katalogdaki adlarıyla gelir ve sorguya girmeden katalogla doğrulanır.
/// </summary>
public sealed record ReportQueryRequest
{
    /// <summary>Rapor kodu (ör. PROFITABILITY).</summary>
    public string ReportCode { get; init; } = string.Empty;

    public IReadOnlyList<ReportFilterValue> Filters { get; init; } = Array.Empty<ReportFilterValue>();

    /// <summary>Satır kırılımları, dıştan içe (ör. YEAR, SEGMENT).</summary>
    public IReadOnlyList<string> GroupBy { get; init; } = Array.Empty<string>();

    /// <summary>"Yeniden hesapla": önbellek atlanır, sonuç yeniden hesaplanıp yazılır.</summary>
    public bool ForceRefresh { get; init; }
}

/// <summary>
/// Tek bir filtre. <c>null</c> değer "(Boş)" anlamına gelir.
/// <see cref="Exclude"/> doğruysa seçilen değerler hariç tutulur.
/// </summary>
public sealed record ReportFilterValue
{
    public string Column { get; init; } = string.Empty;
    public IReadOnlyList<string?> Values { get; init; } = Array.Empty<string?>();
    public bool Exclude { get; init; }
}
