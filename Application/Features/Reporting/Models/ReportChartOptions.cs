namespace DataAnalysis.Application.Features.Reporting.Models;

/// <summary>
/// Ekrandaki grafiğin ayarı; Excel'deki grafik de aynı ayarla çizilir.
/// Bilinmeyen ölçü kodları ve alanlar yok sayılır.
/// </summary>
public sealed record ReportChartOptions
{
    /// <summary>Ödenen + muallak hasarın toplamı; ölçü değil, grafikte hazır seri.</summary>
    public const string ClaimsTotal = "@HASAR";

    public const string Combo   = "combo";
    public const string Bar     = "bar";
    public const string Stacked = "stack";
    public const string Line    = "line";

    /// <summary>Yatay eksen bir satır alanıysa gösterilen en büyük değer sayısı (kazanılmış prime göre).</summary>
    public const int TopCount = 10;

    /// <summary>combo (sütun + çizgi), bar (yalnız sütun), stack (üst üste sütun; çizgi de olabilir), line (yalnız çizgi).</summary>
    public string Type { get; init; } = Combo;

    /// <summary>Sütun olarak çizilen ölçüler (sol eksen).</summary>
    public IReadOnlyList<string> Bars { get; init; } = ["EARNED_PREMIUM", ClaimsTotal];

    /// <summary>Çizgi olarak çizilen ölçüler; oranlar sağ eksende.</summary>
    public IReadOnlyList<string> Lines { get; init; } = ["LOSS_RATIO"];

    /// <summary>Yatay eksen: boşsa zaman alanı (poliçe yılı), değilse matrisin ilk satır alanı.</summary>
    public string? XColumn { get; init; }

    public static ReportChartOptions Default { get; } = new();
}
