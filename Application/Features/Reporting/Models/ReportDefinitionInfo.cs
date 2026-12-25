using System.Text.Json;

namespace DataAnalysis.Application.Features.Reporting.Models;

/// <summary>Ekranın raporu kurmak için ihtiyaç duyduğu tanım: alanlar, filtreler, ölçüler.</summary>
public sealed record ReportDefinitionInfo
{
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;

    /// <summary>Zaman serisi alanı (grafik, kartlar ve yıl seçimi); yoksa null.</summary>
    public string? SeriesColumn { get; init; }

    /// <summary>Satır alanı olarak en fazla kaç alan seçilebilir.</summary>
    public int MaxRowFields { get; init; }

    /// <summary>Kırılım olarak seçilebilen alanlar.</summary>
    public IReadOnlyList<ReportFieldInfo> GroupableFields { get; init; } = Array.Empty<ReportFieldInfo>();

    /// <summary>Raporun filtreleri, ekrandaki sırayla.</summary>
    public IReadOnlyList<ReportFilterInfo> Filters { get; init; } = Array.Empty<ReportFilterInfo>();

    /// <summary>
    /// Raporun ölçüleri (sütun sırasıyla) ve formüllerde geçen ama raporda
    /// olmayan ölçüler (<see cref="ReportMeasureInfo.InReport"/> = false).
    /// </summary>
    public IReadOnlyList<ReportMeasureInfo> Measures { get; init; } = Array.Empty<ReportMeasureInfo>();
}

public sealed record ReportFieldInfo
{
    public string Column { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>Text, Number ya da Date.</summary>
    public string Type { get; init; } = string.Empty;

    public string? FilterGroup { get; init; }

    /// <summary>Zaman alanı (poliçe yılı/ayı): son dönem olgunlaşmamış işaretlenir.</summary>
    public bool IsTime { get; init; }
}

public sealed record ReportFilterInfo
{
    public string Column { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public string? FilterGroup { get; init; }

    /// <summary>Üst şeritte açıkta duran dilimleyici.</summary>
    public bool IsPinned { get; init; }

    public bool IsRequired { get; init; }
    public bool IsSingleSelect { get; init; }

    /// <summary>
    /// Police ya da Hasar. Hasar düzeyindeki bir filtre (ör. hasar nedeni) tablo poliçe ve hasar satırlarını
    /// birlikte tuttuğu için prim toplamlarını da süzer.
    /// </summary>
    public string Level { get; init; } = string.Empty;
}

public sealed record ReportMeasureInfo
{
    public int MeasureId { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }

    /// <summary>Temel ya da Hesaplanan.</summary>
    public string Kind { get; init; } = string.Empty;

    /// <summary>Temel ölçünün kaynak kolonu.</summary>
    public string? SourceColumn { get; init; }

    /// <summary>Temel ölçünün kolonunun kademesi: Police ya da Hasar.</summary>
    public string? SourceLevel { get; init; }

    /// <summary>Hesaplanan ölçünün formülü (Id'li, saklandığı hâliyle).</summary>
    public string? Expression { get; init; }

    /// <summary>Formülün ölçü adlarıyla okunur hâli; temel ölçüde "Toplam(Kolon adı)".</summary>
    public string? DisplayExpression { get; init; }

    /// <summary>Percent, Number ya da Currency.</summary>
    public string Format { get; init; } = string.Empty;

    public int Decimals { get; init; }

    /// <summary>Renk kuralı (ör. {"dangerAbove": 1.0}); yoksa null.</summary>
    public JsonElement? ColorRule { get; init; }

    public bool InReport { get; init; }
    public bool IsVisibleByDefault { get; init; }
    public int SortOrder { get; init; }

    public int VersionNo { get; init; }
    public DateTime? PublishedDate { get; init; }
}
