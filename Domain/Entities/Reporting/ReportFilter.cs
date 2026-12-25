namespace DataAnalysis.Domain.Entities.Reporting;

/// <summary>Raporda sunulan filtre (Excel'deki sayfa alanları).</summary>
public class ReportFilter
{
    public int Id { get; set; }
    public int ReportDefinitionId { get; set; }
    public int FieldId { get; set; }

    public int SortOrder { get; set; }

    /// <summary>Üst şeritte dilimleyici olarak açıkta durur; diğerleri "+N filtre" altındadır.</summary>
    public bool IsPinned { get; set; }

    /// <summary>Seçilmeden rapor çalışmaz (ürün grubu).</summary>
    public bool IsRequired { get; set; }

    /// <summary>Zorunlu filtrede tek değer seçilir.</summary>
    public bool IsSingleSelect { get; set; }

    public ReportDefinition ReportDefinition { get; set; } = null!;
    public ReportField Field { get; set; } = null!;
}
