namespace DataAnalysis.Domain.Entities.Reporting;

/// <summary>
/// Bir kez hesaplanan rapor sonucu. Anahtar; rapor, sıralı filtre değerleri,
/// kırılım sırası, temel ölçü sürümleri ve veri tarihinden üretilen SHA-256'dır.
/// Yalnızca temel toplamlar saklanır; hesaplanan ölçüler okurken uygulanır,
/// bu yüzden formül değişikliği önbelleği geçersiz kılmaz.
/// </summary>
public class ReportResultCache
{
    public long Id { get; set; }
    public int ReportDefinitionId { get; set; }

    /// <summary>Kanonik isteğin SHA-256 özeti (64 karakter hex).</summary>
    public string RequestHash { get; set; } = string.Empty;

    /// <summary>Özeti üretilen kanonik istek; hata ayıklama ve denetim için.</summary>
    public string RequestJson { get; set; } = string.Empty;

    /// <summary>Kaynak tablonun oluşturulma zamanı (UTC).</summary>
    public DateTime DataDate { get; set; }

    /// <summary>Grup başına temel ölçü toplamları.</summary>
    public string ResultJson { get; set; } = string.Empty;

    public int ResultRowCount { get; set; }
    public int QueryDurationMs { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public int? CreatedBy { get; set; }
    public DateTime LastHitDate { get; set; } = DateTime.UtcNow;
    public int HitCount { get; set; }

    public ReportDefinition ReportDefinition { get; set; } = null!;
}
