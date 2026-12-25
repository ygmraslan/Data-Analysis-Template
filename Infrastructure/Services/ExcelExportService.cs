using DataAnalysis.Application.Common.Interfaces;
using DataAnalysis.Application.Features.Agency.Queries.GetAgencyHeatmap;
using DataAnalysis.Application.Features.Brand.Queries.GetBrandHeatmap;
using DataAnalysis.Application.Features.City.Queries.GetCityHeatmap;
using DataAnalysis.Application.Features.Company.Queries.GetCompanyHeatmap;
using DataAnalysis.Application.Features.Conversion.Queries.GetConversionDetail;
using DataAnalysis.Application.Features.Conversion.Queries.GetConversionBreakdownComparison;
using DataAnalysis.Application.Features.Conversion.Queries.GetConversionComparison;
using DataAnalysis.Application.Features.Conversion.Queries.GetConversionSummary;
using DataAnalysis.Application.Features.Dashboard.Queries.GetHeatmap;
using DataAnalysis.Application.Features.Reporting.Measures;
using DataAnalysis.Application.Features.Reporting.Models;
using DataAnalysis.Application.Features.Region.Queries.GetRegionHeatmap;
using DataAnalysis.Infrastructure.Excel;
using DataAnalysis.Application.Features.Vehicle.Queries.GetVehicleHeatmap;

namespace DataAnalysis.Infrastructure.Services;

public class ExcelExportService : IExcelExportService
{
    public byte[] BuildHeatmapExport(List<GetHeatmapQueryResponse> data, string productGroup, string filterSummary = "")
        => new HeatmapExcelExport().Build(data, productGroup, filterSummary);

    public byte[] BuildRegionHeatmapExport(List<GetRegionHeatmapQueryResponse> data, string productGroup, string filterSummary = "")
        => new RegionHeatmapExcelExport().Build(data, productGroup, filterSummary);

    public byte[] BuildBrandHeatmapExport(List<BrandHeatmapResponse> data, string productGroup, string filterSummary = "")
        => new BrandHeatmapExcelExport().Build(data, productGroup, filterSummary);

    public byte[] BuildCityHeatmapExport(List<CityHeatmapResponse> data, string productGroup, string filterSummary = "")
        => new CityHeatmapExcelExport().Build(data, productGroup, filterSummary);

    public byte[] BuildVehicleHeatmapExport(List<VehicleHeatmapResponse> data, string rowHeader, string productGroup, string filterSummary = "")
        => new VehicleHeatmapExcelExport().Build(data, rowHeader, productGroup, filterSummary);

    public byte[] BuildCompanyHeatmapExport(List<GetCompanyHeatmapResponse> data, string productGroup, string filterSummary = "")
        => new CompanyHeatmapExcelExport().Build(data, productGroup, filterSummary);

    public byte[] BuildAgencyHeatmapExport(List<GetAgencyHeatmapResponse> data, string productGroup, string filterSummary = "")
        => new AgencyHeatmapExcelExport().Build(data, productGroup, filterSummary);  

    public byte[] BuildConversionSummaryExport(
        List<ConversionSummaryResponse> rows,
        DateTime startDate,
        DateTime endDate)
        => new ConversionSummaryExcelExport().Build(rows, startDate, endDate);

    public byte[] BuildConversionDetailExport(
        List<ConversionDetailItem> rows,
        DateTime startDate,
        DateTime endDate)
        => new ConversionDetailExcelExport().Build(rows, startDate, endDate);

    public byte[] BuildConversionYearlyExport(
        ConversionComparisonResponse comparison,
        ConversionBreakdownComparisonResponse breakdown)
        => new ConversionYearlyExcelExport().Build(comparison, breakdown);

    public byte[] BuildProfitabilityExport(ReportExcelInput input)
        => new ProfitabilityExcelExport().Build(input);

    public byte[] BuildMeasureSimulationExport(MeasureSimulationExcelInput input)
        => MeasureSimulationExcelExport.Build(input);
}
