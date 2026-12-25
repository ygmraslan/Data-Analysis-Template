import { useState } from 'react'
import { HiEye, HiPencil, HiTrash } from 'react-icons/hi'
import ConfirmModal from '../ui/ConfirmModal'
import ViewModal, { btnGhost, btnSmallDanger, btnSmallPrimary, btnSmallSecondary } from './ViewModal'
import { summarizeView } from './viewSummary'
import { formatDateTime } from './format'

function Row({ view, definition, active, busy, error, onOpen, onRename, onAskDelete }) {
  const [renaming, setRenaming] = useState(false)
  const [name, setName] = useState(view.name)
  const [renameError, setRenameError] = useState('')
  const { short } = summarizeView(view.state, definition)

  const cancelRename = () => { setRenaming(false); setName(view.name); setRenameError('') }

  const rename = async () => {
    const trimmed = name.trim()
    if (!trimmed || trimmed === view.name) { cancelRename(); return }
    const { error: err } = await onRename(view, trimmed)
    if (err) setRenameError(err)
    else { setRenaming(false); setRenameError('') }
  }

  return (
    <li className={`px-5 py-3.5 ${active ? 'bg-sky-50/70 dark:bg-sky-500/10' : ''}`}>
      {renaming ? (
        <div className="flex items-center gap-2">
          <input autoFocus value={name} maxLength={100} aria-label="Görünüm adı"
            onChange={e => { setName(e.target.value); setRenameError('') }}
            onKeyDown={e => {
              if (e.key === 'Enter') rename()
              if (e.key === 'Escape') { e.stopPropagation(); cancelRename() }
            }}
            className="flex-1 min-w-0 px-3 py-1.5 text-sm rounded-lg border border-slate-300 dark:border-white/20 bg-white dark:bg-white/5 text-slate-800 dark:text-slate-100 outline-none focus:border-emerald-400" />
          <button type="button" onClick={rename} disabled={busy || !name.trim()} className={btnSmallPrimary}>Kaydet</button>
          <button type="button" onClick={cancelRename} className={btnSmallSecondary}>Vazgeç</button>
        </div>
      ) : (
        <div className="flex flex-wrap items-center gap-x-4 gap-y-2">
          <div className="flex-1 min-w-[12rem]">
            <p className="text-sm font-semibold text-slate-800 dark:text-white truncate">
              {view.name}
              {active && (
                <span className="ml-2 px-1.5 py-0.5 rounded text-[10px] font-semibold uppercase tracking-wide bg-sky-100 text-sky-700 dark:bg-sky-500/20 dark:text-sky-200">
                  Açık
                </span>
              )}
            </p>
            <p className="text-xs text-slate-500 dark:text-slate-400 truncate" title={short}>{short}</p>
            <p className="text-[11px] text-slate-400 dark:text-slate-500">
              {view.updatedDate ? `Güncellendi ${formatDateTime(view.updatedDate)}` : `Kaydedildi ${formatDateTime(view.createdDate)}`}
            </p>
          </div>

          <div className="flex items-center gap-1.5">
            <button type="button" onClick={() => onOpen(view)} className={btnSmallPrimary}>
              <HiEye className="w-3.5 h-3.5" /> Aç
            </button>
            <button type="button" onClick={() => setRenaming(true)} disabled={busy} className={btnSmallSecondary}>
              <HiPencil className="w-3.5 h-3.5" /> Adını değiştir
            </button>
            <button type="button" onClick={() => onAskDelete(view)} disabled={busy} className={btnSmallDanger}>
              <HiTrash className="w-3.5 h-3.5" /> Sil
            </button>
          </div>
        </div>
      )}
      {(renameError || error) && <p className="mt-1.5 text-xs text-red-600 dark:text-red-400">{renameError || error}</p>}
    </li>
  )
}

/**
 * Görünümlerin yönetimi: aç, adını değiştir, sil. Silme onay penceresiyle yapılır;
 * onay penceresi açıkken Esc yalnız onu kapatır.
 */
export default function ManageViewsModal({ open, views, activeId, definition, busy, onOpen, onRename, onDelete, onClose }) {
  const [toDelete, setToDelete] = useState(null)
  const [errors, setErrors] = useState({})

  const confirmDelete = async () => {
    const view = toDelete
    const { error } = await onDelete(view)
    setErrors(e => ({ ...e, [view.id]: error ?? '' }))
    setToDelete(null)
  }

  return (
    <>
      <ViewModal open={open} width="max-w-3xl"
        onClose={() => { if (!toDelete) onClose() }}
        title="Görünümlerim"
        subtitle={`${views.length} kayıtlı görünüm · yalnızca size görünür`}
        footer={<button type="button" onClick={onClose} className={btnGhost}>Kapat</button>}>
        {views.length === 0 ? (
          <p className="py-6 text-center text-sm text-slate-400">Henüz kayıtlı görünüm yok.</p>
        ) : (
          <ul className="-mx-5 -my-4 divide-y divide-slate-100 dark:divide-white/8">
            {views.map(v => (
              <Row key={v.id} view={v} definition={definition} active={v.id === activeId} busy={busy}
                error={errors[v.id]}
                onOpen={view => { onOpen(view); onClose() }}
                onRename={onRename}
                onAskDelete={setToDelete} />
            ))}
          </ul>
        )}
      </ViewModal>

      {/* Yalnız gerektiğinde çizilir: kapanırken sayfa kaydırmasını açan etkisi,
          arkadaki Görünümlerim penceresinin kilidini bozmasın. */}
      {open && toDelete && (
        <ConfirmModal
          isOpen
          variant="danger"
          title="Görünümü sil"
          description={`"${toDelete.name}" görünümü silinsin mi? Bu işlem geri alınamaz; rapor verisi etkilenmez.`}
          confirmText="Sil"
          cancelText="Vazgeç"
          loading={busy}
          onCancel={() => setToDelete(null)}
          onConfirm={confirmDelete} />
      )}
    </>
  )
}
