import { useState, useEffect, useRef } from 'react'
import * as conversionApi from '../../api/conversionApi'
import { exportConversionSummary, exportConversionDetail } from '../../api/exportApi'
import { useExport } from '../../hooks/useExport'
import { usePermission } from '../../hooks/usePermission'
import useConversionStore from '../../store/conversionStore'
import PageTitle from '../../components/ui/PageTitle'
import SectionLabel from '../../components/ui/SectionLabel'
import AlertMessage from '../../components/ui/AlertMessage'
import ExportButton from '../../components/ui/ExportButton'
import Card from '../../components/ui/Card'
import ConversionDateFilter from '../../components/conversion/ConversionDateFilter'
import ConversionSummaryTable from '../../components/conversion/ConversionSummaryTable'
import ConversionPieSection from '../../components/conversion/ConversionPieSection'
import ConversionDetailTable from '../../components/conversion/ConversionDetailTable'
import CustomerDetailModal from '../../components/conversion/CustomerDetailModal'

const PageIcon = (
  <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
    <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
    <polyline points="14 2 14 8 20 8" />
    <path d="M9 15l2 2 4-4" />
  </svg>
)


export default function Conversion() {
  const startDate = useConversionStore(s => s.startDate)
  const endDate   = useConversionStore(s => s.endDate)
  const sortBy    = useConversionStore(s => s.sortBy)
  const page      = useConversionStore(s => s.page)
  const setPage   = useConversionStore(s => s.setPage)
  const mebdeDahil = useConversionStore(s => s.mebdeDahil)

  const [summary, setSummary]           = useState(null)
  const [summaryLoading, setSummaryLoading] = useState(false)
  const [detail, setDetail]             = useState(null)
  const [detailLoading, setDetailLoading]   = useState(false)
  const [error, setError]               = useState('')
  const [selected, setSelected]         = useState(null)

  const summaryAbort = useRef(null)
  const detailAbort  = useRef(null)

  const { hasPermission } = usePermission()
  const canExport = hasPermission('Conversion.Report.Export')

  const { trigger: exportSummary, loading: exportSummaryLoading } = useExport(
    () => exportConversionSummary(startDate, endDate, mebdeDahil),
  )

  const { trigger: exportDetail, loading: exportDetailLoading } = useExport(
    () => exportConversionDetail(startDate, endDate, sortBy, mebdeDahil),
  )

  useEffect(() => {
    if (!startDate || !endDate) return

    summaryAbort.current?.abort()
    const controller = new AbortController()
    summaryAbort.current = controller

    setSummaryLoading(true)
    setError('')

    conversionApi
      .getConversionSummary(startDate, endDate, mebdeDahil, controller.signal)
      .then(res => {
        if (controller.signal.aborted) return
        setSummary(res.data)
        setSummaryLoading(false)
      })
      .catch(err => {
        if (controller.signal.aborted || err.code === 'ERR_CANCELED') return
        setError(err.response?.data?.message || 'Özet verileri yüklenemedi.')
        setSummary(null)
        setSummaryLoading(false)
      })

    return () => controller.abort()
  }, [startDate, endDate, mebdeDahil])

  useEffect(() => {
    if (!startDate || !endDate) return

    detailAbort.current?.abort()
    const controller = new AbortController()
    detailAbort.current = controller

    setDetailLoading(true)

    conversionApi
      .getConversionDetail(startDate, endDate, sortBy, page, mebdeDahil, controller.signal)
      .then(res => {
        if (controller.signal.aborted) return
        setDetail(res.data)
        setDetailLoading(false)
      })
      .catch(err => {
        if (controller.signal.aborted || err.code === 'ERR_CANCELED') return
        setError(err.response?.data?.message || 'Detay verileri yüklenemedi.')
        setDetail(null)
        setDetailLoading(false)
      })

    return () => controller.abort()
  }, [startDate, endDate, sortBy, page, mebdeDahil])

  const busy = summaryLoading || detailLoading
  const started = Boolean(startDate && endDate)

  return (
    <div className="space-y-6">
      <PageTitle
        icon={PageIcon}
        title="Poliçeleştirme Analizi"
        subtitle="Teklif → poliçe dönüşümü"
      />

      <ConversionDateFilter busy={busy} />

      {error && <AlertMessage type="error" message={error} />}

      {!started && (
        <Card>
          <p className="py-12 text-center text-sm text-slate-400 dark:text-slate-500">
            Dönem seçip <span className="font-semibold text-slate-600 dark:text-slate-300">Uygula</span> düğmesine basın.
          </p>
        </Card>
      )}

      {started && (
        <>
          <ConversionSummaryTable
            rows={summary}
            loading={summaryLoading}
            actions={
              canExport && summary?.length > 0 ? (
                <ExportButton onClick={exportSummary} loading={exportSummaryLoading} />
              ) : null
            }
          />

          <div>
            <SectionLabel>Dağılımlar</SectionLabel>
            <ConversionPieSection
              startDate={startDate}
              endDate={endDate}
              mebdeDahil={mebdeDahil}
            />
          </div>

          <ConversionDetailTable
            data={detail}
            loading={detailLoading}
            page={page}
            onPageChange={setPage}
            onRowClick={setSelected}
            actions={
              canExport && detail?.items?.length > 0 ? (
                <ExportButton onClick={exportDetail} loading={exportDetailLoading} />
              ) : null
            }
          />
        </>
      )}

      {selected && (
        <CustomerDetailModal
          customer={selected}
          startDate={startDate}
          endDate={endDate}
          onClose={() => setSelected(null)}
        />
      )}
    </div>
  )
}
