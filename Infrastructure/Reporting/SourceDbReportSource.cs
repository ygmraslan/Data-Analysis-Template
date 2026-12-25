using System.Data.Common;
using System.Diagnostics;
using System.Globalization;
using Dapper;
using DataAnalysis.Application.Features.Reporting.Models;
using DataAnalysis.Infrastructure.SourceDb;
using Microsoft.Data.SqlClient;

namespace DataAnalysis.Infrastructure.Reporting;

/// <summary>
/// Kaynak tablo şu an okunamıyor: ETL tabloyu yeniden oluşturuyor
/// (tablo yok ya da okuma yetkisi henüz verilmemiş).
/// </summary>
public sealed class ReportDataLoadingException(Exception? inner = null)
    : Exception("Kaynak tablo yükleniyor.", inner);

/// <summary>kaynak veritabanı giden rapor sorguları. Yalnızca okur.</summary>
public class SourceDbReportSource
{
    private const int AggregateTimeoutSeconds = 300;
    private const int ValuesTimeoutSeconds = 120;
    private const int DataDateTimeoutSeconds = 15;

    /// <summary>208: nesne yok · 229/230: yetki yok — ikisi de ETL'in tabloyu yeniden kurduğunu gösterir.</summary>
    private static readonly HashSet<int> LoadingErrorNumbers = [208, 229, 230];

    private readonly SourceDbConnection _source;

    public SourceDbReportSource(SourceDbConnection source)
    {
        _source = source;
    }

    /// <summary>Kaynak tablonun oluşturulma zamanı (UTC); tablo okunamıyorsa null.</summary>
    public async Task<DateTime?> GetDataDateAsync(string table, CancellationToken cancellationToken)
    {
        var query = ReportSqlBuilder.BuildDataDate(table);
        using var connection = _source.Create();

        var value = await connection.ExecuteScalarAsync<DateTime?>(new CommandDefinition(
            query.Sql, query.Parameters,
            commandTimeout: DataDateTimeoutSeconds,
            cancellationToken: cancellationToken));

        return value is null ? null : DateTime.SpecifyKind(value.Value, DateTimeKind.Utc);
    }

    public async Task<(ReportBaseResult Result, int DurationMs)> AggregateAsync(
        string table,
        IReadOnlyList<ReportSqlBuilder.Field> groupBy,
        IReadOnlyList<ReportSqlBuilder.Measure> measures,
        IReadOnlyList<ReportSqlBuilder.Filter> filters,
        CancellationToken cancellationToken)
    {
        var query = ReportSqlBuilder.BuildAggregate(table, groupBy, measures, filters);
        var stopwatch = Stopwatch.StartNew();
        var rows = new List<ReportBaseRow>();

        await RunReaderAsync(query, AggregateTimeoutSeconds, cancellationToken, reader =>
        {
            var keys = new string?[groupBy.Count];
            for (var i = 0; i < keys.Length; i++)
                keys[i] = ToKey(reader.GetValue(i));

            var values = new decimal[measures.Count];
            for (var i = 0; i < values.Length; i++)
                values[i] = reader.GetDecimal(groupBy.Count + i);

            rows.Add(new ReportBaseRow(keys, values));
        });

        var result = new ReportBaseResult
        {
            GroupColumns = groupBy.Select(f => f.Column).ToArray(),
            MeasureCodes = measures.Select(m => m.Code).ToArray(),
            Rows = rows,
        };

        return (result, (int)stopwatch.ElapsedMilliseconds);
    }

    public async Task<(IReadOnlyList<string?> Values, bool Truncated)> DistinctValuesAsync(
        string table,
        ReportSqlBuilder.Field field,
        IReadOnlyList<ReportSqlBuilder.Filter> filters,
        int top,
        CancellationToken cancellationToken)
    {
        var query = ReportSqlBuilder.BuildDistinctValues(table, field, filters, top);
        var values = new List<string?>();

        await RunReaderAsync(query, ValuesTimeoutSeconds, cancellationToken,
            reader => values.Add(ToKey(reader.GetValue(0))));

        var truncated = values.Count > top;
        if (truncated)
            values.RemoveAt(values.Count - 1);

        return (values, truncated);
    }

    private async Task RunReaderAsync(
        ReportSqlBuilder.Query query,
        int timeoutSeconds,
        CancellationToken cancellationToken,
        Action<DbDataReader> readRow)
    {
        try
        {
            using var connection = (DbConnection)_source.Create();
            await using var reader = await connection.ExecuteReaderAsync(new CommandDefinition(
                query.Sql, query.Parameters,
                commandTimeout: timeoutSeconds,
                cancellationToken: cancellationToken));

            while (await reader.ReadAsync(cancellationToken))
                readRow(reader);
        }
        catch (SqlException ex) when (LoadingErrorNumbers.Contains(ex.Number))
        {
            throw new ReportDataLoadingException(ex);
        }
    }

    private static string? ToKey(object value) => value switch
    {
        DBNull => null,
        string s => s,
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString(),
    };
}
