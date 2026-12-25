using System.Text.Json;
using DataAnalysis.Application.Common;
using MediatR;

namespace DataAnalysis.Application.Features.Reporting.SavedViews;

/// <summary>
/// Kullanıcının kaydettiği rapor kurulumu ("Görünümlerim"). <see cref="State"/>
/// ekranın kendi biçimidir (filtreler, alt kırılım, sütunlar); sunucu içeriğini
/// yorumlamaz, yalnızca bir JSON nesnesi olduğunu ve boyutunu denetler. Görünüm
/// açılırken filtreler yine rapor sorgusunun doğrulamasından geçer.
/// </summary>
public sealed record SavedViewInfo
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public JsonElement State { get; init; }
    public DateTime CreatedDate { get; init; }
    public DateTime? UpdatedDate { get; init; }
}

/// <summary>Görünümler yalnızca sahibine açıktır; her işlem kullanıcıya göre süzülür.</summary>
public interface IReportSavedViewService
{
    Task<Result<IReadOnlyList<SavedViewInfo>>> ListAsync(string reportCode, int userId, CancellationToken cancellationToken = default);
    Task<Result<SavedViewInfo>> CreateAsync(string reportCode, int userId, string name, JsonElement state, CancellationToken cancellationToken = default);

    /// <summary>Adı ve/veya kurulumu değiştirir; boş geçilen alan olduğu gibi kalır.</summary>
    Task<Result<SavedViewInfo>> UpdateAsync(string reportCode, int userId, int id, string? name, JsonElement? state, CancellationToken cancellationToken = default);

    Task<Result> DeleteAsync(string reportCode, int userId, int id, CancellationToken cancellationToken = default);
}

public sealed record GetSavedViewsQuery(string ReportCode, int UserId) : IRequest<Result<IReadOnlyList<SavedViewInfo>>>;
public sealed record CreateSavedViewCommand(string ReportCode, int UserId, string Name, JsonElement State) : IRequest<Result<SavedViewInfo>>;
public sealed record UpdateSavedViewCommand(string ReportCode, int UserId, int Id, string? Name, JsonElement? State) : IRequest<Result<SavedViewInfo>>;
public sealed record DeleteSavedViewCommand(string ReportCode, int UserId, int Id) : IRequest<Result>;

public sealed class SavedViewHandlers(IReportSavedViewService service) :
    IRequestHandler<GetSavedViewsQuery, Result<IReadOnlyList<SavedViewInfo>>>,
    IRequestHandler<CreateSavedViewCommand, Result<SavedViewInfo>>,
    IRequestHandler<UpdateSavedViewCommand, Result<SavedViewInfo>>,
    IRequestHandler<DeleteSavedViewCommand, Result>
{
    public Task<Result<IReadOnlyList<SavedViewInfo>>> Handle(GetSavedViewsQuery q, CancellationToken ct) =>
        service.ListAsync(q.ReportCode, q.UserId, ct);

    public Task<Result<SavedViewInfo>> Handle(CreateSavedViewCommand c, CancellationToken ct) =>
        service.CreateAsync(c.ReportCode, c.UserId, c.Name, c.State, ct);

    public Task<Result<SavedViewInfo>> Handle(UpdateSavedViewCommand c, CancellationToken ct) =>
        service.UpdateAsync(c.ReportCode, c.UserId, c.Id, c.Name, c.State, ct);

    public Task<Result> Handle(DeleteSavedViewCommand c, CancellationToken ct) =>
        service.DeleteAsync(c.ReportCode, c.UserId, c.Id, ct);
}
