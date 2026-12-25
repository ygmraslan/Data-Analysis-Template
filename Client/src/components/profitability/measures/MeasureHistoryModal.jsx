import { useEffect, useState } from 'react'
import { HiReply } from 'react-icons/hi'
import { getMeasureHistory, revertMeasure } from '../../../api/profitabilityApi'
import ViewModal, { btnGhost, btnSmallSecondary } from '../ViewModal'
import { formatDateTime } from '../format'
import NoteConfirmModal from './NoteConfirmModal'
import { FORMAT_LABEL, STATE, calcText, errorText, thresholdText } from './measureUi'

/**
 * Bir ölçünün bütün sürümleri, yeniden eskiye: formül, biçim, not, kim ve ne zaman.
 * Önceki bir yayın sürümüne dönülebilir; geri alma o sürümün kopyasını yeni
 * numarayla yayınlar, geçmiş silinmez.
 */
export default function MeasureHistoryModal({ measure, onClose, onDone }) {
  const [versions, setVersions] = useState(null)
  const [error, setError] = useState('')
  const [target, setTarget] = useState(null)
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    const controller = new AbortController()
    getMeasureHistory(measure.measureId, controller.signal)
      .then(res => setVersions(res.data.value.versions))
      .catch(err => { if (!controller.signal.aborted) setError(errorText(err, 'Geçmiş yüklenemedi.')) })
    return () => controller.abort()
  }, [measure.measureId])

  const hasDraft = versions?.some(v => v.state === 'Draft')

  const revert = async (note) => {
    setBusy(true)
    try {
      await revertMeasure(measure.measureId, target.versionNo, note)
      onDone(`"${measure.name}" v${target.versionNo} sürümüne geri alındı. Rapor artık bu formülle hesaplanıyor.`)
      return { error: null }
    } catch (err) {
      return { error: errorText(err, 'Geri alınamadı.') }
    } finally {
      setBusy(false)
    }
  }

  return (
    <>
      <ViewModal open width="max-w-3xl" onClose={target ? () => {} : onClose}
        title={`Sürüm geçmişi: ${measure.name}`}
        subtitle={`${measure.code} · ${versions ? `${versions.length} sürüm` : '…'}`}
        footer={<button type="button" onClick={onClose} className={btnGhost}>Kapat</button>}>
        {error && <p className="text-sm text-red-600">{error}</p>}
        {!versions && !error && <p className="py-8 text-center text-sm text-slate-400">Yükleniyor…</p>}
        {hasDraft && (
          <p className="mb-3 text-xs text-amber-700 dark:text-amber-300">
            Bu ölçünün yayınlanmamış bir taslağı var. Eski sürüme dönmeden önce taslağı yayınlayın ya da atın.
          </p>
        )}
        {versions && (
          <ol className="relative border-l-2 border-slate-200 dark:border-white/10 ml-2 space-y-4">
            {versions.map(v => {
              const state = STATE[v.state] ?? STATE.Previous
              return (
                <li key={v.versionNo} className="ml-5">
                  <span className={`absolute -left-[7px] mt-1.5 w-3 h-3 rounded-full border-2 border-white dark:border-[#002147] ${
                    v.state === 'Current' ? 'bg-emerald-500' : v.state === 'Draft' ? 'bg-amber-500' : 'bg-slate-300 dark:bg-slate-600'}`} />
                  <div className="rounded-lg border border-slate-200 dark:border-white/10 p-3">
                    <div className="flex flex-wrap items-center gap-2">
                      <span className="text-sm font-bold text-slate-800 dark:text-white">v{v.versionNo}</span>
                      <span className={`px-1.5 py-0.5 rounded text-[10px] font-semibold uppercase tracking-wide ${state.className}`}>{state.label}</span>
                      <span className="text-sm text-slate-700 dark:text-slate-200">{v.name}</span>
                      {v.state === 'Previous' && (
                        <button type="button" onClick={() => setTarget(v)} disabled={hasDraft}
                          title={hasDraft ? 'Önce taslağı yayınlayın ya da atın.' : undefined}
                          className={`${btnSmallSecondary} ml-auto`}>
                          <HiReply className="w-3.5 h-3.5" /> Bu sürüme dön
                        </button>
                      )}
                    </div>
                    <p className="mt-1.5 text-sm text-slate-700 dark:text-slate-200">{calcText(v)}</p>
                    <p className="mt-1 text-[11px] text-slate-500 dark:text-slate-400">
                      {FORMAT_LABEL[v.format] ?? v.format} · {v.decimals} ondalık
                      {v.colorRule?.dangerAbove !== undefined && ` · kırmızı eşik ${thresholdText(v.colorRule.dangerAbove, v.format)}${v.format === 'Percent' ? '%' : ''}`}
                    </p>
                    {v.changeNote && (
                      <p className="mt-1.5 text-xs text-slate-700 dark:text-slate-200">
                        <span className="font-semibold">Not:</span> {v.changeNote}
                      </p>
                    )}
                    <p className="mt-1.5 text-[11px] text-slate-400">
                      Oluşturan: {v.createdByName ?? 'sistem'} · {formatDateTime(v.createdDate)}
                      {v.publishedDate && ` · Yayınlayan: ${v.publishedByName ?? 'sistem'} · ${formatDateTime(v.publishedDate)}`}
                    </p>
                  </div>
                </li>
              )
            })}
          </ol>
        )}
      </ViewModal>

      {target && (
        <NoteConfirmModal
          title={`v${target.versionNo} sürümüne dönülsün mü?`}
          description="Bu sürümün kopyası yeni bir sürüm olarak yayınlanır; bütün kullanıcıların raporu hemen değişir. Geçmiş silinmez."
          warning={measure.usedBy?.length ? `Bu ölçüyü kullanan ölçüler de değişecek: ${measure.usedBy.join(', ')}.` : null}
          noteLabel="Neden geri alınıyor?"
          notePlaceholder="ör. Yeni formül aktüer onayından geçmedi"
          confirmText="Bu sürüme dön"
          busy={busy}
          onClose={() => setTarget(null)}
          onConfirm={revert} />
      )}
    </>
  )
}
