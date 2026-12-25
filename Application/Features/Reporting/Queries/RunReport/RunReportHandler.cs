using System.Globalization;
using DataAnalysis.Application.Common;
using DataAnalysis.Application.Features.Reporting.Abstractions;
using DataAnalysis.Application.Features.Reporting.Common;
using DataAnalysis.Application.Features.Reporting.Models;
using MediatR;

namespace DataAnalysis.Application.Features.Reporting.Queries.RunReport;

public sealed class RunReportHandler : IRequestHandler<RunReportQuery, Result<ReportView>>
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private readonly IReportQueryService _service;

    public RunReportHandler(IReportQueryService service)
    {
        _service = service;
    }

    public async Task<Result<ReportView>> Handle(RunReportQuery query, CancellationToken cancellationToken)
    {
        var run = await _service.RunAsync(query.Request, cancellationToken);
        if (!run.Success)
            return Result<ReportView>.Fail(run.Message, run.Code);

        return Result<ReportView>.Ok(BuildView(run.Value!));
    }

    public static ReportView BuildView(ReportQueryOutcome outcome)
    {
        var view = new ReportView
        {
            Source = outcome.Source,
            DataDate = outcome.DataDate,
            CalculatedAt = outcome.CalculatedAt,
            QueryDurationMs = outcome.QueryDurationMs,
            GroupFields = outcome.GroupFields,
            SeriesField = outcome.SeriesField,
            Measures = outcome.Measures,
        };

        if (outcome.Result is not { } result)
            return view;

        var calculator = new MeasureCalculator(outcome.Measures);
        var codes = result.MeasureCodes;

        // Satır alanları sonuç kolonlarının başındadır; zaman serisi alanı ya
        // onlardan biridir ya da sona eklenmiştir.
        var levels = outcome.GroupFields.Count;
        var seriesIndex = outcome.SeriesField is { } s ? IndexOf(result.GroupColumns, s.Column) : -1;

        ReportViewNode Node(string? key, IReadOnlyCollection<ReportBaseRow> rows, int level)
        {
            var sums = new Dictionary<string, decimal>(codes.Count);
            for (var i = 0; i < codes.Count; i++)
                sums[codes[i]] = rows.Sum(r => r.Values[i]);

            return new ReportViewNode
            {
                Key = key,
                Values = calculator.Evaluate(sums),
                Children = level < levels ? Children(rows, level) : null,
            };
        }

        IReadOnlyList<ReportViewNode> Children(IEnumerable<ReportBaseRow> rows, int level) =>
            GroupOrdered(rows, level, outcome.GroupFields[level])
                .Select(g => Node(g.Key, g.ToList(), level + 1))
                .ToList();

        var total = Node(null, result.Rows.ToList(), level: 0);

        IReadOnlyList<ReportViewNode> series = seriesIndex < 0
            ? Array.Empty<ReportViewNode>()
            : GroupOrdered(result.Rows, seriesIndex, outcome.SeriesField!)
                .Select(g => Node(g.Key, g.ToList(), levels) with { Children = null })
                .ToList();

        return view with
        {
            Total = total with { Children = null },
            Rows = total.Children ?? Array.Empty<ReportViewNode>(),
            Series = series,
            Base = result,
        };
    }

    /// <summary>
    /// Satırları bir kolona göre ekrandaki sırayla gruplar: boş en sonda, sayılar
    /// sayı olarak, metinler Türkçe alfabeyle. Excel de aynı sırayı bununla kurar.
    /// </summary>
    public static IEnumerable<IGrouping<string?, ReportBaseRow>> GroupOrdered(
        IEnumerable<ReportBaseRow> rows, int keyIndex, ReportFieldInfo field) =>
        rows
            .GroupBy(r => r.Keys[keyIndex])
            .OrderBy(g => g.Key is null)
            .ThenBy(g => g.Key, KeyComparer(field));

    private static int IndexOf(IReadOnlyList<string> columns, string column)
    {
        for (var i = 0; i < columns.Count; i++)
            if (string.Equals(columns[i], column, StringComparison.OrdinalIgnoreCase))
                return i;
        return -1;
    }

    /// <summary>Sayısal alanlar sayı olarak, metinler Türkçe alfabeyle sıralanır.</summary>
    public static IComparer<string?> KeyComparer(ReportFieldInfo field) =>
        field.Type == "Number"
            ? Comparer<string?>.Create((a, b) =>
                decimal.TryParse(a, NumberStyles.Number, CultureInfo.InvariantCulture, out var x)
                && decimal.TryParse(b, NumberStyles.Number, CultureInfo.InvariantCulture, out var y)
                    ? x.CompareTo(y)
                    : string.CompareOrdinal(a, b))
            : StringComparer.Create(Turkish, ignoreCase: true);
}
