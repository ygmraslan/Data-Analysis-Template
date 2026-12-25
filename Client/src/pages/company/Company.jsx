import { useState, useEffect, useMemo } from 'react'
import { usePermission } from '../../hooks/usePermission'
import { exportCompanyReport } from '../../api/exportApi'
import * as companyApi from '../../api/companyApi'
import useDetailFilterStore from '../../store/detailFilterStore'
import { stripBusinessSource } from '../../utils/detailFilter'
import PageTitle from '../../components/ui/PageTitle'
import SectionLabel from '../../components/ui/SectionLabel'
import ReportExportButton from '../../components/ui/ReportExportButton'
import DetailFilterModal from '../../components/filters/DetailFilterModal'
import ProductGroupToggle from '../../components/filters/ProductGroupToggle'
import OptionalProductToggle from '../../components/filters/OptionalProductToggle'
import CompanyKpiSection from '../../components/company/CompanyKpiSection'
import CompanyListSection from '../../components/company/CompanyListSection'
import CompanyRenewalSection from '../../components/company/CompanyRenewalSection'
import CompanyTrendSection from '../../components/company/CompanyTrendSection'
import CompanyHeatmapSection from '../../components/company/CompanyHeatmapSection'

export default function Company() {
  const { hasPermission } = usePermission()
  const productGroup    = useDetailFilterStore(s => s.productGroup)
  const filter          = useDetailFilterStore(s => s.filter)
  const setProductGroup = useDetailFilterStore(s => s.setProductGroup)
  const setFilter       = useDetailFilterStore(s => s.setFilter)
  const setIncludeOptionalProduct = useDetailFilterStore(s => s.setIncludeOptionalProduct)
   const companyFilter = useMemo(() => stripBusinessSource(filter), [filter])

  const [defaultCompany,   setDefaultCompany]   = useState('')
  const [selectedCompany,  setSelectedCompany]  = useState('')
  const [companyList,      setCompanyList]      = useState([])

  useEffect(() => {
    companyApi.getCompanyKpi(productGroup, companyFilter)
      .then(r => {
        const company = r.data?.defaultCompany ?? ''
        setDefaultCompany(company)
        setSelectedCompany(company)
      })
      .catch(() => {})

    companyApi.getCompanyList(productGroup, companyFilter)
      .then(r => setCompanyList(r.data))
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
      <DetailFilterModal
        productGroup={productGroup}
        value={filter}
        onChange={setFilter}
        enabled={['insuredType', 'product', 'vehicleType']}
      />
      {hasPermission('Company.Report.Export') && (
        <ReportExportButton
          exportFn={() => exportCompanyReport(productGroup,filter)}
        />
      )}
    </div>
  )

  return (
    <div className="space-y-6">

      <PageTitle
        title="Şirket Geçiş Analizi — Haftalık"
        action={actions}
      />

      {/* KPI Section */}
      {hasPermission('Company.Kpi.View') && (
        <div>
          <SectionLabel>Şirket Geçiş</SectionLabel>
          <CompanyKpiSection 
            productGroup={productGroup} 
            filter={companyFilter}
            onDefaultCompany={(company) => {
              setDefaultCompany(company)
              if (!selectedCompany) setSelectedCompany(company)
            }}
          />
        </div>
      )}

      {/* List & Renewal Trend Section */}
      {(hasPermission('Company.List.View') || hasPermission('Company.Renewal.View')) && (
        <div>
          <SectionLabel>Şirket Sıralaması & Yenileme Tipi Trendi</SectionLabel>
          <div className="grid grid-cols-1 xl:grid-cols-2 gap-4">
            {hasPermission('Company.List.View') && (
              <CompanyListSection
                productGroup={productGroup}
                selectedCompany={selectedCompany}
                onCompanySelect={setSelectedCompany}
                filter={companyFilter}
              />
            )}
            {hasPermission('Company.Renewal.View') && (
              <CompanyRenewalSection productGroup={productGroup} filter={companyFilter} />
            )}
          </div>
        </div>
      )}

      {/* Company Trend & Profile Section */}
      {(hasPermission('Company.Trend.View') || hasPermission('Company.Profile.View')) && (
        <div>
          <SectionLabel>Seçili Şirket Profili</SectionLabel>
          <CompanyTrendSection
            productGroup={productGroup}
            defaultCompany={defaultCompany}
            companyList={companyList}
            onCompanyChange={setSelectedCompany}
            filter={companyFilter}
          />
        </div>
      )}

      {/* Heatmap Section */}
      {hasPermission('Company.Heatmap.View') && (
        <div>
          <SectionLabel>Şirket Geçiş Heatmap</SectionLabel>
          <CompanyHeatmapSection productGroup={productGroup} filter={companyFilter} />
        </div>
      )}

    </div>
  )
}
