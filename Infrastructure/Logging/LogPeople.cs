using System.Globalization;
using DataAnalysis.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace DataAnalysis.Infrastructure.Logging;

/// <summary>
/// Kişi araması. Kullanıcı sayısı az olduğundan adlar bellekte karşılaştırılır; böylece "ışık" → "IŞIK",
/// "ilker" → "İLKER" veritabanının dil ayarından bağımsız bulunur. Silinmiş kullanıcılar da aranır.
/// </summary>
internal static class LogPeople
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static async Task<List<int>?> FindAsync(AppDbContext context, string? search, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(search)) return null;
        var term = search.Trim();
        var users = await context.Users.IgnoreQueryFilters().AsNoTracking()
            .Select(x => new { x.Id, Name = x.FirstName + " " + x.LastName, x.Email })
            .ToListAsync(ct);

        return users
            .Where(x => Tr.CompareInfo.IndexOf(x.Name, term, CompareOptions.IgnoreCase) >= 0
                || x.Email.Contains(term, StringComparison.OrdinalIgnoreCase))
            .Select(x => x.Id)
            .ToList();
    }
}
