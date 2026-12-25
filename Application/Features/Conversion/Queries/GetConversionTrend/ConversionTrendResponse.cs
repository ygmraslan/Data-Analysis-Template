namespace DataAnalysis.Application.Features.Conversion.Queries.GetConversionTrend;

public class ConversionTrendResponse
{
    public DateTime Tarih       { get; set; }
    public int      TeklifAdedi { get; set; }
    public int      PoliceAdedi { get; set; }

    /// <summary>
    /// O gün hiç teklif yoksa null döner — grafikte çizgi kopar.
    /// Sıfır göstermek "o gün hiç dönüşüm olmadı" anlamına gelirdi; oysa
    /// gerçek olan "o gün hiç teklif verilmedi".
    /// </summary>
    public decimal? PolicelesmeOrani { get; set; }
}
