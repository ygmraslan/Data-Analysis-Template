using DataAnalysis.Application.Common.Enums;

namespace DataAnalysis.Infrastructure.Snapshots.CustomSegment;

internal static class SegmentOptionsSnapshotKeys
{
    public static string Options(ProductGroup pg) => $"segment:options:{pg}";
}
