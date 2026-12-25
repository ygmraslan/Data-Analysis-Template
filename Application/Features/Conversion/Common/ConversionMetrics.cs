namespace DataAnalysis.Application.Features.Conversion.Common;
public static class ConversionMetrics
{
    private static decimal? Divide(decimal numerator, decimal denominator)
        => denominator > 0 ? numerator / denominator : null;
    public static decimal? ConversionRate(int policeAdedi, int teklifAdedi)
        => Divide(policeAdedi, teklifAdedi) * 100;
    public static decimal? AveragePolicyPremium(decimal yazilanPrim, int policeAdedi)
        => Divide(yazilanPrim, policeAdedi);
    public static decimal? AverageQuotePremium(decimal teklifPrimi, int teklifAdedi)
        => Divide(teklifPrimi, teklifAdedi);
    public static decimal? PremiumConversionRate(decimal yazilanPrim, decimal teklifPrimi)
        => Divide(yazilanPrim, teklifPrimi) * 100;

    /// <summary>Yüzde değişim; önceki dönem sıfırsa oran tanımsızdır, null döner.</summary>
    public static decimal? PercentChange(decimal onceki, decimal simdi)
        => Divide(simdi - onceki, onceki) * 100;

    /// <summary>
    /// İki oranın farkı — <b>puan</b> cinsinden, yüzde değil.
    /// %9,0'dan %9,5'e çıkış "+0,5 puan"dır; "+%5,6" demek aynı şeyi
    /// bambaşka bir büyüklük gibi gösterir.
    /// </summary>
    public static decimal? PointDifference(decimal? onceki, decimal? simdi)
        => onceki.HasValue && simdi.HasValue ? simdi - onceki : null;
}
