namespace DataAnalysis.Application.Features.Conversion.Dtos;

public class ConversionRecordDto
{
    public DateTime? TanzimTar { get; set; }

    public string Brans     { get; set; } = string.Empty;
    public string IptKayit  { get; set; } = string.Empty;
    public string? ZeyilAdi { get; set; }

    public string? PoliceNo { get; set; }
    public string? SasiNo   { get; set; }
    public string? Plaka    { get; set; }
    public string? Marka    { get; set; }
    public string? Model    { get; set; }

    public int      PoliceAdedi   { get; set; }
    public decimal? NetPrim       { get; set; }
    public decimal? SigortaBedeli { get; set; }

    public string? AcenteKodu { get; set; }
    public int?    Basamak    { get; set; }
}
