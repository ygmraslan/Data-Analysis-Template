namespace DataAnalysis.Application.Common.Filters;

/// <summary>
/// Poliçeleştirme raporunda kod alanlarının okunabilir karşılıkları.
/// TEMPLATE: örnek listelerdir; kendi kodlarınızla değiştirin.
/// </summary>
public static class ConversionLookups
{
    /// <summary>TEMPLATE: teminat kademesi → tutar; örnek değerlerdir.</summary>
    public static readonly IReadOnlyDictionary<int, decimal> ImmKademeTutar =
        new Dictionary<int, decimal>
        {
            [1] = 100,
            [2] = 200,
            [3] = 300,
        };

    /// <summary>Yardım ve ikame teminatı kodu → açıklama.</summary>
    public static readonly IReadOnlyDictionary<int, string> YardimIkameAciklamalari =
        new Dictionary<int, string>
        {
            [1] = "Örnek paket A",
            [2] = "Örnek paket B",
            [3] = "Yok",
        };

    /// <summary>Kademe metin olarak saklanıyor; sayıya çevrilemezse tutar boş döner.</summary>
    public static decimal? ImmTutar(string? kademe) =>
        int.TryParse(kademe?.Trim(), out var k) && ImmKademeTutar.TryGetValue(k, out var tutar)
            ? tutar
            : null;

    public static string? YardimIkameAciklama(int? kod) =>
        kod.HasValue && YardimIkameAciklamalari.TryGetValue(kod.Value, out var aciklama)
            ? aciklama
            : null;
}
