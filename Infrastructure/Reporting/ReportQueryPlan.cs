using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DataAnalysis.Application.Common;
using DataAnalysis.Application.Features.Reporting.Models;
using DataAnalysis.Domain.Entities.Reporting;
using DataAnalysis.Infrastructure.SourceDb;

namespace DataAnalysis.Infrastructure.Reporting;

/// <summary>
/// Doğrulanmış ve kanonik hâle getirilmiş istek. Filtreler kolon adına, değerler
/// kendi içinde sıralıdır; aynı anlamdaki iki istek aynı önbellek anahtarını üretir.
/// </summary>
public sealed class ReportQueryPlan
{
    public const int MaxGroupLevels = 3;
    public const int MaxFilterValues = 2000; // SQL Server parametre sınırı 2100
    public const int MaxValueLength = 500;

    public required ReportCatalog Catalog { get; init; }

    /// <summary>
    /// Sorgudaki kırılımlar: önce istenen satır alanları (sırasıyla), sonra —
    /// satır alanlarında yoksa — zaman serisi alanı. Grafik ve kartlar yıl
    /// bazında çalıştığı için satırlar yıla göre kırılmasa da yıl toplamları
    /// aynı sorgudan çıkar.
    /// </summary>
    public required IReadOnlyList<ReportSqlBuilder.Field> GroupBy { get; init; }

    /// <summary><see cref="GroupBy"/>'ın ilk kaç alanı ekrandaki satır alanıdır.</summary>
    public required int RowLevels { get; init; }

    /// <summary>Zaman serisi alanı (ör. YEAR); katalogda zaman alanı yoksa null.</summary>
    public string? SeriesColumn { get; init; }

    public required IReadOnlyList<ReportSqlBuilder.Filter> Filters { get; init; }

    public IReadOnlyList<ReportSqlBuilder.Measure> Measures =>
        Catalog.BaseMeasures.Select(m => new ReportSqlBuilder.Measure(m.Code, m.Column)).ToList();

    public IReadOnlyDictionary<string, int> MeasureVersions =>
        Catalog.BaseMeasures.ToDictionary(m => m.Code, m => m.VersionNo);

    public static Result<ReportQueryPlan> Create(ReportCatalog catalog, ReportQueryRequest request)
    {
        var groupBy = new List<ReportSqlBuilder.Field>();
        foreach (var column in request.GroupBy)
        {
            if (!catalog.Fields.TryGetValue(column, out var field) || !field.CanGroup)
                return Fail($"Kırılım alanı geçersiz: {column}", ErrorCodes.Reporting.InvalidField);
            if (groupBy.Any(g => g.Column == field.ColumnName))
                return Fail($"Kırılım alanı iki kez seçilmiş: {field.DisplayName}", ErrorCodes.Reporting.InvalidField);
            groupBy.Add(ToSqlField(field));
        }

        if (groupBy.Count > MaxGroupLevels)
            return Fail($"En fazla {MaxGroupLevels} kırılım seçilebilir.", ErrorCodes.Reporting.TooManyGroupLevels);

        var rowLevels = groupBy.Count;
        var series = catalog.SeriesField;
        if (series is not null && groupBy.All(g => g.Column != series.ColumnName))
            groupBy.Add(ToSqlField(series));

        var filters = NormalizeFilters(catalog, request.Filters, out var error);
        if (error is not null)
            return Result<ReportQueryPlan>.Fail(error.Message, error.Code);

        var requiredError = CheckReportFilterRules(catalog, filters!);
        if (requiredError is not null)
            return Result<ReportQueryPlan>.Fail(requiredError.Message, requiredError.Code);

        return Result<ReportQueryPlan>.Ok(new ReportQueryPlan
        {
            Catalog = catalog,
            GroupBy = groupBy,
            RowLevels = rowLevels,
            SeriesColumn = series?.ColumnName,
            Filters = filters!,
        });
    }

    /// <summary>
    /// Filtreleri doğrular ve kanonik sıraya koyar. Değer seçilmemiş filtre
    /// ("hepsi") düşer. Hata varsa <paramref name="error"/> dolar.
    /// </summary>
    public static IReadOnlyList<ReportSqlBuilder.Filter>? NormalizeFilters(
        ReportCatalog catalog, IReadOnlyList<ReportFilterValue> input, out Result? error)
    {
        error = null;
        var result = new List<ReportSqlBuilder.Filter>();
        var totalValues = 0;

        foreach (var filter in input)
        {
            if (!catalog.Fields.TryGetValue(filter.Column, out var field) || !field.CanFilter)
            {
                error = Result.Fail($"Filtre alanı geçersiz: {filter.Column}", ErrorCodes.Reporting.InvalidFilter);
                return null;
            }

            if (result.Any(f => f.Field.Column == field.ColumnName))
            {
                error = Result.Fail($"{field.DisplayName} filtresi iki kez gönderilmiş.", ErrorCodes.Reporting.InvalidFilter);
                return null;
            }

            var values = filter.Values
                .Select(v => v?.Trim())
                .Select(v => string.IsNullOrEmpty(v) ? null : v)
                .Distinct()
                .OrderBy(v => v, StringComparer.Ordinal) // null başta
                .ToList();

            if (values.Any(v => v is { Length: > MaxValueLength }))
            {
                error = Result.Fail($"{field.DisplayName} filtresinde çok uzun değer var.", ErrorCodes.Reporting.InvalidFilter);
                return null;
            }

            if (field.FieldType == ReportFieldType.Number
                && values.Any(v => v is not null && !ReportSqlBuilder.TryParseNumber(v, out _)))
            {
                error = Result.Fail($"{field.DisplayName} filtresi sayı bekliyor.", ErrorCodes.Reporting.InvalidFilter);
                return null;
            }

            if (values.Count == 0)
                continue;

            totalValues += values.Count;
            result.Add(new ReportSqlBuilder.Filter(ToSqlField(field), values, filter.Exclude));
        }

        if (totalValues > MaxFilterValues)
        {
            error = Result.Fail(
                $"Toplam en fazla {MaxFilterValues} filtre değeri seçilebilir; çok değer için \"hariç tut\" kullanın.",
                ErrorCodes.Reporting.TooManyValues);
            return null;
        }

        return result.OrderBy(f => f.Field.Column, StringComparer.Ordinal).ToList();
    }

    /// <summary>Raporun zorunlu (ör. ürün grubu) ve tek seçimli filtre kuralları.</summary>
    public static Result? CheckReportFilterRules(ReportCatalog catalog, IReadOnlyList<ReportSqlBuilder.Filter> filters)
    {
        foreach (var rule in catalog.ReportFilters)
        {
            var applied = filters.FirstOrDefault(f => f.Field.Column == rule.Field.ColumnName);

            if (rule.IsRequired && (applied is null || applied.Exclude))
                return Result.Fail($"{rule.Field.DisplayName} seçilmeli.", ErrorCodes.Reporting.RequiredFilterMissing);

            if (rule.IsSingleSelect && applied is not null && (applied.Values.Count != 1 || applied.Exclude))
                return Result.Fail($"{rule.Field.DisplayName} için tek değer seçilmeli.", ErrorCodes.Reporting.InvalidFilter);
        }

        return null;
    }

    /// <summary>
    /// Önbellek anahtarı: kanonik isteğin SHA-256'sı. Rapor, kırılım sırası,
    /// filtreler, temel ölçü sürümleri ve veri tarihi girer; formül değişikliği
    /// (hesaplanan ölçü) girmez çünkü saklanan yalnızca temel toplamlardır.
    /// </summary>
    public (string Hash, string Json) ComputeKey(DateTime dataDate)
    {
        var canonical = new
        {
            v = 1,
            report = Catalog.ReportCode,
            groupBy = GroupBy.Select(g => g.Column),
            filters = Filters.Select(f => new { column = f.Field.Column, exclude = f.Exclude, values = f.Values }),
            measures = new SortedDictionary<string, int>(
                MeasureVersions.ToDictionary(kv => kv.Key, kv => kv.Value), StringComparer.Ordinal),
            dataDate = DateTime.SpecifyKind(dataDate, DateTimeKind.Utc).ToString("O"),
        };

        var json = JsonSerializer.Serialize(canonical);
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
        return (hash, json);
    }

    private static ReportSqlBuilder.Field ToSqlField(ReportField field) => new(field.ColumnName, field.FieldType);

    private static Result<ReportQueryPlan> Fail(string message, string code) =>
        Result<ReportQueryPlan>.Fail(message, code);
}
