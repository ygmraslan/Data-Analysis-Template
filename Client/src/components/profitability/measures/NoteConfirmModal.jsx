import { useState } from 'react'
import { HiExclamation } from 'react-icons/hi'
import ViewModal, { btnGhost, btnPrimary } from '../ViewModal'

/**
 * Değişiklik notu isteyen onay penceresi (yayınla, eski sürüme dön). Not zorunlu;
 * işlem hata dönerse pencere açık kalır ve hata altında görünür.
 * Yalnızca açıkken çizilir.
 */
export default function NoteConfirmModal({
  title, description, warning, noteLabel = 'Değişiklik notu', notePlaceholder,
  initialNote = '', confirmText, busy, onConfirm, onClose, children,
}) {
  const [note, setNote] = useState(initialNote)
  const [error, setError] = useState('')
  const valid = note.trim().length >= 5

  const submit = async () => {
    if (!valid || busy) return
    const { error: err } = await onConfirm(note.trim())
    if (err) setError(err)
  }

  return (
    <ViewModal open onClose={busy ? () => {} : onClose} title={title} subtitle={description}
      footer={<>
        <button type="button" onClick={onClose} className={btnGhost}>Vazgeç</button>
        <button type="button" onClick={submit} disabled={!valid || busy} className={btnPrimary}>
          {busy ? 'İşleniyor…' : confirmText}
        </button>
      </>}>
      {warning && (
        <div className="flex gap-2.5 mb-4 p-3 rounded-lg bg-amber-50 dark:bg-amber-500/10 border border-amber-200 dark:border-amber-500/25 text-xs text-amber-800 dark:text-amber-200">
          <HiExclamation className="w-4 h-4 flex-shrink-0 mt-0.5" />
          <span>{warning}</span>
        </div>
      )}

      <label htmlFor="change-note" className="block text-xs font-semibold text-slate-600 dark:text-slate-300 mb-1.5">
        {noteLabel} <span className="text-red-500">*</span>
      </label>
      <textarea id="change-note" autoFocus rows={3} maxLength={500} value={note} placeholder={notePlaceholder}
        onChange={e => { setNote(e.target.value); setError('') }}
        className="w-full px-3 py-2 text-sm rounded-lg border border-slate-300 dark:border-white/15 bg-white dark:bg-white/5 text-slate-800 dark:text-slate-100 outline-none focus:border-emerald-400 resize-y" />
      <p className="mt-1 text-[11px] text-slate-400">
        Neyi neden değiştirdiğinizi yazın; geçmişte herkes bu notu görür. En az 5 karakter.
      </p>

      {children}

      {error && <p className="mt-3 text-xs text-red-600 dark:text-red-400">{error}</p>}
    </ViewModal>
  )
}
