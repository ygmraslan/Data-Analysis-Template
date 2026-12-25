using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Dapper;
using DataAnalysis.Domain.Entities.Reporting;

namespace DataAnalysis.Infrastructure.SourceDb;

/// <summary>
/// Katalog tabanlı raporların kaynak veritabanı SQL'i. SQL'e yalnızca katalogdaki kolon ve
/// tablo adları girer; her ad kalıpla doğrulanır ve köşeli parantezle yazılır.
/// Kullanıcının seçtiği değerler her zaman parametredir.
///
/// Metin kolonlar kırpılır ve boş metin NULL sayılır; böylece "(Boş)" tek bir
/// değer olarak görünür ve filtrede de aynı ifade kullanılır.
/// </summary>
public static partial class ReportSqlBuilder
{
    public sealed record Field(string Column, ReportFieldType Type);

    public sealed record Filter(Field Field, IReadOnlyList<string?> Values, bool Exclude);

    public sealed record Measure(string Code, string Column);

    public sealed record Query(string Sql, DynamicParameters Parameters);

    /// <summary>Kaynak tablo yeniden oluşturulurken (ETL) sorgu beklemesin diye her okuma NOLOCK'tur.</summary>
    private const string TableHint = "WITH (NOLOCK)";

    [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]{0,127}$")]
    private static partial Regex IdentifierPattern();

    /// <summary>
    /// Kırılım başına temel toplamlar. Kırılım yoksa tek satır döner.
    /// Kolonlar: k0..kN (kırılım anahtarları, kolonun kendi tipinde), m0..mN (toplamlar, decimal).
    /// </summary>
    public static Query BuildAggregate(
        string table,
        IReadOnlyList<Field> groupBy,
        IReadOnlyList<Measure> measures,
        IReadOnlyList<Filter> filters)
    {
        if (measures.Count == 0)
            throw new ArgumentException("En az bir ölçü gerekli.", nameof(measures));

        var parameters = new DynamicParameters();
        var keys = groupBy.Select(ValueExpression).ToList();

        var select = new List<string>();
        select.AddRange(keys.Select((k, i) => $"{k} AS [k{i}]"));
        select.AddRange(measures.Select((m, i) =>
            $"CAST(ISNULL(SUM({Quote(m.Column)}), 0) AS decimal(38, 4)) AS [m{i}]"));

        var sql = new StringBuilder()
            .Append("SELECT ").AppendJoin(", ", select)
            .Append(" FROM ").Append(QuoteTable(table)).Append(' ').Append(TableHint)
            .Append(BuildWhere(filters, parameters));

        if (keys.Count > 0)
            sql.Append(" GROUP BY ").AppendJoin(", ", keys);

        return new Query(sql.ToString(), parameters);
    }

    /// <summary>Bir alanın farklı değerleri, sıralı; kesildiğini anlamak için <paramref name="top"/> + 1 satır ister.</summary>
    public static Query BuildDistinctValues(string table, Field field, IReadOnlyList<Filter> filters, int top)
    {
        var parameters = new DynamicParameters();
        parameters.Add("top", top + 1);

        var sql = new StringBuilder()
            .Append("SELECT DISTINCT TOP (@top) ").Append(ValueExpression(field)).Append(" AS [v]")
            .Append(" FROM ").Append(QuoteTable(table)).Append(' ').Append(TableHint)
            .Append(BuildWhere(filters, parameters))
            .Append(" ORDER BY [v]");

        return new Query(sql.ToString(), parameters);
    }

    /// <summary>
    /// Kaynak tablonun oluşturulma zamanı, UTC. Tablo yoksa ya da okuma yetkisi
    /// yoksa (ETL tabloyu yeniden kurarken) NULL döner.
    /// </summary>
    public static Query BuildDataDate(string table)
    {
        QuoteTable(table); // ad doğrulaması
        var parameters = new DynamicParameters();
        parameters.Add("table", table);

        const string sql =
            "SELECT DATEADD(MINUTE, DATEDIFF(MINUTE, GETDATE(), GETUTCDATE()), o.create_date) " +
            "FROM sys.objects o WHERE o.object_id = OBJECT_ID(@table)";

        return new Query(sql, parameters);
    }

    private static string BuildWhere(IReadOnlyList<Filter> filters, DynamicParameters parameters)
    {
        var sb = new StringBuilder();

        for (var i = 0; i < filters.Count; i++)
        {
            var condition = FilterCondition(filters[i], $"f{i}", parameters);
            if (condition is not null)
                sb.Append(sb.Length == 0 ? " WHERE " : " AND ").Append(condition);
        }

        return sb.ToString();
    }

    private static string? FilterCondition(Filter filter, string parameterName, DynamicParameters parameters)
    {
        var expr = ValueExpression(filter.Field);
        var includesNull = filter.Values.Any(v => v is null);
        var nonNull = filter.Values.Where(v => v is not null).Select(v => v!).ToArray();

        if (nonNull.Length == 0 && !includesNull)
            return null;

        if (nonNull.Length > 0)
        {
            if (filter.Field.Type == ReportFieldType.Number)
                parameters.Add(parameterName, nonNull.Select(ParseNumber).ToArray());
            else
                parameters.Add(parameterName, nonNull);
        }

        var inList = $"{expr} IN @{parameterName}";

        if (!filter.Exclude)
        {
            if (nonNull.Length == 0) return $"{expr} IS NULL";
            return includesNull ? $"({inList} OR {expr} IS NULL)" : inList;
        }

        // Hariç tutmada NULL satırlar, NULL da seçilmediyse korunur (NOT IN NULL'ı eler).
        if (nonNull.Length == 0) return $"{expr} IS NOT NULL";
        return includesNull
            ? $"({expr} IS NOT NULL AND {expr} NOT IN @{parameterName})"
            : $"({expr} IS NULL OR {expr} NOT IN @{parameterName})";
    }

    public static bool TryParseNumber(string value, out long number) =>
        long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number);

    private static long ParseNumber(string value) =>
        TryParseNumber(value, out var n)
            ? n
            : throw new ArgumentException($"Sayısal alan için geçersiz değer: {value}");

    /// <summary>Filtrede kullanılan ifade: metin kırpılır, boş metin NULL olur.</summary>
    private static string ValueExpression(Field field) =>
        field.Type == ReportFieldType.Text
            ? $"NULLIF(TRIM({Quote(field.Column)}), '')"
            : Quote(field.Column);

    public static string Quote(string identifier) =>
        IdentifierPattern().IsMatch(identifier)
            ? $"[{identifier}]"
            : throw new ArgumentException($"Geçersiz kolon adı: {identifier}");

    public static string QuoteTable(string table)
    {
        var parts = table.Split('.');
        if (parts.Length is < 1 or > 2)
            throw new ArgumentException($"Geçersiz tablo adı: {table}");
        return string.Join('.', parts.Select(Quote));
    }
}
