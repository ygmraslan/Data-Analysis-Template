using DataAnalysis.Domain.Common;
using DataAnalysis.Domain.Entities.Identity;

namespace DataAnalysis.Domain.Entities.Reporting;

/// <summary>
/// Kullanıcının kaydettiği rapor kurulumu: filtreler, satırlar, görünen ölçüler
/// ve sıraları. Sahibi <see cref="BaseEntity.CreatedBy"/>'dır; yalnızca o görür.
/// </summary>
public class ReportSavedView : BaseEntity
{
    public int ReportDefinitionId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string StateJson { get; set; } = string.Empty;

    public ReportDefinition ReportDefinition { get; set; } = null!;
    public User? CreatedByUser { get; set; }
}
