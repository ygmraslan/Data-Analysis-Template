namespace DataAnalysis.Application.Features.Conversion.Queries.GetConversionSummary;

public class ConversionSummaryResponse
{
    public string Yontem { get; set; } = string.Empty;

    public int     TeklifAdedi { get; set; }
    public int     PoliceAdedi { get; set; }
    public decimal YazilanPrim { get; set; }
    public decimal TeklifPrimi { get; set; }

    public decimal? PolicelesmeOrani     { get; set; }
    public decimal? PoliceOrtPrim        { get; set; }
    public decimal? TeklifOrtPrim        { get; set; }
    public decimal? PolicelesmeOraniPrim { get; set; }

    public decimal? PoliceOrtBedel { get; set; }
    public decimal? TeklifOrtBedel { get; set; }
}
