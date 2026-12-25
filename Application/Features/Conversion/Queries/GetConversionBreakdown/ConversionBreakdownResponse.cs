namespace DataAnalysis.Application.Features.Conversion.Queries.GetConversionBreakdown;

public class ConversionBreakdownResponse
{
    public string Etiket      { get; set; } = string.Empty;
    public int    TeklifAdedi { get; set; }
    public int    PoliceAdedi { get; set; }

    /// <summary>Teklif yoksa null — grafikte çubuk çizilmez, %0 gösterilmez.</summary>
    public decimal? PolicelesmeOrani { get; set; }
}
