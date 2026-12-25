namespace DataAnalysis.Domain.Entities.Reporting;

/// <summary>Bir rapor sayfası (ör. Karlılık Raporu): hangi ölçüler ve filtrelerle açılacağı.</summary>
public class ReportDefinition
{
    public int Id { get; set; }
    public int DataSourceId { get; set; }

    /// <summary>Değişmeyen teknik ad (ör. PROFITABILITY).</summary>
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public ReportDataSource DataSource { get; set; } = null!;
    public ICollection<ReportMeasure> Measures { get; set; } = new List<ReportMeasure>();
    public ICollection<ReportFilter> Filters { get; set; } = new List<ReportFilter>();
}
