using DataAnalysis.Application.Common.Enums;
using DataAnalysis.Application.Common.Filters;

namespace DataAnalysis.Application.Common.Snapshots;

/// <summary>
/// Snapshot anahtarlarının Opsiyonel ürün varyantı.
/// Varsayılan (ürün hariç) ek almaz; diğer ürün grupları için varyant üretilmez.
/// </summary>
public static class SnapshotVariant
{
    private const string IncludeOptionalProductSuffix = ":incOptional";

    private static readonly IReadOnlyList<bool> KaskoModes  = [false, true];
    private static readonly IReadOnlyList<bool> SingleMode  = [false];

    public static string Suffix(ProductGroup group, bool includeOptionalProduct) =>
        FilterCatalog.NormalizeOptionalProduct(group, includeOptionalProduct)
            ? IncludeOptionalProductSuffix
            : string.Empty;

    public static string Suffix(ProductGroup group, DetailFilter filter) =>
        Suffix(group, filter.IncludeOptionalProduct);

    /// <summary>Haftalık build'de bu ürün grubu için üretilecek varyantlar.</summary>
    public static IReadOnlyList<bool> ModesFor(ProductGroup group) =>
        group == ProductGroup.KASKO ? KaskoModes : SingleMode;
}
