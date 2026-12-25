namespace DataAnalysis.Domain.Entities.Reporting;

/// <summary>
/// Raporların okuduğu kaynak tablo.
/// Veri tarihi, tablonun ETL tarafından her gün yeniden oluşturulma zamanıdır
/// (sys.objects.create_date).
/// </summary>
public class ReportDataSource
{
    public int Id { get; set; }

    /// <summary>Değişmeyen teknik ad (ör. SAMPLE_SOURCE).</summary>
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>appsettings ConnectionStrings altındaki bağlantının adı.</summary>
    public string ConnectionName { get; set; } = string.Empty;

    /// <summary>Şema dahil tablo adı (ör. dbo.YOUR_FACT_TABLE).</summary>
    public string TableName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public ICollection<ReportField> Fields { get; set; } = new List<ReportField>();
    public ICollection<Measure> Measures { get; set; } = new List<Measure>();
}
