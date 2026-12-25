using DataAnalysis.Domain.Entities.Identity;

namespace DataAnalysis.Domain.Entities.Logging;

public class AuditLog
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public AuditCategory Category { get; set; }
    public AuditResult Result { get; set; }
    public string Module { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;

    /// <summary>Ekranda okunan cümle, ör. "Can Yıldız pasife alındı".</summary>
    public string ActionDescription { get; set; } = string.Empty;

    /// <summary>İşlemden etkilenen kişi, rol ya da ölçü.</summary>
    public string? Target { get; set; }

    /// <summary>Ayrıntı (JSON): ne değişti, filtreler, satır sayısı, eksik yetki, neden.</summary>
    public string? Details { get; set; }

    public string IpAddress { get; set; } = string.Empty;
    public string UserAgent { get; set; } = string.Empty;
    public string Browser { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public string Request { get; set; } = string.Empty;
    public int StatusCode { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

    /// <summary>Art arda görüntülemeler tek satırda toplanır: kaç kez ve en son ne zaman.</summary>
    public int ViewCount { get; set; }
    public DateTime? LastSeenDate { get; set; }

    public User User { get; set; } = null!;
}
