import { useState, useEffect } from 'react'
import { usePermission } from '../../hooks/usePermission'
import { exportBrandReport } from '../../api/exportApi'
import * as brandApi from '../../api/brandApi'
import useDetailFilterStore from '../../store/detailFilterStore'
import PageTitle from '../../components/ui/PageTitle'
import SectionLabel from '../../components/ui/SectionLabel'
import ReportExportButton from '../../components/ui/ReportExportButton'
import DetailFilterModal from '../../components/filters/DetailFilterModal'
import ProductGroupToggle from '../../components/filters/ProductGroupToggle'
import OptionalProductToggle from '../../components/filters/OptionalProductToggle'
import BrandKpiSection from '../../components/brand/BrandKpiSection'
import BrandTrendSection from '../../components/brand/BrandTrendSection'
import BrandModelSection from '../../components/brand/BrandModelSection'
import BrandHeatmapSection from '../../components/brand/BrandHeatmapSection'

export default function Brand() {
  const { hasPermission } = usePermission()
  const productGroup    = useDetailFilterStore(s => s.productGroup)
  const filter          = useDetailFilterStore(s => s.filter)
  const setProductGroup = useDetailFilterStore(s => s.setProductGroup)
  const setFilter       = useDetailFilterStore(s => s.setFilter)
  const setIncludeOptionalProduct = useDetailFilterStore(s => s.setIncludeOptionalProduct)

  const [defaultBrand,  setDefaultBrand]  = useState('')
  const [selectedBrand, setSelectedBrand] = useState('')

  useEffect(() => {
    brandApi.getBrandKpi(productGroup, filter)
      .then(r => {
        const brand = r.data?.defaultBrand ?? ''
        setDefaultBrand(brand)
        setSelectedBrand(brand)
      })
      .catch(() => {})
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
      {hasPermission('Brand.Report.Export') && (
        <ReportExportButton
          exportFn={() => exportBrandReport(productGroup,filter)}
        />
      )}
    </div>
  )

  return (
    <div className="space-y-6">

      <PageTitle
        title="Marka Analizi — Haftalık"
        action={actions}
      />

      {hasPermission('Brand.Kpi.View') && (
        <div>
          <SectionLabel>Marka Üretim</SectionLabel>
          <BrandKpiSection productGroup={productGroup} filter={filter} />
        </div>
      )}

      {hasPermission('Brand.Trend.View') && (
        <div>
          <SectionLabel>Haftalık Poliçe Trendi & Model Dağılımı</SectionLabel>
          <div className="space-y-4">
            <BrandTrendSection
              productGroup={productGroup}
              defaultBrand={defaultBrand}
              onBrandChange={setSelectedBrand}
              filter={filter}
            />
            {hasPermission('Brand.Models.View') && selectedBrand && (
              <BrandModelSection
                productGroup={productGroup}
                brand={selectedBrand}
                filter={filter}
              />
            )}
          </div>
        </div>
      )}

      {hasPermission('Brand.Heatmap.View') && (
        <div>
          <SectionLabel>Marka Net Prim Heatmap</SectionLabel>
          <BrandHeatmapSection productGroup={productGroup} filter={filter} />
        </div>
      )}

    </div>
  )
}
