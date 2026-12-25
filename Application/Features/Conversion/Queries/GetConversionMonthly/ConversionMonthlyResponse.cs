namespace DataAnalysis.Application.Features.Conversion.Queries.GetConversionMonthly;

public class ConversionMonthlyResponse
{
    public int Yil { get; set; }

    /// <summary>Yılın kapanmış ay sayısı; 0 ise <see cref="Aylar"/> boştur.</summary>
    public int KapananAy { get; set; }

    /// <summary>Kapanmamış ay olduğunda ekranda gösterilecek açıklama, aksi hâlde null.</summary>
    public string? Uyari { get; set; }

    public List<ConversionMonthlyRow> Aylar { get; set; } = [];
}

public class ConversionMonthlyRow
{
    public int    Ay     { get; set; }
    public string AyAdi  { get; set; } = string.Empty;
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
