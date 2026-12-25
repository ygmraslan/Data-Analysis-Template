using System.Text.RegularExpressions;
using DataAnalysis.Domain.Entities.Reporting;
using DataAnalysis.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DataAnalysis.Persistence.SeedData;

/// <summary>
/// TEMPLATE: Karlılık Raporu'nun örnek kataloğu: kaynak tablo, alanlar, ölçüler ve rapor tanımı.
/// Tablo ve kolon adları yer tutucudur; ölçüler genel bilinen sigorta metrikleridir.
///
/// Yalnızca eksik kayıtları ekler; var olan kayda dokunmaz. Ölçüler ekrandan düzenlenir.
/// </summary>
public static class ReportingSeed
{
    public const string SampleDataSourceCode = "SAMPLE_SOURCE";
    public const string ProfitabilityReportCode = "PROFITABILITY";

    private sealed record FieldDef(
        string Column, string Display, ReportFieldType Type, string? FilterGroup,
        bool Filter = true, bool GroupBy = true, bool Aggregate = false,
        ReportFieldLevel Level = ReportFieldLevel.Police, bool IsTime = false);

    private static readonly FieldDef[] Fields =
    {
        new("YEAR", "Yıl", ReportFieldType.Number, "Genel", IsTime: true),
        new("MONTH", "Ay", ReportFieldType.Number, "Genel", IsTime: true),
        new("PRODUCT_GROUP", "Ürün grubu", ReportFieldType.Text, "Genel"),
        new("PRODUCT", "Ürün", ReportFieldType.Text, "Genel"),
        new("CHANNEL", "Satış kanalı", ReportFieldType.Text, "Genel"),

        new("BRAND", "Marka", ReportFieldType.Text, "Araç"),
        new("SEGMENT", "Segment", ReportFieldType.Text, "Araç"),
        new("VEHICLE_AGE", "Araç yaşı", ReportFieldType.Text, "Araç"),

        new("CUSTOMER_TYPE", "Müşteri türü", ReportFieldType.Text, "Müşteri"),
        new("REGION", "Bölge", ReportFieldType.Text, "Müşteri"),
        new("CITY", "İl", ReportFieldType.Text, "Müşteri"),

        new("CLAIM_CAUSE", "Hasar nedeni", ReportFieldType.Text, "Hasar", Level: ReportFieldLevel.Hasar),

        new("EARNED_PREMIUM", "Kazanılmış prim", ReportFieldType.Number, null, Filter: false, GroupBy: false, Aggregate: true),
        new("WRITTEN_PREMIUM", "Yazılan prim", ReportFieldType.Number, null, Filter: false, GroupBy: false, Aggregate: true),
        new("EXPOSURE", "Kazanılmış adet", ReportFieldType.Number, null, Filter: false, GroupBy: false, Aggregate: true),
        new("POLICY_COUNT", "Poliçe adedi", ReportFieldType.Number, null, Filter: false, GroupBy: false, Aggregate: true),
        new("PAID_LOSS", "Ödenen hasar", ReportFieldType.Number, null, Filter: false, GroupBy: false, Aggregate: true, Level: ReportFieldLevel.Hasar),
        new("OUTSTANDING_LOSS", "Muallak hasar", ReportFieldType.Number, null, Filter: false, GroupBy: false, Aggregate: true, Level: ReportFieldLevel.Hasar),
        new("CLAIM_COUNT", "Hasar adedi", ReportFieldType.Number, null, Filter: false, GroupBy: false, Aggregate: true, Level: ReportFieldLevel.Hasar),
    };

    /// <summary>Rapor filtreleri sırasıyla; ilk dördü üst şeritte açıkta durur.</summary>
    private static readonly string[] ReportFilterColumns =
    {
        "PRODUCT_GROUP", "PRODUCT", "CHANNEL", "BRAND",
        "MONTH", "SEGMENT", "VEHICLE_AGE", "CUSTOMER_TYPE", "REGION", "CITY", "CLAIM_CAUSE",
    };

    private const int PinnedFilterCount = 4;

    private sealed record BaseMeasureDef(string Code, string Name, string Column, MeasureFormat Format, int Decimals, string Description);

    private static readonly BaseMeasureDef[] BaseMeasures =
    {
        new("EARNED_PREMIUM", "Kazanılmış prim", "EARNED_PREMIUM", MeasureFormat.Currency, 0, "Kazanılmış prim toplamı."),
        new("PAID_LOSS", "Ödenen hasar", "PAID_LOSS", MeasureFormat.Currency, 0, "Ödenmiş hasar toplamı."),
        new("OUTSTANDING_LOSS", "Muallak hasar", "OUTSTANDING_LOSS", MeasureFormat.Currency, 0, "Açık hasar karşılığı toplamı."),
        new("CLAIM_COUNT", "Hasar adedi", "CLAIM_COUNT", MeasureFormat.Number, 0, "Hasar adedi toplamı."),
        new("EXPOSURE", "Kazanılmış adet", "EXPOSURE", MeasureFormat.Number, 0, "Kazanılmış poliçe yılı."),
        new("WRITTEN_PREMIUM", "Yazılan prim", "WRITTEN_PREMIUM", MeasureFormat.Currency, 0, "Yazılan prim toplamı."),
        new("POLICY_COUNT", "Poliçe adedi", "POLICY_COUNT", MeasureFormat.Number, 0, "Poliçe adedi toplamı."),
    };

    /// <summary>
    /// Hesaplanan ölçüler. Formülde başka ölçüye {ölçü:KOD} ile başvurulur;
    /// kaydederken kod, ölçünün Id'sine çevrilir ({ölçü:12}).
    /// </summary>
    private sealed record ComputedMeasureDef(string Code, string Name, string Expression, MeasureFormat Format, int Decimals, string Description, string? ColorRuleJson = null);

    private static readonly ComputedMeasureDef[] ComputedMeasures =
    {
        new("LOSS_RATIO", "Hasar/Prim",
            "BÖL({ölçü:PAID_LOSS} + {ölçü:OUTSTANDING_LOSS}; {ölçü:EARNED_PREMIUM})",
            MeasureFormat.Percent, 2, "(Ödenen + muallak hasar) / Kazanılmış prim.",
            """{"dangerAbove": 1.0}"""),
        new("FREQUENCY", "Frekans",
            "BÖL({ölçü:CLAIM_COUNT}; {ölçü:EXPOSURE})",
            MeasureFormat.Percent, 2, "Hasar adedi / Kazanılmış adet."),
        new("SEVERITY", "Ortalama hasar",
            "BÖL({ölçü:PAID_LOSS} + {ölçü:OUTSTANDING_LOSS}; {ölçü:CLAIM_COUNT})",
            MeasureFormat.Currency, 0, "(Ödenen + muallak hasar) / Hasar adedi."),
        new("AVG_EARNED_PREMIUM", "Ortalama kazanılmış prim",
            "BÖL({ölçü:EARNED_PREMIUM}; {ölçü:EXPOSURE})",
            MeasureFormat.Currency, 0, "Kazanılmış prim / Kazanılmış adet."),
        new("RISK_PREMIUM", "Risk primi",
            "{ölçü:FREQUENCY} * {ölçü:SEVERITY}",
            MeasureFormat.Currency, 0, "Frekans × Ortalama hasar."),
    };

    /// <summary>Raporda ölçü sırası: önce görünenler, ardından gizli olanlar.</summary>
    private static readonly (string Code, bool Visible)[] ReportMeasureOrder =
    {
        ("LOSS_RATIO", true),
        ("FREQUENCY", true),
        ("SEVERITY", true),
        ("POLICY_COUNT", true),
        ("WRITTEN_PREMIUM", true),
        ("EARNED_PREMIUM", true),
        ("PAID_LOSS", true),
        ("OUTSTANDING_LOSS", true),
        ("RISK_PREMIUM", false),
        ("AVG_EARNED_PREMIUM", false),
        ("CLAIM_COUNT", false),
        ("EXPOSURE", false),
    };

    public static async Task SeedAsync(AppDbContext context, ILogger logger)
    {
        var source = await context.ReportDataSources.FirstOrDefaultAsync(s => s.Code == SampleDataSourceCode);
        if (source is null)
        {
            source = new ReportDataSource
            {
                Code = SampleDataSourceCode,
                Name = "Örnek kaynak",
                ConnectionName = "SourceDbConnection",
                TableName = "dbo.YOUR_FACT_TABLE",
            };
            await context.ReportDataSources.AddAsync(source);
            await context.SaveChangesAsync();
            logger.LogInformation("Report data source {Code} created.", SampleDataSourceCode);
        }

        var fields = await SeedFieldsAsync(context, source.Id);
        var measures = await SeedMeasuresAsync(context, source.Id, fields, logger);
        await SeedReportAsync(context, source.Id, fields, measures, logger);
    }

    private static async Task<Dictionary<string, int>> SeedFieldsAsync(AppDbContext context, int sourceId)
    {
        var existing = await context.ReportFields
            .Where(f => f.DataSourceId == sourceId)
            .Select(f => f.ColumnName)
            .ToListAsync();

        var order = 0;
        foreach (var def in Fields)
        {
            order++;
            if (existing.Contains(def.Column))
                continue;

            await context.ReportFields.AddAsync(new ReportField
            {
                DataSourceId = sourceId,
                ColumnName = def.Column,
                DisplayName = def.Display,
                FieldType = def.Type,
                Level = def.Level,
                IsTime = def.IsTime,
                CanFilter = def.Filter,
                CanGroup = def.GroupBy,
                CanAggregate = def.Aggregate,
                FilterGroup = def.FilterGroup,
                SortOrder = order,
            });
        }

        await context.SaveChangesAsync();

        return await context.ReportFields
            .Where(f => f.DataSourceId == sourceId)
            .ToDictionaryAsync(f => f.ColumnName, f => f.Id);
    }

    private static async Task<Dictionary<string, int>> SeedMeasuresAsync(
        AppDbContext context, int sourceId, Dictionary<string, int> fields, ILogger logger)
    {
        var codes = await context.Measures
            .Where(m => m.DataSourceId == sourceId)
            .ToDictionaryAsync(m => m.Code, m => m.Id);

        foreach (var def in BaseMeasures)
        {
            if (codes.ContainsKey(def.Code))
                continue;

            var measure = NewMeasure(sourceId, def.Code, new MeasureVersion
            {
                Name = def.Name,
                Description = def.Description,
                Kind = MeasureKind.Temel,
                Aggregation = MeasureAggregation.Sum,
                FieldId = fields[def.Column],
                Format = def.Format,
                Decimals = def.Decimals,
            });
            await context.Measures.AddAsync(measure);
            await context.SaveChangesAsync();
            codes[def.Code] = measure.Id;
            logger.LogInformation("Measure {Code} created.", def.Code);
        }

        // Sırayla eklenir: bir formül yalnızca kendinden önce tanımlanan ölçüye başvurabilir.
        foreach (var def in ComputedMeasures)
        {
            if (codes.ContainsKey(def.Code))
                continue;

            var measure = NewMeasure(sourceId, def.Code, new MeasureVersion
            {
                Name = def.Name,
                Description = def.Description,
                Kind = MeasureKind.Hesaplanan,
                Expression = ResolveMeasureCodes(def.Expression, codes),
                Format = def.Format,
                Decimals = def.Decimals,
                ColorRuleJson = def.ColorRuleJson,
            });
            await context.Measures.AddAsync(measure);
            await context.SaveChangesAsync();
            codes[def.Code] = measure.Id;
            logger.LogInformation("Measure {Code} created.", def.Code);
        }

        return codes;
    }

    private static Measure NewMeasure(int sourceId, string code, MeasureVersion firstVersion)
    {
        firstVersion.VersionNo = 1;
        firstVersion.Status = MeasureVersionStatus.Published;
        firstVersion.PublishedDate = DateTime.UtcNow;
        firstVersion.ChangeNote = "İlk sürüm.";

        return new Measure
        {
            DataSourceId = sourceId,
            Code = code,
            Versions = { firstVersion },
        };
    }

    /// <summary>{ölçü:KOD} başvurularını {ölçü:Id} biçimine çevirir.</summary>
    private static string ResolveMeasureCodes(string expression, Dictionary<string, int> codes)
    {
        foreach (var (code, id) in codes.OrderByDescending(c => c.Key.Length))
            expression = expression.Replace($"{{ölçü:{code}}}", $"{{ölçü:{id}}}");

        if (Regex.IsMatch(expression, @"\{ölçü:[^0-9}]"))
            throw new InvalidOperationException($"Formülde tanımsız ölçü kodu var: {expression}");

        return expression;
    }

    private static async Task SeedReportAsync(
        AppDbContext context, int sourceId,
        Dictionary<string, int> fields, Dictionary<string, int> measures, ILogger logger)
    {
        var report = await context.ReportDefinitions
            .Include(r => r.Measures)
            .Include(r => r.Filters)
            .FirstOrDefaultAsync(r => r.Code == ProfitabilityReportCode);

        if (report is null)
        {
            report = new ReportDefinition
            {
                DataSourceId = sourceId,
                Code = ProfitabilityReportCode,
                Name = "Karlılık Raporu",
            };
            await context.ReportDefinitions.AddAsync(report);
            logger.LogInformation("Report definition {Code} created.", ProfitabilityReportCode);
        }

        for (var i = 0; i < ReportMeasureOrder.Length; i++)
        {
            var (code, visible) = ReportMeasureOrder[i];
            var measureId = measures[code];
            if (report.Measures.Any(m => m.MeasureId == measureId))
                continue;

            report.Measures.Add(new ReportMeasure
            {
                MeasureId = measureId,
                SortOrder = i + 1,
                IsVisibleByDefault = visible,
            });
        }

        for (var i = 0; i < ReportFilterColumns.Length; i++)
        {
            var column = ReportFilterColumns[i];
            var fieldId = fields[column];
            if (report.Filters.Any(f => f.FieldId == fieldId))
                continue;

            var isProductGroup = column == "PRODUCT_GROUP";
            report.Filters.Add(new ReportFilter
            {
                FieldId = fieldId,
                SortOrder = i + 1,
                IsPinned = i < PinnedFilterCount,
                IsRequired = isProductGroup,
                IsSingleSelect = isProductGroup,
            });
        }

        await context.SaveChangesAsync();
    }
}
