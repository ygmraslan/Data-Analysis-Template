using DataAnalysis.Application.Common.Enums;
using DataAnalysis.Application.Features.Conversion.Abstractions;
using DataAnalysis.Application.Features.Conversion.Dtos;
using DataAnalysis.Infrastructure.SourceDb;

namespace DataAnalysis.Infrastructure.Repositories;

public class ConversionRepository : IConversionRepository
{
    private readonly SourceDbConnection _source;

    public ConversionRepository(SourceDbConnection source)
    {
        _source = source;
    }

    public async Task<List<ConversionSummaryDto>> GetSummaryAsync(
        DateTime startDate,
        DateTime endDate,
        IReadOnlyList<string> iptalKodlari,
        CancellationToken cancellationToken = default)
    {
        // SQL REMOVED (template).
        // Purpose: Quote and policy totals for the range, once counting every quote and once counting each customer once.
        // Returns: one row per counting method.
        await Task.CompletedTask;
        throw new NotImplementedException("Implement the conversion query: GetSummaryAsync.");
    }

    public async Task<List<ConversionMonthlyDto>> GetMonthlyAsync(
        DateTime startDate,
        DateTime endDate,
        IReadOnlyList<string> iptalKodlari,
        CancellationToken cancellationToken = default)
    {
        // SQL REMOVED (template).
        // Purpose: The same measures as the summary, grouped by month; customers are de-duplicated within each month.
        // Returns: one row per month and counting method.
        await Task.CompletedTask;
        throw new NotImplementedException("Implement the conversion query: GetMonthlyAsync.");
    }

    public async Task<List<ConversionDetailDto>> GetDetailAsync(
        DateTime startDate,
        DateTime endDate,
        string sortBy,
        int page,
        int pageSize,
        IReadOnlyList<string> iptalKodlari,
        CancellationToken cancellationToken = default)
    {
        // SQL REMOVED (template).
        // Purpose: One page of customers with their quotes, policies and premium.
        // Returns: a page of rows; each row carries the total row count.
        await Task.CompletedTask;
        throw new NotImplementedException("Implement the conversion query: GetDetailAsync.");
    }

    public async Task<List<ConversionDetailDto>> GetDetailForExportAsync(
        DateTime startDate,
        DateTime endDate,
        string sortBy,
        IReadOnlyList<string> iptalKodlari,
        CancellationToken cancellationToken = default)
    {
        // SQL REMOVED (template).
        // Purpose: The same rows as the detail list, without paging, for Excel.
        // Returns: all rows.
        await Task.CompletedTask;
        throw new NotImplementedException("Implement the conversion query: GetDetailForExportAsync.");
    }

    public async Task<List<ConversionTrendDto>> GetTrendAsync(
        DateTime startDate,
        DateTime endDate,
        IReadOnlyList<string> iptalKodlari,
        CancellationToken cancellationToken = default)
    {
        // SQL REMOVED (template).
        // Purpose: Daily quote and policy counts.
        // Returns: one row per day.
        await Task.CompletedTask;
        throw new NotImplementedException("Implement the conversion query: GetTrendAsync.");
    }

    public async Task<List<ConversionBreakdownDto>> GetBreakdownAsync(
        DateTime startDate,
        DateTime endDate,
        ConversionDimension dimension,
        IReadOnlyList<string> iptalKodlari,
        CancellationToken cancellationToken = default)
    {
        // SQL REMOVED (template).
        // Purpose: Quote and policy counts for one dimension (product, city, brand, age band...).
        // Returns: the top rows of that dimension.
        await Task.CompletedTask;
        throw new NotImplementedException("Implement the conversion query: GetBreakdownAsync.");
    }

    public async Task<List<ConversionRecordDto>> GetCustomerRecordsAsync(
        string tcKimlik,
        CancellationToken cancellationToken = default)
    {
        // SQL REMOVED (template).
        // Purpose: Every quote and policy record of a single customer.
        // Returns: one row per record, oldest first.
        await Task.CompletedTask;
        throw new NotImplementedException("Implement the conversion query: GetCustomerRecordsAsync.");
    }
}
