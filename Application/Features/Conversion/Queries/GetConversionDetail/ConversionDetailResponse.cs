using DataAnalysis.Application.Common.Filters;
using DataAnalysis.Application.Features.Conversion.Dtos;

namespace DataAnalysis.Application.Features.Conversion.Queries.GetConversionDetail;

public class ConversionDetailResponse
{
    public List<ConversionDetailItem> Items { get; set; } = [];

    public int Page        { get; set; }
    public int PageSize    { get; set; }
    public int TotalCount  { get; set; }
    public int TotalPages  { get; set; }
}

public class ConversionDetailItem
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

    public decimal? TeklifOrtPrim { get; set; }
    public decimal  YazilanPrim   { get; set; }
    public decimal? SigortaBedeli { get; set; }

    public int?    SigortaliYasi     { get; set; }
    public string? Cinsiyet          { get; set; }
    public int?    AracYasi          { get; set; }
    public string? SigortaliIl       { get; set; }
    public string? SigortaliIlce     { get; set; }
    public int?    Basamak           { get; set; }
    public string? EkspertizTeminati { get; set; }

    public string?  ImmKademe             { get; set; }
    public decimal? ImmTutar              { get; set; }
    public int?     YardimIkameKodu       { get; set; }
    public string?  YardimIkameAciklama   { get; set; }

    /// <summary>
    /// Kod alanlarının açıklamaları burada çözülür; hem sayfa hem Excel aynı
    /// eşlemeyi kullansın diye tek yerde durur.
    /// </summary>
    public static ConversionDetailItem From(ConversionDetailDto x) => new()
    {
        TcKimlik       = x.TcKimlik,
        Sigortali      = x.Sigortali,
        AracSayisi     = x.AracSayisi,
        SasiNo         = x.SasiNo,
        Marka          = x.Marka,
        Model          = x.Model,
        TeklifSayisi   = x.TeklifSayisi,
        PoliceAdedi    = x.PoliceAdedi,
        TeklifUrunleri = x.TeklifUrunleri,
        AlinanUrunler  = x.AlinanUrunler,
        TeklifOrtPrim  = x.TeklifOrtPrim,
        YazilanPrim    = x.YazilanPrim,
        SigortaBedeli  = x.SigortaBedeli,

        SigortaliYasi     = x.SigortaliYasi,
        Cinsiyet          = x.Cinsiyet,
        AracYasi          = x.AracYasi,
        SigortaliIl       = x.SigortaliIl,
        SigortaliIlce     = x.SigortaliIlce,
        Basamak           = x.Basamak,
        EkspertizTeminati = x.EkspertizTeminati,

        ImmKademe           = x.ImmKademe,
        ImmTutar            = ConversionLookups.ImmTutar(x.ImmKademe),
        YardimIkameKodu     = x.YardimIkameKodu,
        YardimIkameAciklama = ConversionLookups.YardimIkameAciklama(x.YardimIkameKodu),
    };
}
