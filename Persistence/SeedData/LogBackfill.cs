using DataAnalysis.Domain.Entities.Logging;
using DataAnalysis.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DataAnalysis.Persistence.SeedData;

/// <summary>
/// Tür ve sonuç sütunları eklenmeden önce yazılmış kayıtları bir kez sınıflandırır ki kartlarda ve
/// süzgeçlerde görünsünler. Eski kayıtların cümlesine ve IP'sine dokunulmaz.
/// </summary>
public static class LogBackfill
{
    public static async Task RunAsync(AppDbContext context, ILogger logger)
    {
        var audit = context.AuditLogs.IgnoreQueryFilters();
        var auth = context.AuthLogs.IgnoreQueryFilters();

        var count = await audit.Where(x => x.Result == AuditResult.Unknown).ExecuteUpdateAsync(s => s.SetProperty(x => x.Result,
            x => x.StatusCode < 400 ? AuditResult.Success : x.StatusCode == 403 ? AuditResult.Forbidden : AuditResult.Error));
        await audit.Where(x => x.Category == AuditCategory.Unknown).ExecuteUpdateAsync(s => s.SetProperty(x => x.Category,
            x => x.Action.EndsWith(".Export") ? AuditCategory.Download
                : x.Method == "GET" || x.Action.Contains(".View") ? AuditCategory.View
                : AuditCategory.Admin));
        // İlk kayıtların yetki adları bugünkü kalıpta değil; cümleleri görüntüleme olduğunu söylüyor.
        // ViewCount yalnız eski satırlarda 0'dır.
        await audit.Where(x => x.ViewCount == 0 && x.Category == AuditCategory.Admin
                && (x.ActionDescription.EndsWith("Görüntüleme") || x.ActionDescription == "Özel Segment Çalıştırma"))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Category, AuditCategory.View));

        count += await auth.Where(x => x.Result == AuthResult.Unknown).ExecuteUpdateAsync(s => s.SetProperty(x => x.Result,
            x => x.Success ? AuthResult.Success : AuthResult.Failed));
        await auth.Where(x => x.Event == AuthEvent.Unknown).ExecuteUpdateAsync(s => s.SetProperty(x => x.Event,
            x => x.Reason.StartsWith("Çıkış") ? AuthEvent.Logout
                : x.Success ? AuthEvent.Login
                : x.Reason.Contains("kilitlendi") ? AuthEvent.Lockout
                : AuthEvent.Failed));

        if (count > 0)
            logger.LogInformation("{Count} eski denetim kaydı sınıflandırıldı.", count);
    }
}
