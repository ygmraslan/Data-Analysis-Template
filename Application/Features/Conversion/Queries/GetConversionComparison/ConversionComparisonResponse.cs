using DataAnalysis.Application.Features.Conversion.Queries.GetConversionMonthly;

namespace DataAnalysis.Application.Features.Conversion.Queries.GetConversionComparison;

public class ConversionComparisonResponse
{
    public int Yil       { get; set; }
    public int OncekiYil { get; set; }

    /// <summary>Her iki yılda da kapsanan ay sayısı; 0 ise <see cref="Yontemler"/> boştur.</summary>
    public int KapsananAy { get; set; }

    /// <summary>Kıyasın hangi dönemi kapsadığını söyleyen açıklama; ekranda gösterilir.</summary>
    public string? Uyari { get; set; }

    /// <summary>
    /// Her sayım yöntemi için ayrı bir seri. İkisi birden döner; hangisinin
    /// gösterileceğine sunum katmanı karar verir, sayım kuralı burada seçilmez.
    /// </summary>
    public List<ConversionComparisonSeries> Yontemler { get; set; } = [];
}

public class ConversionComparisonSeries
{
    public string Yontem { get; set; } = string.Empty;

    public List<ConversionComparisonRow> Aylar { get; set; } = [];

    /// <summary>Aynı ay sayısı üzerinden iki yılın toplamı.</summary>
    public ConversionComparisonRow Toplam { get; set; } = new();
}

public class ConversionComparisonRow
{
    /// <summary>Toplam satırında 0.</summary>
    public int    Ay    { get; set; }
    public string AyAdi { get; set; } = string.Empty;

    public ConversionMonthlyRow Onceki { get; set; } = new();
    public ConversionMonthlyRow Simdi  { get; set; } = new();

    public decimal? TeklifDegisim { get; set; }
    public decimal? PoliceDegisim { get; set; }
    public decimal? PrimDegisim   { get; set; }

    /// <summary>Poliçeleşme oranının farkı — yüzde değil, <b>puan</b>.</summary>
    public decimal? OranFarkiPuan { get; set; }
}
