using System.Text.Json;
using DataAnalysis.Application.Common;
using DataAnalysis.Application.Features.Reporting.Common;
using DataAnalysis.Application.Features.Reporting.Measures;
using DataAnalysis.Domain.Entities.Reporting;
using DataAnalysis.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace DataAnalysis.Infrastructure.Reporting;

/// <summary>
/// Ölçü editörünün okuma tarafı: raporun veri kaynağındaki ölçüler ve sürüm
/// geçmişleri. Yayındaki sürüm, en yüksek numaralı Published kayıttır
/// (<see cref="ReportCatalog"/> ile aynı kural).
/// </summary>
public class MeasureAdminService : IMeasureAdminService
{
    private readonly AppDbContext _context;

    public MeasureAdminService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Result<IReadOnlyList<MeasureListItem>>> ListAsync(
        string reportCode, CancellationToken cancellationToken = default)
    {
        var scope = await LoadScopeAsync(reportCode, cancellationToken);
        if (scope is null)
            return Result<IReadOnlyList<MeasureListItem>>.Fail("Rapor bulunamadı.", ErrorCodes.Reporting.ReportNotFound);

        var current = scope.CurrentVersions();

        // Yayındaki formüllerde kim kime başvuruyor: "bu ölçüyü değiştirirsem neler etkilenir".
        var usedBy = new Dictionary<int, List<string>>();
        foreach (var (id, version) in current)
        {
            if (version.Kind != MeasureKind.Hesaplanan || TryParse(version.Expression) is not { } expression)
                continue;
            foreach (var reference in expression.References)
                (usedBy.TryGetValue(reference, out var list) ? list : usedBy[reference] = []).Add(version.Name);
        }

        var items = scope.Measures.Select(m =>
        {
            var versions = scope.VersionsOf(m.Id);
            current.TryGetValue(m.Id, out var published);
            var latest = versions.MaxBy(v => v.VersionNo);
            var shown = published ?? latest;
            var draft = latest is { Status: MeasureVersionStatus.Draft } && latest.VersionNo > (published?.VersionNo ?? 0)
                ? latest
                : null;
            scope.ReportMeasures.TryGetValue(m.Id, out var inReport);

            return new MeasureListItem
            {
                MeasureId = m.Id,
                Code = m.Code,
                Kind = shown?.Kind.ToString() ?? string.Empty,
                Name = shown?.Name ?? m.Code,
                Description = shown?.Description,
                DisplayExpression = shown is null ? null : scope.Display(shown, current),
                Explanation = shown is null ? null : scope.Explain(shown, current),
                SourceField = shown is null ? null : scope.SourceField(shown),
                Format = shown?.Format.ToString() ?? string.Empty,
                Decimals = shown?.Decimals ?? 0,
                PublishedVersionNo = published?.VersionNo,
                PublishedDate = Utc(published?.PublishedDate),
                DraftVersionNo = draft?.VersionNo,
                VersionCount = versions.Count,
                InReport = inReport is not null,
                SortOrder = inReport?.SortOrder,
                IsVisibleByDefault = inReport?.IsVisibleByDefault ?? false,
                UsedBy = usedBy.TryGetValue(m.Id, out var users) ? users.Order(StringComparer.Create(Turkish, true)).ToList() : [],
                IsLocked = ProfitabilityScreenMeasures.Codes.Contains(m.Code),
            };
        })
        // Rapordakiler sütun sırasıyla, ardından formül yardımcıları ve kullanılmayanlar.
        .OrderBy(x => x.InReport ? 0 : 1)
        .ThenBy(x => x.SortOrder ?? int.MaxValue)
        .ThenBy(x => x.Kind == nameof(MeasureKind.Temel) ? 0 : 1)
        .ThenBy(x => x.Name, StringComparer.Create(Turkish, true))
        .ToList();

        return Result<IReadOnlyList<MeasureListItem>>.Ok(items);
    }

    public async Task<Result<MeasureHistory>> HistoryAsync(
        string reportCode, int measureId, CancellationToken cancellationToken = default)
    {
        var scope = await LoadScopeAsync(reportCode, cancellationToken);
        if (scope is null)
            return Result<MeasureHistory>.Fail("Rapor bulunamadı.", ErrorCodes.Reporting.ReportNotFound);

        var measure = scope.Measures.FirstOrDefault(m => m.Id == measureId);
        if (measure is null)
            return Result<MeasureHistory>.Fail("Ölçü bulunamadı.", ErrorCodes.Reporting.MeasureNotFound);

        var versions = scope.VersionsOf(measureId);
        var current = scope.CurrentVersions();
        current.TryGetValue(measureId, out var published);

        var userIds = versions.SelectMany(v => new[] { v.CreatedBy, v.PublishedBy })
            .OfType<int>().Distinct().ToList();
        var names = await _context.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => $"{u.FirstName} {u.LastName}".Trim(), cancellationToken);

        string? NameOf(int? id) => id is { } i && names.TryGetValue(i, out var n) ? n : null;

        var infos = versions
            .OrderByDescending(v => v.VersionNo)
            .Select(v => new MeasureVersionInfo
            {
                VersionNo = v.VersionNo,
                State = v.VersionNo == published?.VersionNo ? "Current"
                    : v.Status == MeasureVersionStatus.Published ? "Previous"
                    : v.VersionNo > (published?.VersionNo ?? 0) ? "Draft"
                    : "Discarded",
                Name = v.Name,
                Description = v.Description,
                Kind = v.Kind.ToString(),
                SourceField = scope.SourceField(v),
                Expression = v.Expression,
                DisplayExpression = scope.Display(v, current),
                Explanation = scope.Explain(v, current),
                Format = v.Format.ToString(),
                Decimals = v.Decimals,
                ColorRule = ParseJson(v.ColorRuleJson),
                ChangeNote = v.ChangeNote,
                CreatedDate = Utc(v.CreatedDate)!.Value,
                CreatedByName = NameOf(v.CreatedBy),
                PublishedDate = Utc(v.PublishedDate),
                PublishedByName = NameOf(v.PublishedBy),
            })
            .ToList();

        return Result<MeasureHistory>.Ok(new MeasureHistory { MeasureId = measure.Id, Code = measure.Code, Versions = infos });
    }

    // ------------------------------------------------------------------ kapsam

    private static readonly System.Globalization.CultureInfo Turkish = System.Globalization.CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Raporun veri kaynağındaki etkin ölçüler, bütün sürümleri, alanlar ve rapor sütunları.</summary>
    private sealed class Scope
    {
        public required List<Measure> Measures { get; init; }
        public required ILookup<int, MeasureVersion> Versions { get; init; }
        public required Dictionary<int, ReportField> Fields { get; init; }
        public required Dictionary<int, ReportMeasure> ReportMeasures { get; init; }

        public List<MeasureVersion> VersionsOf(int measureId) => Versions[measureId].ToList();

        public Dictionary<int, MeasureVersion> CurrentVersions() =>
            Measures
                .Select(m => Versions[m.Id].Where(v => v.Status == MeasureVersionStatus.Published).MaxBy(v => v.VersionNo))
                .OfType<MeasureVersion>()
                .ToDictionary(v => v.MeasureId);

        /// <summary>Formülü bugünkü ölçü adlarıyla yazar; temel ölçüde TOPLA(kolon).</summary>
        public string? Display(MeasureVersion v, IReadOnlyDictionary<int, MeasureVersion> current)
        {
            if (v.Kind == MeasureKind.Temel)
                return v.FieldId is { } f && Fields.TryGetValue(f, out var field) ? $"TOPLA({field.DisplayName})" : null;

            if (TryParse(v.Expression) is not { } expression)
                return v.Expression;

            return expression.ToDisplay(id => current.TryGetValue(id, out var c) ? c.Name
                : Versions[id].MaxBy(x => x.VersionNo)?.Name ?? $"ölçü {id}");
        }

        public string? SourceField(MeasureVersion v) =>
            v.FieldId is { } f && Fields.TryGetValue(f, out var field) ? field.DisplayName : null;

        /// <summary>Hesaplanan sürümün Türkçe anlatımı, bugünkü ölçü adları ve biçimleriyle.</summary>
        public FormulaExplanation? Explain(MeasureVersion v, IReadOnlyDictionary<int, MeasureVersion> current)
        {
            if (v.Kind != MeasureKind.Hesaplanan || TryParse(v.Expression) is not { } expression)
                return null;

            return expression.Explain(id =>
            {
                var shown = current.TryGetValue(id, out var c) ? c : Versions[id].MaxBy(x => x.VersionNo);
                var code = Measures.FirstOrDefault(m => m.Id == id)?.Code ?? $"ölçü {id}";
                return new ExplainedMeasure(shown?.Name ?? code, code, shown?.Format ?? MeasureFormat.Number);
            });
        }
    }

    private async Task<Scope?> LoadScopeAsync(string reportCode, CancellationToken cancellationToken)
    {
        var report = await _context.ReportDefinitions
            .AsNoTracking()
            .Include(r => r.Measures)
            .FirstOrDefaultAsync(r => r.Code == reportCode && r.IsActive, cancellationToken);
        if (report is null)
            return null;

        var measures = await _context.Measures
            .AsNoTracking()
            .Where(m => m.DataSourceId == report.DataSourceId && m.IsActive)
            .ToListAsync(cancellationToken);
        var ids = measures.Select(m => m.Id).ToList();

        var versions = await _context.MeasureVersions
            .AsNoTracking()
            .Where(v => ids.Contains(v.MeasureId))
            .ToListAsync(cancellationToken);

        var fields = await _context.ReportFields
            .AsNoTracking()
            .Where(f => f.DataSourceId == report.DataSourceId)
            .ToDictionaryAsync(f => f.Id, cancellationToken);

        return new Scope
        {
            Measures = measures,
            Versions = versions.ToLookup(v => v.MeasureId),
            Fields = fields,
            ReportMeasures = report.Measures.ToDictionary(m => m.MeasureId),
        };
    }

    private static MeasureExpression? TryParse(string? expression)
    {
        if (string.IsNullOrWhiteSpace(expression)) return null;
        try { return MeasureExpression.Parse(expression); }
        catch (FormatException) { return null; }
    }

    private static DateTime? Utc(DateTime? value) =>
        value is { } d ? DateTime.SpecifyKind(d, DateTimeKind.Utc) : null;

    private static JsonElement? ParseJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
