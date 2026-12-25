namespace DataAnalysis.Application.Common;

/// <summary>
/// Raporların dayandığı yuvarlanan hafta sınırları; hafta Pazartesi başlar ve
/// tamamlanmış son hafta <see cref="LastWeekStart"/> ile <see cref="ThisWeekStart"/> arasıdır.
/// ExecSummary'nin takvim tabanlı hafta seçicisi ayrı bir iştir, onun için
/// <see cref="Interfaces.IWeekCalculatorService"/> kullanılır.
/// <para>
/// Deconstruct sırası konuma duyarlıdır: ThisWeekStart, LastWeekStart,
/// TwoWeeksAgoStart, EightWeeksAgoStart, NineWeeksAgoStart. Kullanmadığın
/// elemanları <c>_</c> ile atla; sıra kaydırmak sessizce yanlış tarih verir.
/// </para>
/// </summary>
public readonly record struct WeekBoundaries(
    DateTime ThisWeekStart,
    DateTime LastWeekStart,
    DateTime TwoWeeksAgoStart,
    DateTime EightWeeksAgoStart,
    DateTime NineWeeksAgoStart)
{
    /// <summary>Bazı raporların ayrıca ihtiyaç duyduğu 3 hafta öncesi.</summary>
    public DateTime ThreeWeeksAgoStart => ThisWeekStart.AddDays(-21);

    /// <summary>
    /// Haftalık PDF raporlarının konusu olan tamamlanmış son hafta; dosya adlarında
    /// kullanıldığı için <b>kapalı</b> aralıktır, bitiş o haftanın son günüdür.
    /// </summary>
    public (DateTime Start, DateTime EndInclusive) LastWeekRange =>
        (LastWeekStart, ThisWeekStart.AddDays(-1));

    /// <summary>
    /// Heatmap'lerin taradığı 8 haftalık pencere, yine kapalı aralık. Repository'ler
    /// aynı pencereyi <c>&gt;= EightWeeksAgoStart</c> ve <c>&lt; ThisWeekStart</c> ile
    /// kurar; burası onun dosya adına yazılabilen hâlidir.
    /// </summary>
    public (DateTime Start, DateTime EndInclusive) HeatmapRange =>
        (EightWeeksAgoStart, ThisWeekStart.AddDays(-1));

    public static WeekBoundaries FromToday() => From(DateTime.Today);

    public static WeekBoundaries From(DateTime today)
    {
        var dayOfWeek     = (int)today.DayOfWeek;
        var daysToMonday  = dayOfWeek == 0 ? 6 : dayOfWeek - 1;

        var thisWeekStart = today.Date.AddDays(-daysToMonday);
        var lastWeekStart = thisWeekStart.AddDays(-7);

        return new WeekBoundaries(
            thisWeekStart,
            lastWeekStart,
            thisWeekStart.AddDays(-14),
            lastWeekStart.AddDays(-49),
            lastWeekStart.AddDays(-56));
    }
}
