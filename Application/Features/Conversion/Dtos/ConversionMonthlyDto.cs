namespace DataAnalysis.Application.Features.Conversion.Dtos;

/// <summary>Bir ayın, bir sayım yöntemine göre ham toplamları. Oranlar uygulama katmanında türetilir.</summary>
public class ConversionMonthlyDto
{
    public string   Yontem      { get; set; } = string.Empty;
    public int      Sira        { get; set; }
    public DateTime AyBaslangic { get; set; }

    public int     TeklifAdedi { get; set; }
    public int     PoliceAdedi { get; set; }
    public decimal YazilanPrim { get; set; }
    public decimal TeklifPrimi { get; set; }

    public decimal? PoliceOrtBedel { get; set; }
    public decimal? TeklifOrtBedel { get; set; }
}
