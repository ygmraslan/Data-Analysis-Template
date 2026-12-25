using DataAnalysis.Application.Common.Enums;
using DataAnalysis.Application.Features.Conversion.Dtos;

namespace DataAnalysis.Application.Features.Conversion.Abstractions;

public interface IConversionRepository
{
    Task<List<ConversionSummaryDto>> GetSummaryAsync(
        DateTime startDate,
        DateTime endDate,
        IReadOnlyList<string> iptalKodlari,
        CancellationToken cancellationToken = default);

    /// <summary>Ay bazında toplamlar; aralık yılın tamamını değil, yalnızca kapanmış ayları kapsar.</summary>
    Task<List<ConversionMonthlyDto>> GetMonthlyAsync(
        DateTime startDate,
        DateTime endDate,
        IReadOnlyList<string> iptalKodlari,
        CancellationToken cancellationToken = default);

    Task<List<ConversionDetailDto>> GetDetailAsync(
        DateTime startDate,
        DateTime endDate,
        string sortBy,
        int page,
        int pageSize,
        IReadOnlyList<string> iptalKodlari,
        CancellationToken cancellationToken = default);

    Task<List<ConversionDetailDto>> GetDetailForExportAsync(
        DateTime startDate,
        DateTime endDate,
        string sortBy,
        IReadOnlyList<string> iptalKodlari,
        CancellationToken cancellationToken = default);

    Task<List<ConversionTrendDto>> GetTrendAsync(
        DateTime startDate,
        DateTime endDate,
        IReadOnlyList<string> iptalKodlari,
        CancellationToken cancellationToken = default);

    Task<List<ConversionBreakdownDto>> GetBreakdownAsync(
        DateTime startDate,
        DateTime endDate,
        ConversionDimension dimension,
        IReadOnlyList<string> iptalKodlari,
        CancellationToken cancellationToken = default);

    Task<List<ConversionRecordDto>> GetCustomerRecordsAsync(
        string tcKimlik,
        CancellationToken cancellationToken = default);
}
