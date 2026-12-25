namespace DataAnalysis.Domain.Entities.Reporting;

/// <summary>Rapordaki ölçü ve varsayılan sütun sırası (Excel'deki değer alanı sırası).</summary>
public class ReportMeasure
{
    public int Id { get; set; }
    public int ReportDefinitionId { get; set; }
    public int MeasureId { get; set; }

    public int SortOrder { get; set; }

    /// <summary>false ise ölçü hesaplanır ama tabloda varsayılan olarak gizlidir.</summary>
    public bool IsVisibleByDefault { get; set; }

    public ReportDefinition ReportDefinition { get; set; } = null!;
    public Measure Measure { get; set; } = null!;
}
