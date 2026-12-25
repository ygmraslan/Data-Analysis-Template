namespace DataAnalysis.Domain.Entities.Reporting;

/// <summary>Kaynak kolonun veri tipi; filtre bileşeni ve sıralama buna göre seçilir.</summary>
public enum ReportFieldType
{
    Text = 0,
    Number = 1,
    Date = 2,
}

/// <summary>
/// Kolonun ait olduğu kademe. Kaynak tablo poliçe-zeyil × hasar satırlarından oluşur;
/// hasar kademesindeki bir alana göre süzmek prim toplamlarını da etkiler.
/// </summary>
public enum ReportFieldLevel
{
    Police = 0,
    Hasar = 1,
}

public enum MeasureKind
{
    /// <summary>Kaynak kolonun SQL'de toplanmasıyla bulunan ölçü (ör. Kazanılmış prim).</summary>
    Temel = 0,

    /// <summary>Temel ölçülerden toplama sonrasında formülle hesaplanan ölçü (ör. Hasar/Prim).</summary>
    Hesaplanan = 1,
}

public enum MeasureAggregation
{
    Sum = 0,
}

public enum MeasureFormat
{
    /// <summary>Oran; 0,912 → %91,2.</summary>
    Percent = 0,

    /// <summary>Adet.</summary>
    Number = 1,

    /// <summary>Tutar (₺).</summary>
    Currency = 2,
}

/// <summary>
/// Ölçü sürümleri yalnızca eklenir. Yayındaki sürüm, en yüksek numaralı Published
/// kayıttır; geri almak eski sürümün kopyasını yeni numarayla yayınlamaktır.
/// </summary>
public enum MeasureVersionStatus
{
    Draft = 0,
    Published = 1,
}
