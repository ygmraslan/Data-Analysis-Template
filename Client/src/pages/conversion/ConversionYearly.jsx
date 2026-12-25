import { useState, useEffect, useRef } from 'react'
import * as conversionApi from '../../api/conversionApi'
import { exportConversionYearly } from '../../api/exportApi'
import { useExport } from '../../hooks/useExport'
import { usePermission } from '../../hooks/usePermission'
import PageTitle from '../../components/ui/PageTitle'
import SectionLabel from '../../components/ui/SectionLabel'
import AlertMessage from '../../components/ui/AlertMessage'
import Card from '../../components/ui/Card'
import MebdeToggle from '../../components/conversion/MebdeToggle'
import YearlyKpiSection from '../../components/conversion/YearlyKpiSection'
import YearlyTrendSection from '../../components/conversion/YearlyTrendSection'
import YearlySummaryTable from '../../components/conversion/YearlySummaryTable'
import YearlyBreakdownSection from '../../components/conversion/YearlyBreakdownSection'

const RaporIcon = (
  <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
    <path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4" />
    <polyline points="7 10 12 15 17 10" />
    <line x1="12" y1="15" x2="12" y2="3" />
  </svg>
)

export default function ConversionYearly() {
  // Rapor daima içinde bulunulan yılı bir öncekiyle kıyaslar; yıl seçimi yok.
  // Hangi yılların görüldüğü başlıkta yazar, kullanıcının geçiş yapması gerekmez.
  const yil = new Date().getFullYear()

  const [mebdeDahil, setMebdeDahil] = useState(false)

  const [kiyas, setKiyas]     = useState(null)
  const [loading, setLoading] = useState(true)
  const [error, setError]     = useState('')

  const abort = useRef(null)

  const { hasPermission } = usePermission()
  const canExport = hasPermission('Conversion.Report.Export')

  const { trigger: raporIndir, loading: raporLoading, error: raporError } = useExport(
    () => exportConversionYearly(yil, mebdeDahil),
  )

  useEffect(() => {
    abort.current?.abort()
    const controller = new AbortController()
    abort.current = controller

    setLoading(true)
    setError('')

    conversionApi
      .getConversionComparison(yil, mebdeDahil, controller.signal)
      .then(res => {
        if (controller.signal.aborted) return
        setKiyas(res.data)
        setLoading(false)
      })
      .catch(err => {
        if (controller.signal.aborted || err.code === 'ERR_CANCELED') return
        setError(err.response?.data?.message || 'Senelik veriler yüklenemedi.')
        setKiyas(null)
        setLoading(false)
      })

    return () => controller.abort()
  }, [yil, mebdeDahil])

  // Kapanmış ay yoksa gösterilecek bir dönem de yok; sayfa sebebini söyleyip durur.
  const kapsamYok = !loading && kiyas?.kapsananAy === 0

  const actions = (
    <div className="flex flex-wrap items-center gap-2">
      <MebdeToggle value={mebdeDahil} onChange={setMebdeDahil} />
      {canExport && !kapsamYok && (
        <button
          type="button"
          onClick={raporIndir}
          disabled={raporLoading || loading}
          className="flex items-center gap-1.5 px-3 py-1.5 text-xs font-semibold
            text-emerald-600 dark:text-emerald-400
            border border-emerald-200 dark:border-emerald-500/30
            rounded-lg hover:bg-emerald-50 dark:hover:bg-emerald-500/10
            transition-colors disabled:opacity-50 disabled:cursor-not-allowed"
        >
          {raporLoading ? (
            <svg className="animate-spin" width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
              <path d="M21 12a9 9 0 1 1-6.219-8.56" />
            </svg>
          ) : RaporIcon}
          {raporLoading ? 'Hazırlanıyor...' : 'Senelik Rapor'}
        </button>
      )}
    </div>
  )

  return (
    <div className="space-y-6">

      <PageTitle
        title="Poliçeleştirme — Senelik Bakış"
        subtitle={kiyas ? `${kiyas.yil} / ${kiyas.oncekiYil} karşılaştırması` : undefined}
        action={actions}
      />

      {error && <AlertMessage type="error" message={error} />}
      {raporError && <AlertMessage type="error" message={raporError} />}

      {kapsamYok ? (
        <Card>
          <p className="py-12 text-center text-sm text-slate-400 dark:text-slate-500">
            {kiyas.uyari}
          </p>
        </Card>
      ) : (
        <>
          {kiyas?.uyari && <AlertMessage type="warning" message={kiyas.uyari} />}

          <div>
            <SectionLabel>Özet Göstergeler</SectionLabel>
            <YearlyKpiSection data={kiyas} loading={loading} />
          </div>

          <div>
            <SectionLabel>Aylık Seyir</SectionLabel>
            <YearlyTrendSection data={kiyas} loading={loading} />
          </div>

          <div>
            <SectionLabel>Aylık Tablo</SectionLabel>
            <YearlySummaryTable data={kiyas} loading={loading} />
          </div>

          <div>
            <SectionLabel>Kırılımlar</SectionLabel>
            <YearlyBreakdownSection yil={yil} mebdeDahil={mebdeDahil} />
          </div>
        </>
      )}

    </div>
  )
}
