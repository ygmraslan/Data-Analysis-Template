using DataAnalysis.Domain.Entities.Logging;

namespace DataAnalysis.API.Filters;

/// <summary>
/// Uç noktanın denetim kaydındaki türü ve başarılı cümlesi. Yalnız tür izinden ve HTTP yönteminden
/// doğru çıkmıyorsa gerekir (ör. "Görüntüle" izniyle çalışan bir kaydetme).
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class AuditAttribute(AuditCategory category, string? sentence = null) : Attribute
{
    public AuditCategory Category { get; } = category;
    public string? Sentence { get; } = sentence;
}

/// <summary>Kayda değmeyen yardımcı istek (ör. yazarken formül denetimi).</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class NoAuditAttribute : Attribute;
