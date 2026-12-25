import { useState } from 'react'
import ViewModal, { btnGhost, btnPrimary } from './ViewModal'
import { summarizeView, suggestViewName } from './viewSummary'

/**
 * "Görünüm olarak kaydet" penceresi: ad ve neyin kaydedileceğinin özeti.
 * Kaydedilen, ekranda uygulanmış hâldir; uygulanmamış değişiklik varsa söylenir.
 * Yalnızca açıkken çizilir (önerilen ad her açılışta yeniden hesaplanır).
 */
export default function SaveViewModal({ state, definition, pendingChanges, busy, onSave, onClose }) {
  const [name, setName] = useState(() => suggestViewName(state, definition))
  const [error, setError] = useState('')

  const { lines } = summarizeView(state, definition)
  const trimmed = name.trim()

  const submit = async () => {
    if (!trimmed || busy) return
    const { error: err } = await onSave(trimmed)
    if (err) setError(err)
    else onClose()
  }

  return (
    <ViewModal open onClose={onClose}
      title="Görünüm olarak kaydet"
      subtitle="Bu seçime daha sonra tek tıkla dönebilirsiniz. Görünümler yalnızca size görünür."
      footer={<>
        <button type="button" onClick={onClose} className={btnGhost}>Vazgeç</button>
        <button type="button" onClick={submit} disabled={!trimmed || busy} className={btnPrimary}>
          {busy ? 'Kaydediliyor…' : 'Kaydet'}
        </button>
      </>}>
      <label className="block text-xs font-semibold text-slate-600 dark:text-slate-300 mb-1.5" htmlFor="view-name">Ad</label>
      {/* Önerilen ad seçili gelir; yazmaya başlayınca yerine geçer. */}
      <input id="view-name" autoFocus onFocus={e => e.target.select()} value={name} maxLength={100}
        onChange={e => { setName(e.target.value); setError('') }}
        onKeyDown={e => e.key === 'Enter' && submit()}
        className={`w-full px-3 py-2 text-sm rounded-lg border bg-white dark:bg-white/5 text-slate-800 dark:text-slate-100 outline-none ${
          error ? 'border-red-400' : 'border-slate-300 dark:border-white/15 focus:border-emerald-400'}`} />
      {error && <p className="mt-1.5 text-xs text-red-600 dark:text-red-400">{error}</p>}

      <p className="mt-5 mb-2 text-xs font-semibold text-slate-600 dark:text-slate-300">Kaydedilecek</p>
      <dl className="rounded-lg border border-slate-200 dark:border-white/10 divide-y divide-slate-100 dark:divide-white/5 text-xs">
        {lines.map(l => (
          <div key={l.label} className="flex gap-3 px-3 py-2">
            <dt className={`w-40 flex-shrink-0 font-medium ${l.exclude ? 'text-red-600 dark:text-red-400' : 'text-slate-500 dark:text-slate-400'}`}>{l.label}</dt>
            <dd className="text-slate-700 dark:text-slate-200 break-words min-w-0">{l.value}</dd>
          </div>
        ))}
      </dl>

      {pendingChanges && (
        <p className="mt-3 text-xs text-amber-600 dark:text-amber-400">
          Üstteki filtrelerde henüz uygulanmamış değişiklikler var; onlar kaydedilmez. Dahil etmek için önce Uygula'ya basın.
        </p>
      )}
    </ViewModal>
  )
}
