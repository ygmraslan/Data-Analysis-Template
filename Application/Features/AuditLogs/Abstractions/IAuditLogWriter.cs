using DataAnalysis.Domain.Entities.Logging;

namespace DataAnalysis.Application.Features.AuditLogs.Abstractions;

public interface IAuditLogWriter
{
    /// <summary>
    /// Kaydı yazar. Görüntülemelerde aynı kişi aynı ekranda kaldıkça yeni satır açılmaz,
    /// önceki satırın sayısı ve son saati güncellenir.
    /// </summary>
    Task WriteAsync(AuditLog log);
}
