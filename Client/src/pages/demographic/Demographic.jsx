import { usePermission } from '../../hooks/usePermission'
import { exportDemoReport } from '../../api/demoApi'
import useDetailFilterStore from '../../store/detailFilterStore'
import PageTitle from '../../components/ui/PageTitle'
import SectionLabel from '../../components/ui/SectionLabel'
import ReportExportButton from '../../components/ui/ReportExportButton'
import DetailFilterModal from '../../components/filters/DetailFilterModal'
import ProductGroupToggle from '../../components/filters/ProductGroupToggle'
import OptionalProductToggle from '../../components/filters/OptionalProductToggle'
import DemoKpiSection from '../../components/demographic/DemoKpiSection'
import DemoInsuredGenderSection from '../../components/demographic/DemoInsuredGenderSection'
import DemoAgeGroupSection from '../../components/demographic/DemoAgeGroupSection'
import DemoInsuredCitySection from '../../components/demographic/DemoInsuredCitySection'

export default function Demographic() {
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
      {hasPermission('Demo.Report.Export') && (
        <ReportExportButton
          exportFn={() => exportDemoReport(productGroup,filter)}
        />
      )}
    </div>
  )

  return (
    <div className="space-y-6">

      <PageTitle title="Demografik Analiz — Haftalık" action={actions} />

      {hasPermission('Demo.Kpi.View') && (
        <div>
          <SectionLabel>Özet Göstergeler</SectionLabel>
          <DemoKpiSection productGroup={productGroup} filter={filter} />
        </div>
      )}

      {(hasPermission('Demo.InsuredType.View') || hasPermission('Demo.Gender.View')) && (
        <div>
          <SectionLabel>Sigortalı Türü & Cinsiyet Dağılımı</SectionLabel>
          <DemoInsuredGenderSection productGroup={productGroup} filter={filter} />
        </div>
      )}

      {hasPermission('Demo.AgeGroup.View') && (
        <div>
          <SectionLabel>Yaş Grubu Dağılımı</SectionLabel>
          <DemoAgeGroupSection productGroup={productGroup} filter={filter} />
        </div>
      )}

      {hasPermission('Demo.InsuredCity.View') && (
        <div>
          <SectionLabel>Sigortalı İli Dağılımı</SectionLabel>
          <DemoInsuredCitySection productGroup={productGroup} filter={filter} />
        </div>
      )}

    </div>
  )
}
