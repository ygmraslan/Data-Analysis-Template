using DataAnalysis.Application.Common;
using DataAnalysis.Application.Features.Reporting.Models;
using MediatR;

namespace DataAnalysis.Application.Features.Reporting.Queries.RunReport;

public sealed record RunReportQuery(ReportQueryRequest Request) : IRequest<Result<ReportView>>;
