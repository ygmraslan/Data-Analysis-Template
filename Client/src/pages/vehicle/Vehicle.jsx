import { useState, useEffect } from 'react'
import { usePermission } from '../../hooks/usePermission'
import { exportVehicleReport } from '../../api/exportApi'
import * as vehicleApi from '../../api/vehicleApi'
import useDetailFilterStore from '../../store/detailFilterStore'
import PageTitle from '../../components/ui/PageTitle'
import SectionLabel from '../../components/ui/SectionLabel'
import ReportExportButton from '../../components/ui/ReportExportButton'
import DetailFilterModal from '../../components/filters/DetailFilterModal'
import ProductGroupToggle from '../../components/filters/ProductGroupToggle'
import OptionalProductToggle from '../../components/filters/OptionalProductToggle'
import VehicleKpiSection from '../../components/vehicle/VehicleKpiSection'
import VehicleAgeSection from '../../components/vehicle/VehicleAgeSection'
import VehiclePriceSection from '../../components/vehicle/VehiclePriceSection'
import VehicleBodySegmentSection from '../../components/vehicle/VehicleBodySegmentSection'
import VehicleHeatmapSection from '../../components/vehicle/VehicleHeatmapSection'

export default function Vehicle() {
  const { hasPermission }  = usePermission()
  const productGroup    = useDetailFilterStore(s => s.productGroup)
  const filter          = useDetailFilterStore(s => s.filter)
  const setProductGroup = useDetailFilterStore(s => s.setProductGroup)
  const setFilter       = useDetailFilterStore(s => s.setFilter)
  const setIncludeOptionalProduct = useDetailFilterStore(s => s.setIncludeOptionalProduct)

  const [defaultAgeGroup,   setDefaultAgeGroup]   = useState(null)
  const [defaultPriceRange, setDefaultPriceRange] = useState(null)

  useEffect(() => {
    setDefaultAgeGroup(null)
    setDefaultPriceRange(null)
    vehicleApi.getVehicleKpi(productGroup, filter)
      .then(r => {
        setDefaultAgeGroup(r.data?.topGainerAge ?? '')
        setDefaultPriceRange(r.data?.topGainerPrice ?? '')
      })
      .catch(() => {
        setDefaultAgeGroup('')
        setDefaultPriceRange('')
      })
  }, [productGroup, filter])

  const actions = (
    <div className="flex items-center gap-2">
      <ProductGroupToggle value={productGroup} onChange={setProductGroup} />
      <OptionalProductToggle
        productGroup={productGroup}
        value={filter.includeOptionalProduct}
        onChange={setIncludeOptionalProduct}
      />
      <DetailFilterModal productGroup={productGroup} value={filter} onChange={setFilter} />
      {hasPermission('Vehicle.Report.Export') && (
        <ReportExportButton
          exportFn={() => exportVehicleReport(productGroup,filter)}
        />
      )}
    </div>
  )

  return (
    <div className="space-y-6">

      <PageTitle title="Araç Analizi — Haftalık" action={actions} />

      {hasPermission('Vehicle.Kpi.View') && (
        <div>
          <SectionLabel>Araç Üretim</SectionLabel>
          <VehicleKpiSection productGroup={productGroup} filter={filter} />
        </div>
      )}

      {(hasPermission('Vehicle.Age.View') || hasPermission('Vehicle.Price.View')) && (
        <div>
          <SectionLabel>Araç Yaşı & Bedel Trend</SectionLabel>
          <div className="grid grid-cols-1 xl:grid-cols-2 gap-4">
            {hasPermission('Vehicle.Age.View') && (
              <VehicleAgeSection productGroup={productGroup} defaultAgeGroup={defaultAgeGroup ?? ''} filter={filter} />
            )}
            {hasPermission('Vehicle.Price.View') && (
              <VehiclePriceSection productGroup={productGroup} defaultPriceRange={defaultPriceRange ?? ''} filter={filter} />
            )}
          </div>
        </div>
      )}

      {(hasPermission('Vehicle.Body.View') || hasPermission('Vehicle.Segment.View')) && (
        <div>
          <SectionLabel>Gövde Tipi & Segment Dağılımı</SectionLabel>
          <VehicleBodySegmentSection productGroup={productGroup} filter={filter} />
        </div>
      )}

      {hasPermission('Vehicle.Heatmap.View') && (
        <div>
          <SectionLabel>Araç Net Prim Heatmap</SectionLabel>
          <VehicleHeatmapSection productGroup={productGroup} filter={filter} />
        </div>
      )}

    </div>
  )
}
