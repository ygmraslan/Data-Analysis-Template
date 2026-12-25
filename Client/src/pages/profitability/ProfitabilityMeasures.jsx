import { useCallback, useEffect, useState } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import { HiAdjustments, HiPlus } from 'react-icons/hi'
import { getMeasures } from '../../api/profitabilityApi'
import { usePermission } from '../../hooks/usePermission'
import PageTitle from '../../components/ui/PageTitle'
import Card from '../../components/ui/Card'
import AlertMessage from '../../components/ui/AlertMessage'
import { btnSmallPrimary, btnSmallSecondary } from '../../components/profitability/ViewModal'
import MeasureHistoryModal from '../../components/profitability/measures/MeasureHistoryModal'
import ReportColumnsModal from '../../components/profitability/measures/ReportColumnsModal'
import { calcText, errorText } from '../../components/profitability/measures/measureUi'

const pill = 'inline-flex px-2 py-0.5 rounded-md text-xs font-semibold whitespace-nowrap'

function Status({ m }) {
  if (m.draftVersionNo) return <span className={`${pill} bg-amber-100 text-amber-800 dark:bg-amber-500/20 dark:text-amber-200`}>Taslak var</span>
  if (m.publishedVersionNo) return <span className={`${pill} bg-emerald-100 text-emerald-700 dark:bg-emerald-500/20 dark:text-emerald-200`}>Yayında</span>
  return <span className={`${pill} bg-slate-100 text-slate-600 dark:bg-white/10 dark:text-slate-300`}>Yayınlanmadı</span>
}


/**
 * Karlılık ölçüleri listesi. Düzenleme ve yeni ölçü ayrı sayfada
 * (/profitability/measures/:id, /profitability/measures/new).
 */
export default function ProfitabilityMeasures() {
  const { hasPermission } = usePermission()
  const canEdit = hasPermission('Profitability.Measure.Edit')
  const navigate = useNavigate()
  const location = useLocation()

  const [measures, setMeasures] = useState(null)
  const [error, setError] = useState('')
  const [message, setMessage] = useState(location.state?.message ?? '')
  const [history, setHistory] = useState(null)
  const [columnsOpen, setColumnsOpen] = useState(false)

  // Düzenleme sayfasından gelen mesaj bir kez gösterilsin; sayfa yenilenince tekrar çıkmasın.
  useEffect(() => {
    if (location.state?.message) navigate(location.pathname, { replace: true, state: null })
  }, [location.state, location.pathname, navigate])

  const load = useCallback((signal) =>
    getMeasures(signal)
      .then(res => { setMeasures(res.data.value); setError('') })
      .catch(err => { if (!signal?.aborted) setError(errorText(err, 'Ölçüler yüklenemedi.')) }), [])

  useEffect(() => {
    if (!canEdit) return
    const controller = new AbortController()
    load(controller.signal)
    return () => controller.abort()
  }, [canEdit, load])

  const done = (text) => {
    setMessage(text)
    setHistory(null)
    setColumnsOpen(false)
    load()
  }

  if (!canEdit) {
    return (
      <div className="space-y-6">
        <PageTitle title="Karlılık ölçüleri" />
        <AlertMessage type="warning" message="Ölçüleri düzenleme yetkiniz yok." />
      </div>
    )
  }

  return (
    <div className="space-y-5">
      <PageTitle
        title="Karlılık ölçüleri"
        subtitle="Karlılık Raporu'ndaki sütunların nasıl hesaplandığı."
        action={
          <div className="flex flex-wrap gap-2">
            <button type="button" onClick={() => setColumnsOpen(true)} disabled={!measures} className={btnSmallSecondary}>
              <HiAdjustments className="w-3.5 h-3.5" /> Rapor sütunları
            </button>
            <button type="button" onClick={() => navigate('/profitability/measures/new')} disabled={!measures} className={btnSmallPrimary}>
              <HiPlus className="w-3.5 h-3.5" /> Yeni ölçü
            </button>
          </div>
        } />

      {error && <AlertMessage type="error" message={error} />}
      {message && <AlertMessage type="success" message={message} />}

      <Card padded={false}>
        {!measures && !error ? (
          <p className="py-12 text-center text-sm text-slate-400">Yükleniyor…</p>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-sm">
              <thead>
                <tr className="border-b border-slate-200 dark:border-white/10 text-left text-xs text-slate-500 dark:text-slate-400">
                  <th className="px-5 py-3 font-semibold">Ölçü</th>
                  <th className="px-3 py-3 font-semibold">Hesap</th>
                  <th className="px-3 py-3 font-semibold">Durum</th>
                  <th className="px-3 py-3 font-semibold">Raporda</th>
                  <th className="px-5 py-3" />
                </tr>
              </thead>
              <tbody>
                {measures?.map(m => (
                  <tr key={m.measureId} className="border-b last:border-b-0 border-slate-100 dark:border-white/5 hover:bg-slate-50/60 dark:hover:bg-white/5">
                    <td className="px-5 py-3 font-semibold text-slate-800 dark:text-white whitespace-nowrap">{m.name}</td>
                    <td className={`px-3 py-3 ${m.kind === 'Temel' ? 'text-slate-400' : 'text-slate-600 dark:text-slate-300'}`}>{calcText(m)}</td>
                    <td className="px-3 py-3"><Status m={m} /></td>
                    <td className="px-3 py-3 text-slate-500 dark:text-slate-400 whitespace-nowrap">
                      {m.inReport ? `${m.sortOrder}. sütun${m.isVisibleByDefault ? '' : ' (gizli)'}` : '—'}
                    </td>
                    <td className="px-5 py-3">
                      <div className="flex justify-end gap-1.5">
                        <button type="button" onClick={() => navigate(`/profitability/measures/${m.measureId}`)} className={btnSmallPrimary}>
                          Düzenle
                        </button>
                        <button type="button" onClick={() => { setMessage(''); setHistory(m) }} className={btnSmallSecondary}>
                          Geçmiş
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </Card>

      {history && <MeasureHistoryModal measure={history} onClose={() => setHistory(null)} onDone={done} />}
      {columnsOpen && measures && (
        <ReportColumnsModal measures={measures} onClose={() => setColumnsOpen(false)} onDone={done} />
      )}
    </div>
  )
}
