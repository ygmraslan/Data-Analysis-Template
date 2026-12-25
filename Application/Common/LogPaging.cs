namespace DataAnalysis.Application.Common;

/// <summary>Kayıt listelerinin ortak süzgeci: tarih aralığı, kişi (ad ya da e-posta), IP ve sayfa.</summary>
public abstract class LogFilter
{
    /// <summary>Excel'e en fazla bu kadar kayıt yazılır; fazlası varsa dosyada belirtilir.</summary>
    public const int MaxExportRows = 50_000;

    public static readonly IReadOnlyList<int> PageSizes = [10, 20, 50, 100];

    public DateTimeOffset? Start { get; set; }

    /// <summary>Bitiş anı, dahil değil.</summary>
    public DateTimeOffset? End { get; set; }

    public string? Search { get; set; }
    public string? Ip { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = PageSizes[0];

    public string? InvalidMessage() =>
        PageSizes.Contains(PageSize) ? null : $"Sayfa başına yalnız {string.Join(", ", PageSizes)} kayıt seçilebilir.";
}

public sealed class LogPage<TRow, TCards>
{
    public required IReadOnlyList<TRow> Rows { get; init; }
    public required int TotalCount { get; init; }
    public required int TotalPages { get; init; }
    public required int Page { get; init; }

    /// <summary>Kart sayıları; seçili karttan etkilenmez, diğer süzgeçlere uyar.</summary>
    public required TCards Cards { get; init; }
}
