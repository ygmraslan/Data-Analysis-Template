namespace DataAnalysis.Application.Features.Conversion.Dtos;

public class ConversionBreakdownDto
{
    public string Etiket      { get; set; } = string.Empty;
    public int    TeklifAdedi { get; set; }
    public int    PoliceAdedi { get; set; }
}
