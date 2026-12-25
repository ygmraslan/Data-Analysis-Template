using DataAnalysis.Application.Common.Enums;

namespace DataAnalysis.Application.Features.Conversion.Queries.GetConversionBreakdownComparison;

public class ConversionBreakdownComparisonResponse
{
    public int Yil        { get; set; }
    public int OncekiYil  { get; set; }
    public int KapsananAy { get; set; }
    public string? Uyari  { get; set; }

    public List<ConversionBreakdownComparisonGroup> Boyutlar { get; set; } = [];
}

public class ConversionBreakdownComparisonGroup
{
    public ConversionDimension Boyut { get; set; }
    public string BoyutAdi { get; set; } = string.Empty;

    public List<ConversionBreakdownComparisonRow> Satirlar { get; set; } = [];
}

public class ConversionBreakdownComparisonRow
{
    public string Etiket { get; set; } = string.Empty;

    public int OncekiTeklif { get; set; }
    public int OncekiPolice { get; set; }
    public decimal? OncekiOran { get; set; }

    public int SimdiTeklif { get; set; }
    public int SimdiPolice { get; set; }
    public decimal? SimdiOran { get; set; }

    public decimal? TeklifDegisim { get; set; }
    public decimal? PoliceDegisim { get; set; }

    /// <summary>Poliçeleşme oranının farkı — yüzde değil, <b>puan</b>.</summary>
    public decimal? OranFarkiPuan { get; set; }

    /// <summary>
    /// Etiket yalnızca tek yılın listesinde varsa true. Kırılım her yıl için ayrı
    /// olarak hacme göre ilk 15'i aldığından, bir etiket bir yıl listeye girip
    /// diğerinde girmeyebilir; o satırın sıfırları "iş yok" anlamına gelmez.
    /// </summary>
    public bool TekYilda { get; set; }
}
