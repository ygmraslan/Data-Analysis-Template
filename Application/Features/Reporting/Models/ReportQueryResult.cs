using System.Text.Json.Serialization;

namespace DataAnalysis.Application.Features.Reporting.Models;

/// <summary>Sonucun nereden geldiği; ekrandaki gri bilgi satırı buna göre yazılır.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ReportResultSource>))]
public enum ReportResultSource
{
    /// <summary>Az önce kaynak veritabanı hesaplandı.</summary>
    Calculated,

    /// <summary>Aynı veri tarihiyle daha önce hesaplanmıştı.</summary>
    Cache,

    /// <summary>Kaynak tablo şu an yükleniyor; önceki veri tarihli sonuç gösteriliyor.</summary>
    StaleWhileLoading,

    /// <summary>Kaynak tablo yükleniyor ve bu istek için önceki bir sonuç yok.</summary>
    Unavailable,
}

/// <summary>
/// Grup başına temel ölçü toplamları. Hesaplanan ölçüler (H/P, frekans…) bunun
/// üzerinden okunurken uygulanır; toplamlar toplanabilir olduğundan Toplam ve
/// ara toplamlar da bu satırların toplamıdır.
/// </summary>
public sealed record ReportBaseResult
{
    /// <summary>Kırılım kolonları, <see cref="ReportBaseRow.Keys"/> ile aynı sırada.</summary>
    public IReadOnlyList<string> GroupColumns { get; init; } = Array.Empty<string>();

    /// <summary>Temel ölçü kodları, <see cref="ReportBaseRow.Values"/> ile aynı sırada.</summary>
    public IReadOnlyList<string> MeasureCodes { get; init; } = Array.Empty<string>();

    public IReadOnlyList<ReportBaseRow> Rows { get; init; } = Array.Empty<ReportBaseRow>();
}

/// <summary>Bir grup: anahtar değerleri (null = boş) ve temel toplamlar.</summary>
public sealed record ReportBaseRow(IReadOnlyList<string?> Keys, IReadOnlyList<decimal> Values);

public sealed record ReportQueryOutcome
{
    public ReportResultSource Source { get; init; }

    /// <summary><see cref="ReportResultSource.Unavailable"/> ise null.</summary>
    public ReportBaseResult? Result { get; init; }

    /// <summary>Sonucun ait olduğu veri tarihi (kaynak tablonun oluşturulma zamanı, UTC).</summary>
    public DateTime? DataDate { get; init; }

    /// <summary>Sonucun hesaplandığı an (UTC).</summary>
    public DateTime? CalculatedAt { get; init; }

    /// <summary>kaynak veritabanı sorgusunun süresi.</summary>
    public int? QueryDurationMs { get; init; }

    /// <summary>Kullanılan temel ölçü sürümleri (kod → sürüm no).</summary>
    public IReadOnlyDictionary<string, int> MeasureVersions { get; init; } = new Dictionary<string, int>();

    /// <summary>
    /// Satır alanları, istek sırasıyla. <see cref="ReportBaseResult.GroupColumns"/>
    /// bunlarla başlar; satır alanlarında yoksa sonuna zaman serisi alanı eklenmiştir.
    /// </summary>
    public IReadOnlyList<ReportFieldInfo> GroupFields { get; init; } = Array.Empty<ReportFieldInfo>();

    /// <summary>Zaman serisi alanı (grafik ve kartlar bunun toplamlarıyla çizilir); yoksa null.</summary>
    public ReportFieldInfo? SeriesField { get; init; }

    /// <summary>Raporun ölçüleri (yayındaki sürümleriyle); hesaplanan ölçüler bunlarla uygulanır.</summary>
    public IReadOnlyList<ReportMeasureInfo> Measures { get; init; } = Array.Empty<ReportMeasureInfo>();
}

/// <summary>Bir filtre alanının seçilebilir değerleri.</summary>
public sealed record ReportFieldValues
{
    public string Column { get; init; } = string.Empty;
    public IReadOnlyList<string?> Values { get; init; } = Array.Empty<string?>();

    /// <summary>Değer sayısı üst sınırı aştıysa liste kesilmiştir.</summary>
    public bool Truncated { get; init; }

    public DateTime? DataDate { get; init; }

    /// <summary>Kaynak tablo yükleniyor; liste boş döner.</summary>
    public bool DataLoading { get; init; }
}
