using DataAnalysis.Application.Common;
using DataAnalysis.Application.Common.Interfaces;
using DataAnalysis.Application.Features.AuditLogs;
using DataAnalysis.Domain.Entities.Logging;
using DataAnalysis.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace DataAnalysis.Infrastructure.Logging;

public sealed class AuditLogReader : IAuditLogReader
{
    private readonly AppDbContext _context;

    public AuditLogReader(AppDbContext context) => _context = context;

    public async Task<Result<AuditLogPage>> GetPageAsync(AuditLogFilter filter, CancellationToken ct = default)
    {
        if (filter.InvalidMessage() is { } invalid)
            return Result<AuditLogPage>.Fail(invalid);

        var inDates = InDates(filter);
        var modules = await inDates.Select(x => x.Module).Distinct().ToListAsync(ct);

        var query = await ApplyAsync(inDates, filter, ct);
        var counts = await query.GroupBy(x => new { x.Category, x.Result })
            .Select(g => new { g.Key.Category, g.Key.Result, Count = g.Count() })
            .ToListAsync(ct);
        int Ok(AuditCategory c) => counts.Where(x => x.Category == c && x.Result == AuditResult.Success).Sum(x => x.Count);
        int Of(AuditResult r) => counts.Where(x => x.Result == r).Sum(x => x.Count);

        var cards = new AuditLogCards(
            All: counts.Sum(x => x.Count),
            People: await query.Select(x => x.UserId).Distinct().CountAsync(ct),
            Admin: Ok(AuditCategory.Admin),
            Downloads: Ok(AuditCategory.Download),
            DownloadPeople: await InCard(query, AuditLogCard.Download).Select(x => x.UserId).Distinct().CountAsync(ct),
            Views: Ok(AuditCategory.View),
            ViewModules: await InCard(query, AuditLogCard.View).Select(x => x.Module).Distinct().CountAsync(ct),
            Forbidden: Of(AuditResult.Forbidden),
            Errors: Of(AuditResult.Error));

        var total = filter.Card switch
        {
            AuditLogCard.Admin => cards.Admin,
            AuditLogCard.Download => cards.Downloads,
            AuditLogCard.View => cards.Views,
            AuditLogCard.Problem => cards.Forbidden + cards.Errors,
            _ => cards.All,
        };
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)filter.PageSize));
        var page = Math.Clamp(filter.Page, 1, pages);

        return Result<AuditLogPage>.Ok(new AuditLogPage
        {
            Page = new LogPage<AuditLogRow, AuditLogCards>
            {
                Rows = await RowsAsync(InCard(query, filter.Card), (page - 1) * filter.PageSize, filter.PageSize, ct),
                TotalCount = total,
                TotalPages = pages,
                Page = page,
                Cards = cards,
            },
            Modules = modules.Order(StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true)).ToList(),
        });
    }

    public async Task<(IReadOnlyList<AuditLogRow> Rows, int TotalCount)> GetExportAsync(AuditLogFilter filter, CancellationToken ct = default)
    {
        var query = InCard(await ApplyAsync(InDates(filter), filter, ct), filter.Card);
        return (await RowsAsync(query, 0, LogFilter.MaxExportRows, ct), await query.CountAsync(ct));
    }

    // Silinmiş kullanıcının kayıtları da görünür; denetim kaydı kullanıcıyla birlikte kaybolmamalı.
    private IQueryable<AuditLog> InDates(AuditLogFilter filter)
    {
        var query = _context.AuditLogs.IgnoreQueryFilters().AsNoTracking();
        if (filter.Start is { } start) query = query.Where(x => x.CreatedDate >= start.UtcDateTime);
        if (filter.End is { } end) query = query.Where(x => x.CreatedDate < end.UtcDateTime);
        return query;
    }

    private async Task<IQueryable<AuditLog>> ApplyAsync(IQueryable<AuditLog> query, AuditLogFilter filter, CancellationToken ct)
    {
        if (await LogPeople.FindAsync(_context, filter.Search, ct) is { } people)
            query = query.Where(x => people.Contains(x.UserId));
        if (!string.IsNullOrWhiteSpace(filter.Module))
            query = query.Where(x => x.Module == filter.Module);
        if (filter.Result is { } result)
            query = query.Where(x => x.Result == result);
        if (!string.IsNullOrWhiteSpace(filter.Ip))
        {
            var ip = filter.Ip.Trim();
            query = query.Where(x => x.IpAddress.StartsWith(ip));
        }
        return query;
    }

    private static IQueryable<AuditLog> InCard(IQueryable<AuditLog> query, AuditLogCard card) => card switch
    {
        AuditLogCard.Admin => query.Where(x => x.Category == AuditCategory.Admin && x.Result == AuditResult.Success),
        AuditLogCard.Download => query.Where(x => x.Category == AuditCategory.Download && x.Result == AuditResult.Success),
        AuditLogCard.View => query.Where(x => x.Category == AuditCategory.View && x.Result == AuditResult.Success),
        AuditLogCard.Problem => query.Where(x => x.Result == AuditResult.Forbidden || x.Result == AuditResult.Error),
        _ => query,
    };

    private static async Task<IReadOnlyList<AuditLogRow>> RowsAsync(IQueryable<AuditLog> query, int skip, int take, CancellationToken ct)
    {
        var rows = await query
            .OrderByDescending(x => x.CreatedDate).ThenByDescending(x => x.Id)
            .Skip(skip).Take(take)
            .Select(x => new
            {
                Row = new AuditLogRow
                {
                    Id = x.Id,
                    CreatedDate = x.CreatedDate,
                    FullName = x.User.FirstName + " " + x.User.LastName,
                    RoleName = x.User.Role.Name,
                    Email = x.User.Email,
                    Category = x.Category,
                    Result = x.Result,
                    Module = x.Module,
                    Sentence = x.ActionDescription,
                    Target = x.Target,
                    IpAddress = x.IpAddress,
                    Browser = x.Browser,
                    StatusCode = x.StatusCode,
                    ViewCount = x.ViewCount,
                    LastSeenDate = x.LastSeenDate,
                },
                x.Details,
                x.UserAgent,
            })
            .ToListAsync(ct);

        foreach (var r in rows)
        {
            r.Row.Details = LogJson.Read<AuditDetails>(r.Details);
            r.Row.System = BrowserParser.System(r.UserAgent);
        }
        return rows.Select(r => r.Row).ToList();
    }
}
