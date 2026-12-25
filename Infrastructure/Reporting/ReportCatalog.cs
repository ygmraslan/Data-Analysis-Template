using System.Text.Json;
using DataAnalysis.Application.Common;
using DataAnalysis.Application.Features.Reporting.Common;
using DataAnalysis.Application.Features.Reporting.Models;
using DataAnalysis.Domain.Entities.Reporting;
using DataAnalysis.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace DataAnalysis.Infrastructure.Reporting;

/// <summary>Sorguda kullanılacak temel ölçü: yayındaki sürümüyle.</summary>
public sealed record ReportBaseMeasure(int MeasureId, string Code, int VersionNo, string Column);

/// <summary>
/// Bir raporun katalog bilgisi: kaynak tablo, alanlar, rapor filtreleri,
/// ölçüler (yayındaki sürümleriyle) ve sorguda toplanacak temel ölçüler.
/// </summary>
public sealed class ReportCatalog
{
    public required int ReportId { get; init; }
    public required string ReportCode { get; init; }
    public required string ReportName { get; init; }
    public required string Table { get; init; }

    /// <summary>Kaynağın etkin alanları, kolon adına göre (büyük/küçük harf duyarsız).</summary>
    public required IReadOnlyDictionary<string, ReportField> Fields { get; init; }

    /// <summary>Raporun filtre tanımları, sırasıyla.</summary>
    public required IReadOnlyList<ReportFilter> ReportFilters { get; init; }

    /// <summary>Raporun ölçüleri ve formüllerinde geçen diğer ölçüler.</summary>
    public required IReadOnlyList<ReportMeasureInfo> Measures { get; init; }

    /// <summary>
    /// Sorguda toplanacak temel ölçüler: doğrudan rapordakiler ve hesaplanan
    /// ölçülerin formüllerinde geçenler. Ölçü Id sırasıyla.
    /// </summary>
    public required IReadOnlyList<ReportBaseMeasure> BaseMeasures { get; init; }

    /// <summary>
    /// Zaman serisi alanı: kırılabilen ilk zaman alanı (PROFITABILITY'ta poliçe yılı).
    /// Grafik, kartlar ve Excel'in yıl matrisi bu alana göredir.
    /// </summary>
    public ReportField? SeriesField => Fields.Values
        .Where(f => f.IsTime && f.CanGroup)
        .OrderBy(f => f.SortOrder)
        .ThenBy(f => f.Id)
        .FirstOrDefault();

    public ReportDefinitionInfo ToDefinitionInfo() => new()
    {
        Code = ReportCode,
        Name = ReportName,
        SeriesColumn = SeriesField?.ColumnName,
        MaxRowFields = ReportQueryPlan.MaxGroupLevels,
        GroupableFields = Fields.Values
            .Where(f => f.CanGroup)
            .OrderBy(f => f.SortOrder)
            .Select(f => new ReportFieldInfo
            {
                Column = f.ColumnName,
                DisplayName = f.DisplayName,
                Type = f.FieldType.ToString(),
                FilterGroup = f.FilterGroup,
                IsTime = f.IsTime,
            })
            .ToList(),
        Filters = ReportFilters
            .Select(f => new ReportFilterInfo
            {
                Column = f.Field.ColumnName,
                DisplayName = f.Field.DisplayName,
                Type = f.Field.FieldType.ToString(),
                FilterGroup = f.Field.FilterGroup,
                IsPinned = f.IsPinned,
                IsRequired = f.IsRequired,
                IsSingleSelect = f.IsSingleSelect,
                Level = f.Field.Level.ToString(),
            })
            .ToList(),
        Measures = Measures,
    };

    public static async Task<Result<ReportCatalog>> LoadAsync(
        AppDbContext context, string reportCode, CancellationToken cancellationToken)
    {
        var report = await context.ReportDefinitions
            .AsNoTracking()
            .Include(r => r.DataSource)
            .Include(r => r.Measures)
            .Include(r => r.Filters).ThenInclude(f => f.Field)
            .AsSplitQuery()
            .FirstOrDefaultAsync(r => r.Code == reportCode && r.IsActive, cancellationToken);

        if (report is null || !report.DataSource.IsActive)
            return Result<ReportCatalog>.Fail("Rapor bulunamadı.", ErrorCodes.Reporting.ReportNotFound);

        var dataSourceId = report.DataSourceId;

        var fields = await context.ReportFields
            .AsNoTracking()
            .Where(f => f.DataSourceId == dataSourceId && f.IsActive)
            .ToListAsync(cancellationToken);

        // Yayındaki sürüm = en yüksek numaralı Published sürüm.
        var versions = (await context.MeasureVersions
                .AsNoTracking()
                .Include(v => v.Measure)
                .Where(v => v.Measure.DataSourceId == dataSourceId
                            && v.Measure.IsActive
                            && v.Status == MeasureVersionStatus.Published)
                .ToListAsync(cancellationToken))
            .GroupBy(v => v.MeasureId)
            .ToDictionary(g => g.Key, g => g.MaxBy(v => v.VersionNo)!);

        var fieldsById = fields.ToDictionary(f => f.Id);
        var fieldsByColumn = fields.GroupBy(f => f.ColumnName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var reportMeasures = report.Measures.ToDictionary(m => m.MeasureId);
        var expressions = new Dictionary<int, MeasureExpression>();
        var baseMeasures = new Dictionary<int, ReportBaseMeasure>();
        var order = new List<int>();
        var pending = new Queue<int>(report.Measures.OrderBy(m => m.SortOrder).Select(m => m.MeasureId));

        while (pending.TryDequeue(out var measureId))
        {
            if (order.Contains(measureId))
                continue;
            order.Add(measureId);

            if (!versions.TryGetValue(measureId, out var version))
                return Unsupported($"Ölçü {measureId} için yayında sürüm yok.");

            if (version.Kind == MeasureKind.Hesaplanan)
            {
                MeasureExpression expression;
                try
                {
                    expression = MeasureExpression.Parse(version.Expression ?? string.Empty);
                }
                catch (FormatException ex)
                {
                    return Unsupported($"{version.Measure.Code}: {ex.Message}");
                }

                expressions[measureId] = expression;
                foreach (var reference in expression.References)
                    pending.Enqueue(reference);
                continue;
            }

            if (version.Aggregation != MeasureAggregation.Sum
                || version.ConditionJson is not null
                || version.FieldId is not int fieldId
                || !fieldsById.TryGetValue(fieldId, out var field)
                || !field.CanAggregate)
                return Unsupported($"{version.Measure.Code} ölçüsü bu sürümde desteklenmiyor.");

            baseMeasures[measureId] = new ReportBaseMeasure(measureId, version.Measure.Code, version.VersionNo, field.ColumnName);
        }

        string NameOf(int id) => versions.TryGetValue(id, out var v) ? v.Name : $"ölçü {id}";

        var measures = order.Select(id =>
        {
            var version = versions[id];
            reportMeasures.TryGetValue(id, out var inReport);
            var sourceColumn = baseMeasures.TryGetValue(id, out var b) ? b.Column : null;
            var sourceLevel = sourceColumn is not null && fieldsByColumn.TryGetValue(sourceColumn, out var sf) ? sf.Level.ToString() : null;

            return new ReportMeasureInfo
            {
                MeasureId = id,
                Code = version.Measure.Code,
                Name = version.Name,
                Description = version.Description,
                Kind = version.Kind.ToString(),
                SourceColumn = sourceColumn,
                SourceLevel = sourceLevel,
                Expression = version.Expression,
                DisplayExpression = expressions.TryGetValue(id, out var e)
                    ? e.ToDisplay(NameOf)
                    : $"TOPLA({fieldsById[version.FieldId!.Value].DisplayName})",
                Format = version.Format.ToString(),
                Decimals = version.Decimals,
                ColorRule = ParseJson(version.ColorRuleJson),
                InReport = inReport is not null,
                IsVisibleByDefault = inReport?.IsVisibleByDefault ?? false,
                SortOrder = inReport?.SortOrder ?? int.MaxValue,
                VersionNo = version.VersionNo,
                PublishedDate = version.PublishedDate is { } p ? DateTime.SpecifyKind(p, DateTimeKind.Utc) : null,
            };
        }).ToList();

        return Result<ReportCatalog>.Ok(new ReportCatalog
        {
            ReportId = report.Id,
            ReportCode = report.Code,
            ReportName = report.Name,
            Table = report.DataSource.TableName,
            Fields = fields.ToDictionary(f => f.ColumnName, StringComparer.OrdinalIgnoreCase),
            ReportFilters = report.Filters.OrderBy(f => f.SortOrder).ToList(),
            Measures = measures,
            BaseMeasures = baseMeasures.Values.OrderBy(m => m.MeasureId).ToList(),
        });

        static Result<ReportCatalog> Unsupported(string message) =>
            Result<ReportCatalog>.Fail(message, ErrorCodes.Reporting.MeasureNotSupported);
    }

    private static JsonElement? ParseJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
