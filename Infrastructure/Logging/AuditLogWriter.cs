using DataAnalysis.Application.Features.AuditLogs.Abstractions;
using DataAnalysis.Domain.Entities.Logging;
using DataAnalysis.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DataAnalysis.Infrastructure.Logging;

/// <summary>
/// Bir ekran açılırken birkaç istek birden gelir, açık kalan ekran da kendini yeniler; bunların her biri
/// ayrı satır olursa liste okunmaz. Aynı kişi, aynı ekran, aynı sonuç ve aynı bağlantı için son istekten
/// bu yana 10 dakika geçmediyse var olan satır güncellenir. Gün değişince yeni satır açılır.
/// </summary>
public sealed class AuditLogWriter : IAuditLogWriter
{
    private static readonly TimeSpan ViewGap = TimeSpan.FromMinutes(10);
    private static readonly TimeZoneInfo Istanbul = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    private readonly IServiceScopeFactory _scopes;

    // Ekranın aynı anda gelen istekleri birbirinin satırını görsün diye kişi başına sıraya girer.
    private readonly SemaphoreSlim[] _gates = Enumerable.Range(0, 32).Select(_ => new SemaphoreSlim(1, 1)).ToArray();

    public AuditLogWriter(IServiceScopeFactory scopes) => _scopes = scopes;

    public async Task WriteAsync(AuditLog log)
    {
        using var scope = _scopes.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        log.ViewCount = 1;
        if (log.Category != AuditCategory.View)
        {
            context.AuditLogs.Add(log);
            await context.SaveChangesAsync();
            return;
        }

        var gate = _gates[(uint)log.UserId % _gates.Length];
        await gate.WaitAsync();
        try
        {
            var since = log.CreatedDate - ViewGap;
            var today = TimeZoneInfo.ConvertTimeFromUtc(log.CreatedDate, Istanbul).Date;
            var dayStart = TimeZoneInfo.ConvertTimeToUtc(today, Istanbul);

            var open = await context.AuditLogs.IgnoreQueryFilters()
                .Where(x => x.UserId == log.UserId
                    && x.CreatedDate >= dayStart
                    && x.Category == AuditCategory.View
                    && x.Result == log.Result
                    && x.Module == log.Module
                    && x.ActionDescription == log.ActionDescription
                    && x.IpAddress == log.IpAddress
                    && x.UserAgent == log.UserAgent
                    && (x.LastSeenDate ?? x.CreatedDate) >= since
                    // Yetkisiz denemede hangi yetkinin eksik olduğu satırın bilgisidir.
                    && (log.Result != AuditResult.Forbidden || x.Action == log.Action))
                .OrderByDescending(x => x.CreatedDate)
                .FirstOrDefaultAsync();

            if (open is null)
            {
                context.AuditLogs.Add(log);
            }
            else
            {
                open.LastSeenDate = log.CreatedDate;
                // Satırı açan uç yeniden gelmişse ekran yeniden açılmış, süzülmüş ya da sayfa çevrilmiştir.
                if (open.Request == log.Request && open.Method == log.Method)
                    open.ViewCount++;
            }

            await context.SaveChangesAsync();
        }
        finally
        {
            gate.Release();
        }
    }
}
