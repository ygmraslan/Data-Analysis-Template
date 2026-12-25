using DataAnalysis.Application.Features.Reporting.Queries.RunReport;

namespace DataAnalysis.Application.Features.Reporting.Models;

/// <summary>
/// Karlılık Raporu Excel'i için gereken her şey: ekrandakiyle aynı rapor
/// görünümü, filtre adları için tanım, uygulanan filtreler ve kartlarda seçili yıl.
/// </summary>
public sealed record ReportExcelInput
{
    public required ReportView View { get; init; }
    public required ReportDefinitionInfo Definition { get; init; }
    public IReadOnlyList<ReportFilterValue> Filters { get; init; } = Array.Empty<ReportFilterValue>();

    /// <summary>Özet bloğunun yılı; boşsa ya da raporda yoksa en son yıl.</summary>
    public string? SelectedYear { get; init; }

    /// <summary>Ekrandaki grafik ayarı; boşsa varsayılan grafik.</summary>
    public ReportChartOptions? Chart { get; init; }
}
