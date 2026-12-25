namespace DataAnalysis.Domain.Entities.Reporting;

/// <summary>
/// Kaynak tablodaki bir kolonun rapordaki karşılığı: filtre, satır kırılımı
/// ya da ölçü kaynağı olarak kullanılabilir. SQL'e yalnızca bu katalogdaki
/// kolon adları girer; kullanıcıdan gelen ad doğrudan sorguya konmaz.
/// </summary>
public class ReportField
{
    public int Id { get; set; }
    public int DataSourceId { get; set; }

    /// <summary>Kaynak tablodaki kolon adı (ör. SEGMENT).</summary>
    public string ColumnName { get; set; } = string.Empty;

    /// <summary>Ekranda görünen ad (ör. Segment).</summary>
    public string DisplayName { get; set; } = string.Empty;

    public ReportFieldType FieldType { get; set; }
    public ReportFieldLevel Level { get; set; }

    /// <summary>Zaman boyutu mu (poliçe yılı, ayı); olgunlaşma işareti bunlara göre konur.</summary>
    public bool IsTime { get; set; }

    public bool CanFilter { get; set; }
    public bool CanGroup { get; set; }
    public bool CanAggregate { get; set; }

    /// <summary>Filtre penceresindeki başlık (Poliçe, Araç, Sigortalı, Hasar).</summary>
    public string? FilterGroup { get; set; }

    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public ReportDataSource DataSource { get; set; } = null!;
}
