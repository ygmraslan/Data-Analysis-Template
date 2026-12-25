using System.Globalization;
using System.Text.Json;
using DataAnalysis.Application.Common;
using DataAnalysis.Application.Features.Reporting.SavedViews;
using DataAnalysis.Domain.Entities.Reporting;
using DataAnalysis.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace DataAnalysis.Infrastructure.Reporting;

/// <summary>
/// "Görünümlerim": kullanıcının kendi kaydettiği rapor kurulumları (ReportSavedViews).
/// Silme yumuşaktır (IsDeleted); aynı ad silinmiş bir görünümle çakışmaz (indeks süzgeçli).
/// </summary>
public class ReportSavedViewService : IReportSavedViewService
{
    public const int MaxNameLength = 100;
    public const int MaxStateBytes = 64 * 1024;
    public const int MaxViewsPerUser = 50;

    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    private readonly AppDbContext _context;

    public ReportSavedViewService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Result<IReadOnlyList<SavedViewInfo>>> ListAsync(
        string reportCode, int userId, CancellationToken cancellationToken = default)
    {
        var reportId = await ReportIdAsync(reportCode, cancellationToken);
        if (reportId is null)
            return Result<IReadOnlyList<SavedViewInfo>>.Fail("Rapor bulunamadı.", ErrorCodes.Reporting.ReportNotFound);

        var rows = await _context.ReportSavedViews
            .AsNoTracking()
            .Where(v => v.ReportDefinitionId == reportId && v.CreatedBy == userId)
            .OrderBy(v => v.Name)
            .ToListAsync(cancellationToken);

        return Result<IReadOnlyList<SavedViewInfo>>.Ok(rows.Select(ToInfo).ToList());
    }

    public async Task<Result<SavedViewInfo>> CreateAsync(
        string reportCode, int userId, string name, JsonElement state, CancellationToken cancellationToken = default)
    {
        var reportId = await ReportIdAsync(reportCode, cancellationToken);
        if (reportId is null)
            return Result<SavedViewInfo>.Fail("Rapor bulunamadı.", ErrorCodes.Reporting.ReportNotFound);

        if (Validate(ref name, state, out var stateJson) is { } invalid)
            return Result<SavedViewInfo>.Fail(invalid, ErrorCodes.Reporting.ViewInvalid);

        var mine = _context.ReportSavedViews.Where(v => v.ReportDefinitionId == reportId && v.CreatedBy == userId);

        if (await mine.CountAsync(cancellationToken) >= MaxViewsPerUser)
            return Result<SavedViewInfo>.Fail(
                $"En fazla {MaxViewsPerUser} görünüm kaydedilebilir; kullanmadıklarınızı silin.", ErrorCodes.Reporting.ViewLimit);

        if (await NameTakenAsync(mine, name, exceptId: null, cancellationToken))
            return NameTaken(name);

        var view = new ReportSavedView
        {
            ReportDefinitionId = reportId.Value,
            Name = name,
            StateJson = stateJson,
            CreatedBy = userId,
        };
        _context.ReportSavedViews.Add(view);
        await _context.SaveChangesAsync(cancellationToken);

        return Result<SavedViewInfo>.Ok(ToInfo(view), "Görünüm kaydedildi.");
    }

    public async Task<Result<SavedViewInfo>> UpdateAsync(
        string reportCode, int userId, int id, string? name, JsonElement? state, CancellationToken cancellationToken = default)
    {
        var reportId = await ReportIdAsync(reportCode, cancellationToken);
        var mine = _context.ReportSavedViews.Where(v => v.ReportDefinitionId == reportId && v.CreatedBy == userId);

        var view = await mine.FirstOrDefaultAsync(v => v.Id == id, cancellationToken);
        if (view is null)
            return Result<SavedViewInfo>.Fail("Görünüm bulunamadı.", ErrorCodes.Reporting.ViewNotFound);

        var newName = name ?? view.Name;
        if (Validate(ref newName, state ?? JsonDocument.Parse(view.StateJson).RootElement, out var stateJson) is { } invalid)
            return Result<SavedViewInfo>.Fail(invalid, ErrorCodes.Reporting.ViewInvalid);

        if (await NameTakenAsync(mine, newName, exceptId: id, cancellationToken))
            return NameTaken(newName);

        view.Name = newName;
        if (state is not null) view.StateJson = stateJson;
        view.UpdatedBy = userId;
        await _context.SaveChangesAsync(cancellationToken);

        return Result<SavedViewInfo>.Ok(ToInfo(view), "Görünüm güncellendi.");
    }

    public async Task<Result> DeleteAsync(string reportCode, int userId, int id, CancellationToken cancellationToken = default)
    {
        var reportId = await ReportIdAsync(reportCode, cancellationToken);
        var view = await _context.ReportSavedViews
            .FirstOrDefaultAsync(v => v.Id == id && v.ReportDefinitionId == reportId && v.CreatedBy == userId, cancellationToken);
        if (view is null)
            return Result.Fail("Görünüm bulunamadı.", ErrorCodes.Reporting.ViewNotFound);

        view.IsDeleted = true;
        view.DeletedDate = DateTime.UtcNow;
        view.DeletedBy = userId;
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Ok("Görünüm silindi.");
    }

    private Task<int?> ReportIdAsync(string reportCode, CancellationToken cancellationToken) =>
        _context.ReportDefinitions
            .Where(r => r.Code == reportCode && r.IsActive)
            .Select(r => (int?)r.Id)
            .FirstOrDefaultAsync(cancellationToken);

    /// <summary>Ad büyük/küçük harfe duyarsız tekildir: "Kasko yenileme" ile "kasko Yenileme" aynı ad.</summary>
    private static async Task<bool> NameTakenAsync(
        IQueryable<ReportSavedView> mine, string name, int? exceptId, CancellationToken cancellationToken)
    {
        var names = await mine.Where(v => exceptId == null || v.Id != exceptId)
            .Select(v => v.Name).ToListAsync(cancellationToken);
        // Türkçe kurallarla: sunucunun kültürü ne olursa olsun "YAKIT" = "yakıt", "İL" = "il".
        return names.Any(n => string.Compare(n, name, Turkish, CompareOptions.IgnoreCase) == 0);
    }

    private static Result<SavedViewInfo> NameTaken(string name) =>
        Result<SavedViewInfo>.Fail($"\"{name}\" adında bir görünümünüz zaten var.", ErrorCodes.Reporting.ViewNameTaken);

    private static string? Validate(ref string name, JsonElement state, out string stateJson)
    {
        stateJson = string.Empty;
        name = (name ?? string.Empty).Trim();

        if (name.Length == 0)
            return "Görünüm adı boş olamaz.";
        if (name.Length > MaxNameLength)
            return $"Görünüm adı en fazla {MaxNameLength} karakter olabilir.";
        if (state.ValueKind != JsonValueKind.Object)
            return "Görünüm içeriği geçersiz.";

        stateJson = state.GetRawText();
        if (System.Text.Encoding.UTF8.GetByteCount(stateJson) > MaxStateBytes)
            return "Görünüm çok büyük; filtre seçimlerini azaltın.";

        return null;
    }

    private static SavedViewInfo ToInfo(ReportSavedView v) => new()
    {
        Id = v.Id,
        Name = v.Name,
        State = JsonDocument.Parse(v.StateJson).RootElement.Clone(),
        CreatedDate = v.CreatedDate,
        UpdatedDate = v.UpdatedDate,
    };
}
