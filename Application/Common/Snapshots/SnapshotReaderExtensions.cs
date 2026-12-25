namespace DataAnalysis.Application.Common.Snapshots;

public static class SnapshotReaderExtensions
{
    /// <summary>
    /// Snapshot'ta kayıt varsa onu döndürür, yoksa canlı sorguya düşer.
    /// Cached* repository'lerin tamamının okuma deseni budur.
    /// </summary>
    public static async Task<T> GetOrLiveAsync<T>(
        this ISnapshotReader reader,
        string logicalKey,
        Func<CancellationToken, Task<T>> live,
        CancellationToken cancellationToken = default)
        where T : class
    {
        var cached = await reader.GetAsync<T>(logicalKey, cancellationToken);
        return cached ?? await live(cancellationToken);
    }
}
