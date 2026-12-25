using System.Text.Json;
using DataAnalysis.Application.Features.Reporting.Models;
using DataAnalysis.Domain.Entities.Reporting;
using DataAnalysis.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace DataAnalysis.Infrastructure.Reporting;

/// <summary>Önbellekte saklanan sonuç: temel toplamlar ve hesaplama bilgisi.</summary>
public sealed record StoredReportResult(
    ReportBaseResult Result, DateTime DataDate, DateTime CalculatedAt, int QueryDurationMs);

/// <summary>
/// Kalıcı sonuç önbelleği (PostgreSQL ReportResultCaches). Anahtar istek
/// özetidir; veri tarihi anahtarın içinde olduğundan tablo her sabah yeniden
/// oluştuğunda eski sonuçlar kendiliğinden kullanılmaz olur ve
/// <see cref="RetentionDays"/> gün sonra silinir.
/// </summary>
public class ReportResultStore
{
    public const int RetentionDays = 30;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan CleanupInterval = TimeSpan.FromHours(1);
    private static long _lastCleanupTicks;

    private readonly AppDbContext _context;

    public ReportResultStore(AppDbContext context)
    {
        _context = context;
    }

    public async Task<StoredReportResult?> FindAsync(string hash, CancellationToken cancellationToken)
    {
        var row = await _context.ReportResultCaches
            .AsNoTracking()
            .Where(x => x.RequestHash == hash)
            .Select(x => new { x.ResultJson, x.DataDate, x.CreatedDate, x.QueryDurationMs })
            .FirstOrDefaultAsync(cancellationToken);

        return row is null ? null : new StoredReportResult(
            Deserialize(row.ResultJson),
            DateTime.SpecifyKind(row.DataDate, DateTimeKind.Utc),
            DateTime.SpecifyKind(row.CreatedDate, DateTimeKind.Utc),
            row.QueryDurationMs);
    }

    /// <summary>Okunan kaydın kullanım bilgisini günceller (hangi sonuçların işe yaradığını görmek için).</summary>
    public Task TouchAsync(string hash, CancellationToken cancellationToken) =>
        _context.ReportResultCaches
            .Where(x => x.RequestHash == hash)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.LastHitDate, DateTime.UtcNow)
                .SetProperty(x => x.HitCount, x => x.HitCount + 1), cancellationToken);

    /// <summary>
    /// Kaynak tablo yüklenirken gösterilecek en yeni sonuç: aynı isteğin önceki
    /// veri tarihlerinden biriyle hesaplanmış hâli. <paramref name="keyForDate"/>
    /// verilen veri tarihi için istek özetini üretir.
    /// </summary>
    public async Task<(string Hash, StoredReportResult Result)?> FindLatestAsync(
        int reportId, Func<DateTime, string> keyForDate, CancellationToken cancellationToken)
    {
        var dates = await _context.ReportResultCaches
            .AsNoTracking()
            .Where(x => x.ReportDefinitionId == reportId)
            .Select(x => x.DataDate)
            .Distinct()
            .OrderByDescending(d => d)
            .Take(RetentionDays)
            .ToListAsync(cancellationToken);

        foreach (var date in dates)
        {
            var hash = keyForDate(DateTime.SpecifyKind(date, DateTimeKind.Utc));
            var found = await FindAsync(hash, cancellationToken);
            if (found is not null)
                return (hash, found);
        }

        return null;
    }

    public async Task SaveAsync(
        int reportId, string hash, string requestJson, StoredReportResult stored, int? userId,
        CancellationToken cancellationToken)
    {
        var resultJson = JsonSerializer.Serialize(stored.Result, JsonOptions);
        var existing = await _context.ReportResultCaches.FirstOrDefaultAsync(x => x.RequestHash == hash, cancellationToken);

        if (existing is null)
        {
            _context.ReportResultCaches.Add(new ReportResultCache
            {
                ReportDefinitionId = reportId,
                RequestHash = hash,
                RequestJson = requestJson,
                DataDate = stored.DataDate,
                ResultJson = resultJson,
                ResultRowCount = stored.Result.Rows.Count,
                QueryDurationMs = stored.QueryDurationMs,
                CreatedDate = stored.CalculatedAt,
                CreatedBy = userId,
                LastHitDate = stored.CalculatedAt,
            });
        }
        else
        {
            // "Yeniden hesapla": aynı anahtarın sonucu tazelenir.
            existing.ResultJson = resultJson;
            existing.ResultRowCount = stored.Result.Rows.Count;
            existing.QueryDurationMs = stored.QueryDurationMs;
            existing.CreatedDate = stored.CalculatedAt;
            existing.CreatedBy = userId;
            existing.LastHitDate = stored.CalculatedAt;
        }

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException) when (existing is null)
        {
            // Başka bir uygulama örneği aynı sonucu aynı anda yazdı; onunki geçerli.
            _context.ChangeTracker.Clear();
        }

        await CleanupIfDueAsync(cancellationToken);
    }

    private async Task CleanupIfDueAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var last = Interlocked.Read(ref _lastCleanupTicks);
        if (now.Ticks - last < CleanupInterval.Ticks
            || Interlocked.CompareExchange(ref _lastCleanupTicks, now.Ticks, last) != last)
            return;

        var cutoff = now.AddDays(-RetentionDays);
        await _context.ReportResultCaches
            .Where(x => x.DataDate < cutoff)
            .ExecuteDeleteAsync(cancellationToken);
    }

    private static ReportBaseResult Deserialize(string json) =>
        JsonSerializer.Deserialize<ReportBaseResult>(json, JsonOptions)
        ?? throw new InvalidOperationException("Önbellekteki sonuç okunamadı.");
}
