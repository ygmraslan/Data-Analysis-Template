using DataAnalysis.Application.Common.Filters;
using MediatR;

namespace DataAnalysis.Application.Features.Conversion.Queries.GetConversionMonthly;

/// <summary>
/// Bir yılın kapanmış aylarının toplamları. Kapanmamış ay döndürülmez;
/// kaç ayın kapandığı <see cref="Common.ConversionCalendar"/> kuralıdır.
/// </summary>
public class GetConversionMonthlyQuery : IRequest<ConversionMonthlyResponse>
{
    public int Yil { get; set; }

    /// <summary>
    /// En fazla kaçıncı aya kadar getirileceği; null ise yılın kapanmış aylarının
    /// tamamı. Yıl kıyasında geçmiş yılı cari yılla aynı ay sayısına kısmak için.
    /// </summary>
    public int? AyaKadar { get; set; }

    /// <summary>Poliçe adedinden düşülecek iptal türü kodları; boşsa iptaller sayılmaz (brüt).</summary>
    public IReadOnlyList<string> IptalKodlari { get; set; } = ConversionCatalog.TumIptalKodlari;
}
