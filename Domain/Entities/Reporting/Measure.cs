namespace DataAnalysis.Domain.Entities.Reporting;

/// <summary>
/// Ölçünün kimliği. Adı, formülü ve biçimi sürümlerde (<see cref="MeasureVersion"/>)
/// tutulur; formüller başka ölçülere Id ile ({ölçü:N}) bağlandığı için ad
/// değişikliği formülleri bozmaz.
/// </summary>
public class Measure
{
    public int Id { get; set; }
    public int DataSourceId { get; set; }

    /// <summary>Değişmeyen teknik ad (ör. LOSS_RATIO).</summary>
    public string Code { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    public ReportDataSource DataSource { get; set; } = null!;
    public ICollection<MeasureVersion> Versions { get; set; } = new List<MeasureVersion>();
}
