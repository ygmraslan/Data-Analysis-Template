using DataAnalysis.Domain.Entities.Identity;

namespace DataAnalysis.Domain.Entities.Reporting;

/// <summary>
/// Ölçünün bir sürümü. Kayıtlar güncellenmez ve silinmez; her değişiklik yeni
/// sürümdür. Böylece "bu rakam hangi formülle hesaplandı" sorusu her zaman
/// cevaplanabilir.
/// </summary>
public class MeasureVersion
{
    public int Id { get; set; }
    public int MeasureId { get; set; }

    /// <summary>Ölçü içinde 1'den başlayan sıra numarası.</summary>
    public int VersionNo { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public MeasureKind Kind { get; set; }

    /// <summary>Temel ölçüde toplama türü ve kaynak kolon.</summary>
    public MeasureAggregation? Aggregation { get; set; }
    public int? FieldId { get; set; }

    /// <summary>Temel ölçüde toplamaya giren satırların koşulu (Faz 2).</summary>
    public string? ConditionJson { get; set; }

    /// <summary>Hesaplanan ölçünün formülü; diğer ölçülere {ölçü:N} ile bağlanır.</summary>
    public string? Expression { get; set; }

    public MeasureFormat Format { get; set; }
    public int Decimals { get; set; }

    /// <summary>Renk eşikleri (ör. {"dangerAbove":1.0}).</summary>
    public string? ColorRuleJson { get; set; }

    public MeasureVersionStatus Status { get; set; }
    public string? ChangeNote { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public int? CreatedBy { get; set; }
    public DateTime? PublishedDate { get; set; }
    public int? PublishedBy { get; set; }

    public Measure Measure { get; set; } = null!;
    public ReportField? Field { get; set; }
    public User? CreatedByUser { get; set; }
    public User? PublishedByUser { get; set; }
}
