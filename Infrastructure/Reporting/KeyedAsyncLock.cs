namespace DataAnalysis.Infrastructure.Reporting;

/// <summary>
/// Anahtar başına kilit: aynı rapor isteği aynı anda birden çok gelirse kaynak veritabanı
/// yalnızca biri gider, diğerleri bekleyip onun sonucunu önbellekten alır.
/// Farklı istekler birbirini beklemez. Kimse beklemeyen kilit sözlükten silinir,
/// böylece istek sayısıyla bellek büyümez. Uygulama boyunca tek örnek (singleton).
/// </summary>
public sealed class KeyedAsyncLock
{
    private sealed class Entry
    {
        public readonly SemaphoreSlim Gate = new(1, 1);
        public int Users;
    }

    private readonly Dictionary<string, Entry> _entries = new(StringComparer.Ordinal);

    public async Task<IDisposable> AcquireAsync(string key, CancellationToken cancellationToken)
    {
        Entry entry;
        lock (_entries)
        {
            if (!_entries.TryGetValue(key, out entry!))
                _entries[key] = entry = new Entry();
            entry.Users++;
        }

        try
        {
            await entry.Gate.WaitAsync(cancellationToken);
        }
        catch
        {
            Leave(key, entry, held: false);
            throw;
        }

        return new Releaser(this, key, entry);
    }

    private void Leave(string key, Entry entry, bool held)
    {
        lock (_entries)
        {
            if (held)
                entry.Gate.Release();

            if (--entry.Users == 0)
            {
                _entries.Remove(key);
                entry.Gate.Dispose();
            }
        }
    }

    private sealed class Releaser(KeyedAsyncLock owner, string key, Entry entry) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
                owner.Leave(key, entry, held: true);
        }
    }
}
