using System.Text;
using DataAnalysis.Application.Common.Enums;
using DataAnalysis.Application.Common.Filters;

namespace DataAnalysis.Application.Common.Export;

/// <summary>
/// Export edilen her dosyanın adı buradan üretilir:
/// <c>{Rapor}[_{Konu}]_{ÜrünGrubu}[_{filtre}…]_{başlangıç}-{bitiş}.{uzantı}</c>
/// <para>
/// Tarihler <c>yyyyMMdd</c> biçiminde ve <b>yıl dahil</b> yazılır. Aralık kapalıdır:
/// <paramref name="endInclusive"/> raporun kapsadığı son gündür, indirme günü değil.
/// SQL tarafı aralığı <c>&lt; @EndDate</c> ile kurduğundan çağıran taraf bir gün geri
/// almalıdır; bunu tek yerde yapmak için <see cref="FromExclusiveEnd"/> kullanılır.
/// </para>
/// <para>
/// Ad yalnızca burada üretilir ve istemciye <c>Content-Disposition</c> ile gider.
/// İstemci tarafında ikinci bir ad mantığı kurulursa iki taraf sessizce ayrışır —
/// daha önce poliçeleştirme Excel'inin adı bu yüzden bir gün ileri çıkıyordu.
/// </para>
/// </summary>
public static class ExportFileName
{
    /// <summary>
    /// Kapalı aralıkla ad üretir; <paramref name="endInclusive"/> son gündür.
    /// <paramref name="productGroup"/> yalnızca ürün grubuna göre bölünen raporlarda
    /// doludur — poliçeleştirme gibi tek kapsamlı raporlarda <c>null</c> geçilir.
    /// <paramref name="tags"/> <see cref="DetailFilter"/> dışında kalan, ama sonucu
    /// değiştiren seçimler içindir (poliçeleştirmedeki Mebdeinden İptal gibi).
    /// </summary>
    public static string Build(
        string report,
        ProductGroup? productGroup,
        DetailFilter? filter,
        DateTime start,
        DateTime endInclusive,
        string extension,
        string? subject = null,
        string[]? tags = null)
    {
        var sb = new StringBuilder(report);

        var konu = Slug(subject);
        if (konu.Length > 0)
            sb.Append('_').Append(konu);

        if (productGroup is { } group)
            sb.Append('_').Append(group);

        foreach (var token in FilterTokens(filter))
            sb.Append('_').Append(token);

        foreach (var tag in tags ?? [])
        {
            var etiket = Slug(tag);
            if (etiket.Length > 0)
                sb.Append('_').Append(etiket);
        }

        return sb.Append('_').Append($"{start:yyyyMMdd}-{endInclusive:yyyyMMdd}")
                 .Append('.').Append(extension)
                 .ToString();
    }

    /// <summary>SQL'in hariç tuttuğu bitiş sınırını kapalı aralığa çevirip ad üretir.</summary>
    public static string FromExclusiveEnd(
        string report,
        ProductGroup? productGroup,
        DetailFilter? filter,
        DateTime start,
        DateTime endExclusive,
        string extension,
        string? subject = null,
        string[]? tags = null) =>
        Build(report, productGroup, filter, start, endExclusive.AddDays(-1), extension, subject, tags);

    /// <summary>
    /// Dönem aralığı olmayan, tek bir veri anlık görüntüsünden üretilen raporlar için
    /// (Karlılık Raporu gibi): <c>{Rapor}[_{etiket}…]_{veriTarihi}.{uzantı}</c>.
    /// Tarih, kaynak verinin tarihidir; aynı veriden alınan iki dosya aynı tarihi taşır.
    /// </summary>
    public static string ForDataDate(string report, DateTime dataDate, string extension, string[]? tags = null)
    {
        var sb = new StringBuilder(report);

        foreach (var tag in tags ?? [])
        {
            var etiket = Slug(tag);
            if (etiket.Length > 0)
                sb.Append('_').Append(etiket);
        }

        return sb.Append('_').Append($"{dataDate:yyyyMMdd}")
                 .Append('.').Append(extension)
                 .ToString();
    }

    /// <summary>
    /// Seçili filtreleri ada yansıtır; aynı gün farklı filtrelerle alınan iki dosya
    /// böylece aynı adı taşımaz. İki seçime kadar değerler yazılır, fazlasında
    /// ad şişmesin diye alan adı ve adet yazılır (<c>AracTuru5</c> gibi).
    /// </summary>
    private static IEnumerable<string> FilterTokens(DetailFilter? filter)
    {
        if (filter is null)
            yield break;

        if (filter.IncludeOptionalProduct)
            yield return "opsiyonelurundahil";

        foreach (var t in Facet("SigortaliTuru", filter.InsuredTypes.Select(x => x.ToString())))    yield return t;
        foreach (var t in Facet("IsKaynagi",     filter.BusinessSources.Select(x => x.ToString()))) yield return t;
        foreach (var t in Facet("AracTuru",      filter.VehicleTypes.Select(x => x.ToString())))    yield return t;
        foreach (var t in Facet("Urun",          filter.ProductCodes.Select(x => "Urun" + x)))      yield return t;
    }

    private static IEnumerable<string> Facet(string name, IEnumerable<string> values)
    {
        var list = values.Select(Slug).Where(v => v.Length > 0).ToList();
        if (list.Count == 0)
            yield break;

        yield return list.Count <= 2 ? string.Join("-", list) : $"{name}{list.Count}";
    }

    /// <summary>
    /// Dosya adında güvenli olmayan her şeyi atar. Türkçe harfler ASCII karşılığına
    /// çevrilir; <c>Content-Disposition</c> ve farklı dosya sistemleri arasında
    /// tek biçimli kalsın diye ad tamamen ASCII tutulur.
    /// </summary>
    private static string Slug(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var sb = new StringBuilder(value.Length);
        foreach (var ch in value.Trim())
        {
            var c = ch switch
            {
                'ç' => 'c', 'Ç' => 'C',
                'ğ' => 'g', 'Ğ' => 'G',
                'ı' => 'i', 'İ' => 'I',
                'ö' => 'o', 'Ö' => 'O',
                'ş' => 's', 'Ş' => 'S',
                'ü' => 'u', 'Ü' => 'U',
                _   => ch
            };

            if (char.IsAsciiLetterOrDigit(c))
                sb.Append(c);

            if (sb.Length == 24)
                break;
        }

        return sb.ToString();
    }
}
