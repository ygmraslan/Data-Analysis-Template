namespace DataAnalysis.Application.Features.Conversion.Dtos;
public class ConversionDetailDto
{
    public string TcKimlik  { get; set; } = string.Empty;
    public string Sigortali { get; set; } = string.Empty;

    public int    AracSayisi { get; set; }
    public string SasiNo     { get; set; } = string.Empty;
    public string Marka      { get; set; } = string.Empty;
    public string Model      { get; set; } = string.Empty;

    public int TeklifSayisi { get; set; }
    public int PoliceAdedi  { get; set; }

    public string? TeklifUrunleri { get; set; }
    public string? AlinanUrunler  { get; set; }

    public decimal? TeklifOrtPrim  { get; set; }
    public decimal  YazilanPrim    { get; set; }
    public decimal? SigortaBedeli  { get; set; }

    public int?    SigortaliYasi     { get; set; }
    public string? Cinsiyet          { get; set; }
    public int?    AracYasi          { get; set; }
    public string? SigortaliIl       { get; set; }
    public string? SigortaliIlce     { get; set; }
    public int?    Basamak           { get; set; }
    public string? EkspertizTeminati { get; set; }
    public string? ImmKademe         { get; set; }
    public int?    YardimIkameKodu   { get; set; }

    public int ToplamKayit { get; set; }
}
