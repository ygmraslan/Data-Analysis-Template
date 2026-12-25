namespace DataAnalysis.Application.Common.Interfaces;

/// <summary>
/// Denetim kaydının (AuditLog) ayrıntısı. Kaydı AuditLogMiddleware yazar; işlemi yapan kod yalnız
/// ne olduğunu bırakır: okunacak cümle, kimin etkilendiği, neyin neye değiştiği, indirmede filtre
/// ve satır sayısı. Hiçbir şey bırakılmazsa cümle ekran adından ve izin açıklamasından kurulur.
/// Şifre, doğrulama kodu ve kimlik numarası buraya yazılmaz.
/// </summary>
public interface IAuditTrail
{
    string? Sentence { get; }
    string? Target { get; }
    string? Filters { get; }
    int? RowCount { get; }
    string? Reason { get; }
    string? ReasonCode { get; }
    IReadOnlyList<AuditChange> Changes { get; }

    /// <summary>Başarılı işlemin cümlesi, ör. "Can Yıldız pasife alındı".</summary>
    void Describe(string sentence, string? target = null);

    /// <summary>Değişen alan; önce ve sonra aynıysa yazılmaz.</summary>
    void Change(string field, string? before, string? after);

    void Export(string? filters, int? rowCount = null);

    /// <summary>İşlem yapılmadıysa nedeni.</summary>
    void Fail(string? reason, string? code);
}

public sealed record AuditChange(string Field, string? Before, string? After);

/// <summary>AuditLog.Details sütunundaki JSON.</summary>
public sealed class AuditDetails
{
    public IReadOnlyList<AuditChange>? Changes { get; init; }
    public string? Filters { get; init; }
    public int? RowCount { get; init; }
    public string? FileName { get; init; }
    public string? MissingPermission { get; init; }
    public string? Reason { get; init; }
    public string? ReasonCode { get; init; }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsEmpty => Changes is null && Filters is null && RowCount is null && FileName is null
        && MissingPermission is null && Reason is null && ReasonCode is null;
}

public sealed class AuditTrail : IAuditTrail
{
    private readonly List<AuditChange> _changes = [];

    public string? Sentence { get; private set; }
    public string? Target { get; private set; }
    public string? Filters { get; private set; }
    public int? RowCount { get; private set; }
    public string? Reason { get; private set; }
    public string? ReasonCode { get; private set; }
    public IReadOnlyList<AuditChange> Changes => _changes;

    public void Describe(string sentence, string? target = null)
    {
        Sentence = sentence;
        Target = target ?? Target;
    }

    public void Change(string field, string? before, string? after)
    {
        if ((before ?? "") != (after ?? ""))
            _changes.Add(new AuditChange(field, before, after));
    }

    public void Export(string? filters, int? rowCount = null)
    {
        if (!string.IsNullOrWhiteSpace(filters)) Filters = filters;
        RowCount = rowCount ?? RowCount;
    }

    public void Fail(string? reason, string? code)
    {
        Reason = string.IsNullOrWhiteSpace(reason) ? null : reason;
        ReasonCode = code;
    }
}
