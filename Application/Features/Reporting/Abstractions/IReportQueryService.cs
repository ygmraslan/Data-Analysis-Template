using DataAnalysis.Application.Common;
using DataAnalysis.Application.Features.Reporting.Models;

namespace DataAnalysis.Application.Features.Reporting.Abstractions;

/// <summary>
/// Katalog tabanlı rapor sorgusu. Sonuç önce bellekte, sonra PostgreSQL'de
/// (ReportResultCaches) aranır; yoksa kaynak veritabanı hesaplanıp ikisine de yazılır.
/// Aynı istek aynı anda birden çok gelirse kaynak veritabanı tek sorgu gider.
/// </summary>
public interface IReportQueryService
{
    /// <summary>Raporun alanları, filtreleri ve ölçüleri (yayındaki sürümleriyle).</summary>
    Task<Result<ReportDefinitionInfo>> GetDefinitionAsync(string reportCode, CancellationToken cancellationToken = default);

    Task<Result<ReportQueryOutcome>> RunAsync(ReportQueryRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Filtre alanının değerleri. Raporun zorunlu filtreleri (ör. ürün grubu)
    /// verilmişse liste onlara göre daraltılır; böylece Kasko seçiliyken
    /// Ürün listesinde yalnız Kasko ürünleri çıkar.
    /// </summary>
    Task<Result<ReportFieldValues>> GetFieldValuesAsync(
        string reportCode,
        string column,
        IReadOnlyList<ReportFilterValue> requiredFilters,
        CancellationToken cancellationToken = default);
}
