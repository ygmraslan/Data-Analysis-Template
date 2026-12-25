using DataAnalysis.Application.Common;
using DataAnalysis.Application.Common.Interfaces;
using DataAnalysis.Application.Features.Reporting.Abstractions;
using DataAnalysis.Application.Features.Reporting.Models;
using DataAnalysis.Persistence.Context;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DataAnalysis.Infrastructure.Reporting;

/// <summary>
/// Katalog tabanlı rapor sorgusu ve iki katmanlı sonuç önbelleği.
///
/// Sıra: bellek (IMemoryCache) → PostgreSQL (ReportResultCaches) → kaynak veritabanı.
/// Anahtar veri tarihini içerdiği için kaynak tablo yeniden oluşunca yeni hesap yapılır.
/// Tablo yüklenirken (yok ya da yetkisiz) aynı isteğin önceki veri tarihli sonucu
/// döner; o da yoksa "veri yükleniyor" bilgisi.
///
/// Tablo yeni oluşturulduysa (<c>Reporting:SettleMinutes</c>, varsayılan 30 dk)
/// sonuç kalıcı önbelleğe yazılmaz ve bellekte kısa tutulur: ETL'in yüklemeyi
/// bitirip bitirmediği dışarıdan bilinemediği için yarım veriyle hesaplanmış
/// bir sonucun gün boyu gösterilmesi böyle önlenir.
/// </summary>
public class ReportQueryService : IReportQueryService
{
    public const int MaxFieldValues = 5000;

    public static readonly TimeSpan ResultMemoryTtl = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan UnsettledMemoryTtl = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan DataDateMemoryTtl = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan ValuesMemoryTtl = TimeSpan.FromHours(12);

    private readonly AppDbContext _context;
    private readonly SourceDbReportSource _source;
    private readonly ReportResultStore _store;
    private readonly IMemoryCache _memory;
    private readonly KeyedAsyncLock _locks;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<ReportQueryService> _logger;
    private readonly TimeSpan _settleWindow;

    public ReportQueryService(
        AppDbContext context,
        SourceDbReportSource source,
        ReportResultStore store,
        IMemoryCache memory,
        KeyedAsyncLock locks,
        ICurrentUserService currentUser,
        IConfiguration configuration,
        ILogger<ReportQueryService> logger)
    {
        _context = context;
        _source = source;
        _store = store;
        _memory = memory;
        _locks = locks;
        _currentUser = currentUser;
        _logger = logger;
        _settleWindow = TimeSpan.FromMinutes(configuration.GetValue("Reporting:SettleMinutes", 30));
    }

    public async Task<Result<ReportDefinitionInfo>> GetDefinitionAsync(string reportCode, CancellationToken cancellationToken = default)
    {
        var catalog = await ReportCatalog.LoadAsync(_context, reportCode, cancellationToken);
        return catalog.Success
            ? Result<ReportDefinitionInfo>.Ok(catalog.Value!.ToDefinitionInfo())
            : Result<ReportDefinitionInfo>.Fail(catalog.Message, catalog.Code);
    }

    public async Task<Result<ReportQueryOutcome>> RunAsync(ReportQueryRequest request, CancellationToken cancellationToken = default)
    {
        var catalogResult = await ReportCatalog.LoadAsync(_context, request.ReportCode, cancellationToken);
        if (!catalogResult.Success)
            return Result<ReportQueryOutcome>.Fail(catalogResult.Message, catalogResult.Code);

        var planResult = ReportQueryPlan.Create(catalogResult.Value!, request);
        if (!planResult.Success)
            return Result<ReportQueryOutcome>.Fail(planResult.Message, planResult.Code);

        var plan = planResult.Value!;
        var dataDate = await GetDataDateAsync(plan.Catalog.Table, cancellationToken);

        if (dataDate is null)
            return Result<ReportQueryOutcome>.Ok(await FallbackAsync(plan, cancellationToken));

        var (hash, requestJson) = plan.ComputeKey(dataDate.Value);

        if (!request.ForceRefresh)
        {
            var cached = await FindCachedAsync(hash, cancellationToken);
            if (cached is not null)
                return Result<ReportQueryOutcome>.Ok(Outcome(ReportResultSource.Cache, cached, plan));
        }

        var requestedAt = DateTime.UtcNow;
        using (await _locks.AcquireAsync(ResultKey(hash), cancellationToken))
        {
            // Beklerken aynı isteği başkası hesapladıysa onunki kullanılır.
            if (_memory.TryGetValue(ResultKey(hash), out StoredReportResult? fresh)
                && (!request.ForceRefresh || fresh!.CalculatedAt >= requestedAt))
                return Result<ReportQueryOutcome>.Ok(Outcome(ReportResultSource.Cache, fresh!, plan));

            StoredReportResult computed;
            try
            {
                var (result, durationMs) = await _source.AggregateAsync(
                    plan.Catalog.Table, plan.GroupBy, plan.Measures, plan.Filters, cancellationToken);
                computed = new StoredReportResult(result, dataDate.Value, DateTime.UtcNow, durationMs);
            }
            catch (ReportDataLoadingException)
            {
                ForgetDataDate(plan.Catalog.Table);
                return Result<ReportQueryOutcome>.Ok(await FallbackAsync(plan, cancellationToken));
            }

            var settled = DateTime.UtcNow - dataDate.Value >= _settleWindow;
            _memory.Set(ResultKey(hash), computed, settled ? ResultMemoryTtl : UnsettledMemoryTtl);

            if (settled)
                await SaveSafelyAsync(plan, hash, requestJson, computed, cancellationToken);

            return Result<ReportQueryOutcome>.Ok(Outcome(ReportResultSource.Calculated, computed, plan));
        }
    }

    public async Task<Result<ReportFieldValues>> GetFieldValuesAsync(
        string reportCode,
        string column,
        IReadOnlyList<ReportFilterValue> requiredFilters,
        CancellationToken cancellationToken = default)
    {
        var catalogResult = await ReportCatalog.LoadAsync(_context, reportCode, cancellationToken);
        if (!catalogResult.Success)
            return Result<ReportFieldValues>.Fail(catalogResult.Message, catalogResult.Code);

        var catalog = catalogResult.Value!;
        if (!catalog.Fields.TryGetValue(column, out var field) || !field.CanFilter)
            return Result<ReportFieldValues>.Fail($"Filtre alanı geçersiz: {column}", ErrorCodes.Reporting.InvalidFilter);

        // Değer listesi yalnızca raporun zorunlu filtrelerine göre daraltılır (ör. ürün grubu);
        // diğer filtreler listeyi değiştirmez, böylece önbellek her seçimde bozulmaz.
        var requiredColumns = catalog.ReportFilters
            .Where(f => f.IsRequired && !string.Equals(f.Field.ColumnName, field.ColumnName, StringComparison.OrdinalIgnoreCase))
            .Select(f => f.Field.ColumnName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var scope = requiredFilters.Where(f => requiredColumns.Contains(f.Column)).ToList();
        var filters = ReportQueryPlan.NormalizeFilters(catalog, scope, out var error);
        if (error is not null)
            return Result<ReportFieldValues>.Fail(error.Message, error.Code);

        var dataDate = await GetDataDateAsync(catalog.Table, cancellationToken);
        if (dataDate is null)
            return Result<ReportFieldValues>.Ok(new ReportFieldValues { Column = field.ColumnName, DataLoading = true });

        var scopeKey = string.Join('|', filters!.Select(f => $"{f.Field.Column}{(f.Exclude ? "!" : "=")}{string.Join(',', f.Values)}"));
        var key = $"report-values:{catalog.Table}:{field.ColumnName}:{dataDate.Value.Ticks}:{scopeKey}";

        if (_memory.TryGetValue(key, out ReportFieldValues? cached))
            return Result<ReportFieldValues>.Ok(cached!);

        using (await _locks.AcquireAsync(key, cancellationToken))
        {
            if (_memory.TryGetValue(key, out cached))
                return Result<ReportFieldValues>.Ok(cached!);

            try
            {
                var (values, truncated) = await _source.DistinctValuesAsync(
                    catalog.Table, new(field.ColumnName, field.FieldType), filters!, MaxFieldValues, cancellationToken);

                var result = new ReportFieldValues
                {
                    Column = field.ColumnName,
                    Values = values,
                    Truncated = truncated,
                    DataDate = dataDate,
                };

                var settled = DateTime.UtcNow - dataDate.Value >= _settleWindow;
                _memory.Set(key, result, settled ? ValuesMemoryTtl : UnsettledMemoryTtl);
                return Result<ReportFieldValues>.Ok(result);
            }
            catch (ReportDataLoadingException)
            {
                ForgetDataDate(catalog.Table);
                return Result<ReportFieldValues>.Ok(new ReportFieldValues { Column = field.ColumnName, DataLoading = true });
            }
        }
    }

    private async Task<StoredReportResult?> FindCachedAsync(string hash, CancellationToken cancellationToken)
    {
        if (_memory.TryGetValue(ResultKey(hash), out StoredReportResult? inMemory))
        {
            await TouchSafelyAsync(hash, cancellationToken);
            return inMemory;
        }

        var stored = await _store.FindAsync(hash, cancellationToken);
        if (stored is null)
            return null;

        _memory.Set(ResultKey(hash), stored, ResultMemoryTtl);
        await TouchSafelyAsync(hash, cancellationToken);
        return stored;
    }

    private async Task<ReportQueryOutcome> FallbackAsync(ReportQueryPlan plan, CancellationToken cancellationToken)
    {
        var latest = await _store.FindLatestAsync(
            plan.Catalog.ReportId, date => plan.ComputeKey(date).Hash, cancellationToken);

        if (latest is null)
            return new ReportQueryOutcome
            {
                Source = ReportResultSource.Unavailable,
                MeasureVersions = plan.MeasureVersions,
                GroupFields = GroupFields(plan),
                SeriesField = SeriesField(plan),
                Measures = plan.Catalog.Measures,
            };

        return Outcome(ReportResultSource.StaleWhileLoading, latest.Value.Result, plan);
    }

    private async Task<DateTime?> GetDataDateAsync(string table, CancellationToken cancellationToken)
    {
        var key = DataDateKey(table);
        if (_memory.TryGetValue(key, out DateTime? cached))
            return cached;

        var dataDate = await _source.GetDataDateAsync(table, cancellationToken);
        _memory.Set(key, dataDate, DataDateMemoryTtl);
        return dataDate;
    }

    private void ForgetDataDate(string table) => _memory.Remove(DataDateKey(table));

    private async Task SaveSafelyAsync(
        ReportQueryPlan plan, string hash, string requestJson, StoredReportResult computed, CancellationToken cancellationToken)
    {
        try
        {
            await _store.SaveAsync(plan.Catalog.ReportId, hash, requestJson, computed, _currentUser.UserId, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Kalıcı önbelleğe yazılamaması sonucu göstermeye engel değil.
            _logger.LogWarning(ex, "Rapor sonucu önbelleğe yazılamadı ({Report}).", plan.Catalog.ReportCode);
        }
    }

    private async Task TouchSafelyAsync(string hash, CancellationToken cancellationToken)
    {
        try
        {
            await _store.TouchAsync(hash, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Rapor önbelleği kullanım bilgisi güncellenemedi.");
        }
    }

    private static ReportQueryOutcome Outcome(ReportResultSource source, StoredReportResult stored, ReportQueryPlan plan) => new()
    {
        Source = source,
        Result = stored.Result,
        DataDate = stored.DataDate,
        CalculatedAt = stored.CalculatedAt,
        QueryDurationMs = stored.QueryDurationMs,
        MeasureVersions = plan.MeasureVersions,
        GroupFields = GroupFields(plan),
        SeriesField = SeriesField(plan),
        Measures = plan.Catalog.Measures,
    };

    private static IReadOnlyList<ReportFieldInfo> GroupFields(ReportQueryPlan plan)
    {
        var groupable = plan.Catalog.ToDefinitionInfo().GroupableFields.ToDictionary(f => f.Column);
        return plan.GroupBy.Take(plan.RowLevels).Select(g => groupable[g.Column]).ToList();
    }

    private static ReportFieldInfo? SeriesField(ReportQueryPlan plan) =>
        plan.SeriesColumn is { } column
            ? plan.Catalog.ToDefinitionInfo().GroupableFields.First(f => f.Column == column)
            : null;

    private static string ResultKey(string hash) => $"report-result:{hash}";

    private static string DataDateKey(string table) => $"report-datadate:{table}";
}
