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
using DataAnalysis.Application.Features.Vehicle.Queries.GetVehicleHeatmap;


namespace DataAnalysis.Application.Common.Interfaces;

public interface IExcelExportService
{
    byte[] BuildHeatmapExport(List<GetHeatmapQueryResponse> data, string productGroup, string filterSummary = "");
    byte[] BuildRegionHeatmapExport(List<GetRegionHeatmapQueryResponse> data, string productGroup, string filterSummary = "");
    byte[] BuildBrandHeatmapExport(List<BrandHeatmapResponse> data, string productGroup, string filterSummary = "");
    byte[] BuildCityHeatmapExport(List<CityHeatmapResponse> data, string productGroup, string filterSummary = "");
    byte[] BuildVehicleHeatmapExport(List<VehicleHeatmapResponse> data, string rowHeader, string productGroup, string filterSummary = "");
    byte[] BuildCompanyHeatmapExport(List<GetCompanyHeatmapResponse> data, string productGroup, string filterSummary = "");
    byte[] BuildAgencyHeatmapExport(List<GetAgencyHeatmapResponse> data, string productGroup, string filterSummary = "");
    byte[] BuildConversionSummaryExport(List<ConversionSummaryResponse> rows,DateTime startDate,DateTime endDate);
    byte[] BuildConversionDetailExport(List<ConversionDetailItem> rows,DateTime startDate,DateTime endDate);

    /// <summary>Senelik rapor: özet pivot, grafik verisi, kırılımlar ve ham tablo.</summary>
    byte[] BuildConversionYearlyExport(
        ConversionComparisonResponse comparison,
        ConversionBreakdownComparisonResponse breakdown);

    /// <summary>Karlılık Raporu: rapor, grafik, kırılım, veri ve tanımlar sayfaları.</summary>
    byte[] BuildProfitabilityExport(ReportExcelInput input);

    /// <summary>Karlılık formül simülasyonu: mevcut, yeni ve fark, raporun kırılımıyla.</summary>
    byte[] BuildMeasureSimulationExport(MeasureSimulationExcelInput input);
}
