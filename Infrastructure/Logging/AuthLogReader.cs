using DataAnalysis.Application.Common;
using DataAnalysis.Application.Common.Settings;
using DataAnalysis.Application.Features.AuthLogs;
using DataAnalysis.Application.Features.AuthLogs.Abstractions;
using DataAnalysis.Domain.Entities.Logging;
using DataAnalysis.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DataAnalysis.Infrastructure.Logging;

public sealed class AuthLogReader : IAuthLogReader
{
    private readonly AppDbContext _context;
    private readonly TimeSpan _codeLifetime;

    public AuthLogReader(AppDbContext context, IOptions<JwtSettings> jwt)
    {
        _context = context;
        _codeLifetime = TimeSpan.FromMinutes(jwt.Value.MfaTokenExpireMinutes);
    }

    public async Task<Result<LogPage<AuthLogRow, AuthLogCards>>> GetPageAsync(AuthLogFilter filter, CancellationToken ct = default)
    {
        if (filter.InvalidMessage() is { } invalid)
            return Result<LogPage<AuthLogRow, AuthLogCards>>.Fail(invalid);

        var query = await ApplyAsync(filter, ct);
        var counts = await query.GroupBy(x => x.Event)
            .Select(g => new { Event = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        int Of(params AuthEvent[] events) => counts.Where(x => events.Contains(x.Event)).Sum(x => x.Count);
        Task<int> People(AuthLogCard card) =>
            InCard(query, card).Where(x => x.UserId != null).Select(x => x.UserId).Distinct().CountAsync(ct);

        var cards = new AuthLogCards(
            All: counts.Sum(x => x.Count),
            People: await People(AuthLogCard.All),
            Sessions: Of(AuthEvent.Login, AuthEvent.Logout),
            SessionPeople: await People(AuthLogCard.Session),
            Failed: Of(AuthEvent.Failed),
            FailedIps: await InCard(query, AuthLogCard.Failed).Select(x => x.IpAddress).Distinct().CountAsync(ct),
            Lockouts: Of(AuthEvent.Lockout),
            LockoutPeople: await People(AuthLogCard.Lockout),
            Passwords: Of(AuthEvent.Password));

        var total = filter.Card switch
        {
            AuthLogCard.Session => cards.Sessions,
            AuthLogCard.Failed => cards.Failed,
            AuthLogCard.Lockout => cards.Lockouts,
            AuthLogCard.Password => cards.Passwords,
            _ => cards.All,
        };
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)filter.PageSize));
        var page = Math.Clamp(filter.Page, 1, pages);

        return Result<LogPage<AuthLogRow, AuthLogCards>>.Ok(new LogPage<AuthLogRow, AuthLogCards>
        {
            Rows = await RowsAsync(InCard(query, filter.Card), (page - 1) * filter.PageSize, filter.PageSize, ct),
            TotalCount = total,
            TotalPages = pages,
            Page = page,
            Cards = cards,
        });
    }

    public async Task<(IReadOnlyList<AuthLogRow> Rows, int TotalCount)> GetExportAsync(AuthLogFilter filter, CancellationToken ct = default)
    {
        var query = InCard(await ApplyAsync(filter, ct), filter.Card);
        return (await RowsAsync(query, 0, LogFilter.MaxExportRows, ct), await query.CountAsync(ct));
    }

    private async Task<IQueryable<AuthLog>> ApplyAsync(AuthLogFilter filter, CancellationToken ct)
    {
        var query = _context.AuthLogs.IgnoreQueryFilters().AsNoTracking();
        if (filter.Start is { } start) query = query.Where(x => x.CreatedDate >= start.UtcDateTime);
        if (filter.End is { } end) query = query.Where(x => x.CreatedDate < end.UtcDateTime);
        if (await LogPeople.FindAsync(_context, filter.Search, ct) is { } people)
        {
            // Kayıtlı olmayan e-postalar da aranır.
            var email = filter.Search!.Trim().ToLowerInvariant();
            query = query.Where(x => (x.UserId != null && people.Contains(x.UserId.Value)) || x.Email.ToLower().Contains(email));
        }
        if (filter.Result is { } result)
            query = query.Where(x => x.Result == result);
        if (!string.IsNullOrWhiteSpace(filter.Ip))
        {
            var ip = filter.Ip.Trim();
            query = query.Where(x => x.IpAddress.StartsWith(ip));
        }
        return query;
    }

    private static IQueryable<AuthLog> InCard(IQueryable<AuthLog> query, AuthLogCard card) => card switch
    {
        AuthLogCard.Session => query.Where(x => x.Event == AuthEvent.Login || x.Event == AuthEvent.Logout),
        AuthLogCard.Failed => query.Where(x => x.Event == AuthEvent.Failed),
        AuthLogCard.Lockout => query.Where(x => x.Event == AuthEvent.Lockout),
        AuthLogCard.Password => query.Where(x => x.Event == AuthEvent.Password),
        _ => query,
    };

    private async Task<IReadOnlyList<AuthLogRow>> RowsAsync(IQueryable<AuthLog> query, int skip, int take, CancellationToken ct)
    {
        var rows = await query
            .OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id)
            .Skip(skip).Take(take)
            .Select(x => new
            {
                Row = new AuthLogRow
                {
                    Id = x.Id,
                    CreatedDate = x.CreatedDate,
                    FullName = x.User != null ? x.User.FirstName + " " + x.User.LastName : null,
                    RoleName = x.User != null ? x.User.Role.Name : null,
                    // Kullanıcının e-postası sonradan değişse de denemede yazılan görünür.
                    Email = x.Email != "" ? x.Email : x.User != null ? x.User.Email : "",
                    Event = x.Event,
                    Result = x.Result,
                    Sentence = x.Reason,
                    IpAddress = x.IpAddress,
                    Browser = x.Browser,
                },
                x.Steps,
                x.MfaSessionId,
                x.UserAgent,
            })
            .ToListAsync(ct);

        foreach (var r in rows)
        {
            var steps = LogJson.Read<List<AuthLogStep>>(r.Steps);
            // Kodun süresinin dolduğu ayrıca yazılmaz; girilmeyen kod için adım okurken eklenir.
            var expiry = r.Row.CreatedDate + _codeLifetime;
            if (steps is not null && r.MfaSessionId is not null && r.Row.Result == AuthResult.Incomplete && expiry < DateTime.UtcNow)
                steps.Add(new AuthLogStep(expiry, "Kodun süresi doldu"));
            r.Row.Steps = steps;
            r.Row.System = BrowserParser.System(r.UserAgent);
        }
        return rows.Select(r => r.Row).ToList();
    }
}
