import { usePermission } from '../../hooks/usePermission'
import { exportRegionReport } from '../../api/exportApi'
import useDetailFilterStore from '../../store/detailFilterStore'
import PageTitle from '../../components/ui/PageTitle'
import SectionLabel from '../../components/ui/SectionLabel'
import ReportExportButton from '../../components/ui/ReportExportButton'
import DetailFilterModal from '../../components/filters/DetailFilterModal'
import ProductGroupToggle from '../../components/filters/ProductGroupToggle'
import OptionalProductToggle from '../../components/filters/OptionalProductToggle'
import RegionKpiSection from '../../components/region/RegionKpiSection'
import RegionTrendSection from '../../components/region/RegionTrendSection'
import RegionHeatmapSection from '../../components/region/RegionHeatmapSection'

export default function Region() {
  const { hasPermission } = usePermission()
  const productGroup    = useDetailFilterStore(s => s.productGroup)
  const filter          = useDetailFilterStore(s => s.filter)
  const setProductGroup = useDetailFilterStore(s => s.setProductGroup)
  const setFilter       = useDetailFilterStore(s => s.setFilter)
  const setIncludeOptionalProduct = useDetailFilterStore(s => s.setIncludeOptionalProduct)

  const actions = (
    <div className="flex items-center gap-2">
      <ProductGroupToggle value={productGroup} onChange={setProductGroup} />
      <OptionalProductToggle
        productGroup={productGroup}
        value={filter.includeOptionalProduct}
        onChange={setIncludeOptionalProduct}
      />
      <DetailFilterModal productGroup={productGroup} value={filter} onChange={setFilter} />
      {hasPermission('Region.Report.Export') && (
        <ReportExportButton
          exportFn={() => exportRegionReport(productGroup,filter)}
        />
      )}
    </div>
  )

  return (
    <div className="space-y-6">

      <PageTitle
        title="Bölge Analizi — Haftalık"
        action={actions}
      />

      {hasPermission('Region.Kpi.View') && (
        <div>
          <SectionLabel>Bölge Üretim</SectionLabel>
          <RegionKpiSection productGroup={productGroup} filter={filter} />
        </div>
      )}

      {hasPermission('Region.Trend.View') && (
        <div>
          <SectionLabel>Haftalık Net Prim Trendi</SectionLabel>
          <RegionTrendSection productGroup={productGroup} filter={filter} />
        </div>
      )}

      {hasPermission('Region.Heatmap.View') && (
        <div>
          <SectionLabel>Net Prim Heatmap</SectionLabel>
          <RegionHeatmapSection productGroup={productGroup} filter={filter} />
        </div>
      )}

    </div>
  )
}
