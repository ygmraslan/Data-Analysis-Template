using DataAnalysis.Application.Common.Enums;
using DataAnalysis.Application.Common.Snapshots;
using DataAnalysis.Application.Features.Conversion.Abstractions;
using DataAnalysis.Application.Features.Conversion.Dtos;

namespace DataAnalysis.Infrastructure.Snapshots.Conversion;

/// <summary>
/// Yalnızca aylık toplamları önbellekler.
/// <para>
/// Diğer uçlar kullanıcının seçtiği tarih aralığına bağlı; her seçim ayrı bir
/// anahtar üretir, önbellek dolar ve isabet oranı düşük kalır. Aylık sorgu ise
/// yalnızca <b>kapanmış</b> ayları tarar — o aylar bir daha değişmez, dolayısıyla
/// önbelleğe alınması güvenlidir.
/// </para>
/// <para>
/// Anahtar gece yenilenen snapshot sürümünün altında yaşar; yeni sürüm
/// yayınlandığında kendiliğinden düşer. Redis kapalıysa <see cref="ISnapshotLazyCache"/>
/// doğrudan canlı hesaplar, uç çalışmaya devam eder.
/// </para>
/// </summary>
public class CachedConversionRepository : IConversionRepository
{
    private readonly IConversionRepository _inner;
    private readonly ISnapshotLazyCache _lazyCache;

    public CachedConversionRepository(IConversionRepository inner, ISnapshotLazyCache lazyCache)
    {
        _inner = inner;
        _lazyCache = lazyCache;
    }

    public Task<List<ConversionMonthlyDto>> GetMonthlyAsync(
        DateTime startDate,
        DateTime endDate,
        IReadOnlyList<string> iptalKodlari,
        CancellationToken cancellationToken = default)
    {
        // İptal kodları sonucu değiştirir; sıralanmış hâli anahtara girer,
        // aksi hâlde aynı küme farklı sırada gelince ayrı satır olarak önbelleğe düşer.
        var kodlar = string.Join('-', iptalKodlari.OrderBy(k => k, StringComparer.Ordinal));
        var key    = $"conversion:monthly:{startDate:yyyyMMdd}-{endDate:yyyyMMdd}:{kodlar}";

        return _lazyCache.GetOrAddAsync(
            key, c => _inner.GetMonthlyAsync(startDate, endDate, iptalKodlari, c), cancellationToken);
    }

    // Aşağıdakiler kullanıcının seçtiği aralığa bağlı; önbelleklenmez.

    public Task<List<ConversionSummaryDto>> GetSummaryAsync(
        DateTime startDate, DateTime endDate, IReadOnlyList<string> iptalKodlari,
        CancellationToken cancellationToken = default) =>
        _inner.GetSummaryAsync(startDate, endDate, iptalKodlari, cancellationToken);

    public Task<List<ConversionDetailDto>> GetDetailAsync(
        DateTime startDate, DateTime endDate, string sortBy, int page, int pageSize,
        IReadOnlyList<string> iptalKodlari, CancellationToken cancellationToken = default) =>
        _inner.GetDetailAsync(startDate, endDate, sortBy, page, pageSize, iptalKodlari, cancellationToken);

    public Task<List<ConversionDetailDto>> GetDetailForExportAsync(
        DateTime startDate, DateTime endDate, string sortBy,
        IReadOnlyList<string> iptalKodlari, CancellationToken cancellationToken = default) =>
        _inner.GetDetailForExportAsync(startDate, endDate, sortBy, iptalKodlari, cancellationToken);

    public Task<List<ConversionTrendDto>> GetTrendAsync(
        DateTime startDate, DateTime endDate, IReadOnlyList<string> iptalKodlari,
        CancellationToken cancellationToken = default) =>
        _inner.GetTrendAsync(startDate, endDate, iptalKodlari, cancellationToken);

    public Task<List<ConversionBreakdownDto>> GetBreakdownAsync(
        DateTime startDate, DateTime endDate, ConversionDimension dimension,
        IReadOnlyList<string> iptalKodlari, CancellationToken cancellationToken = default) =>
        _inner.GetBreakdownAsync(startDate, endDate, dimension, iptalKodlari, cancellationToken);

    public Task<List<ConversionRecordDto>> GetCustomerRecordsAsync(
        string tcKimlik, CancellationToken cancellationToken = default) =>
        _inner.GetCustomerRecordsAsync(tcKimlik, cancellationToken);
}
