using DataAnalysis.Application.Common;
using DataAnalysis.Application.Features.Reporting.Abstractions;
using DataAnalysis.Application.Features.Reporting.Models;
using MediatR;

namespace DataAnalysis.Application.Features.Reporting.Queries.GetReportDefinition;

public sealed record GetReportDefinitionQuery(string ReportCode) : IRequest<Result<ReportDefinitionInfo>>;

public sealed class GetReportDefinitionHandler : IRequestHandler<GetReportDefinitionQuery, Result<ReportDefinitionInfo>>
{
    private readonly IReportQueryService _service;

    public GetReportDefinitionHandler(IReportQueryService service)
    {
        _service = service;
    }

    public Task<Result<ReportDefinitionInfo>> Handle(GetReportDefinitionQuery query, CancellationToken cancellationToken) =>
        _service.GetDefinitionAsync(query.ReportCode, cancellationToken);
}
