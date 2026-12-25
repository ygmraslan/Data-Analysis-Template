namespace DataAnalysis.Application.Features.Conversion.Common;

/// <summary>
/// Senelik raporun hangi ayları gösterebileceğini belirler.
/// <para>
/// Bir ay, takvim ayı bittiğinde kapanmış sayılır. Kapanmamış ay rapora hiç
/// girmez: yarım ayın oranı tam aylarla yan yana konduğunda düşüş gibi okunur,
/// oysa yalnızca ayın bitmemiş olmasıdır.
/// </para>
/// </summary>
public static class ConversionCalendar
{
    public static readonly string[] AyAdlari =
    [
        "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran",
        "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık",
    ];

    public static string AyAdi(int ay) => AyAdlari[ay - 1];

    /// <summary>
    /// <paramref name="yil"/> içinde kapanmış son ayın numarası; hiçbiri kapanmadıysa 0.
    /// Geçmiş yıllarda 12, gelecek yıllarda 0 döner.
    /// </summary>
    public static int KapananAySayisi(int yil, DateTime bugun)
    {
        // İçinde bulunduğumuz ay tanım gereği kapanmamıştır; kapanmış son ay bir öncesidir.
        var kapananSon = new DateTime(bugun.Year, bugun.Month, 1).AddMonths(-1);

        if (kapananSon.Year > yil) return 12;
        if (kapananSon.Year < yil) return 0;
        return kapananSon.Month;
    }

    /// <summary>
    /// Raporun gerçekten kapsayacağı ay sayısı. <paramref name="ayaKadar"/> verilirse
    /// kapanmış ay sayısıyla birlikte alt sınır olarak uygulanır.
    /// <para>
    /// Yıl kıyasında bu zorunludur: 2026'nın 9 kapanmış ayı, 2025'in 12 ayıyla
    /// karşılaştırılamaz. Geçmiş yıl da aynı ay sayısına kısılır, yoksa kıyas
    /// kendiliğinden geçmiş yıl lehine çıkar.
    /// </para>
    /// </summary>
    public static int EtkinAySayisi(int yil, DateTime bugun, int? ayaKadar = null)
    {
        var kapanan = KapananAySayisi(yil, bugun);
        return ayaKadar is { } sinir ? Math.Min(kapanan, Math.Clamp(sinir, 0, 12)) : kapanan;
    }

    /// <summary>
    /// Sorgunun tarayacağı aralık: yılın 1 Ocak'ından kapsanan son ayın bitimine.
    /// Bitiş sınırı hariçtir, SQL tarafındaki <c>&lt; @endDate</c> ile aynı anlamda.
    /// Kapsanan ay yoksa null.
    /// </summary>
    public static (DateTime Start, DateTime EndExclusive)? KapananAralik(
        int yil, DateTime bugun, int? ayaKadar = null)
    {
        var ay = EtkinAySayisi(yil, bugun, ayaKadar);
        if (ay == 0) return null;

        var basi = new DateTime(yil, 1, 1);
        return (basi, basi.AddMonths(ay));
    }
}
