using System.Text.Json.Serialization;
using DataAnalysis.Application.Features.Reporting.Models;

namespace DataAnalysis.Application.Features.Reporting.Queries.RunReport;

/// <summary>
/// Ekrana giden rapor: kırılım ağacı, her düğümde bütün ölçüler (temel ve
/// hesaplanan) ve Toplam satırı. Ara toplamlar ve Toplam, temel toplamların
/// toplamından hesaplanır.
/// </summary>
public sealed record ReportView
{
    public ReportResultSource Source { get; init; }
    public DateTime? DataDate { get; init; }
    public DateTime? CalculatedAt { get; init; }
    public int? QueryDurationMs { get; init; }

    /// <summary>Satır alanları, dıştan içe; <see cref="Rows"/> ağacının düzeyleri.</summary>
    public IReadOnlyList<ReportFieldInfo> GroupFields { get; init; } = Array.Empty<ReportFieldInfo>();

    /// <summary>Zaman serisi alanı (poliçe yılı); <see cref="Series"/> buna göredir.</summary>
    public ReportFieldInfo? SeriesField { get; init; }

    public IReadOnlyList<ReportMeasureInfo> Measures { get; init; } = Array.Empty<ReportMeasureInfo>();

    /// <summary>Kaynak tablo yükleniyor ve gösterilecek sonuç yoksa null.</summary>
    public ReportViewNode? Total { get; init; }

    public IReadOnlyList<ReportViewNode> Rows { get; init; } = Array.Empty<ReportViewNode>();

    /// <summary>
    /// Zaman serisi alanına göre toplamlar (yıl başına bir düğüm, sıralı). Satır
    /// alanları ne olursa olsun grafik ve kartlar bunu kullanır.
    /// </summary>
    public IReadOnlyList<ReportViewNode> Series { get; init; } = Array.Empty<ReportViewNode>();

    /// <summary>Temel toplamlar (Excel'in Veri sayfası için); istemciye gönderilmez.</summary>
    [JsonIgnore]
    public ReportBaseResult? Base { get; init; }
}

public sealed record ReportViewNode
{
    /// <summary>Bu düzeydeki kırılım değeri; null = (Boş). Toplam satırında null.</summary>
    public string? Key { get; init; }

    /// <summary>Ölçü kodu → değer. Sıfıra bölmede null.</summary>
    public IReadOnlyDictionary<string, decimal?> Values { get; init; } = new Dictionary<string, decimal?>();

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<ReportViewNode>? Children { get; init; }
}
