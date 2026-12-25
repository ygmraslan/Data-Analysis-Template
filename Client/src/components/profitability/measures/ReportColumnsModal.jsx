import { useState } from 'react'
import { HiArrowDown, HiArrowUp, HiLockClosed, HiX } from 'react-icons/hi'
import { setReportColumns } from '../../../api/profitabilityApi'
import ConfirmModal from '../../ui/ConfirmModal'
import { SingleDropdown } from '../../customSegment/Dropdown'
import ViewModal, { btnGhost, btnPrimary } from '../ViewModal'
import { errorText } from './measureUi'

const iconBtn = 'p-1.5 rounded-md border border-slate-300 dark:border-white/20 text-slate-600 dark:text-slate-200 hover:bg-slate-50 dark:hover:bg-white/10 disabled:opacity-30 disabled:cursor-not-allowed'

/**
 * Raporun sütunları: sıra, varsayılan görünürlük, ekleme/çıkarma. Kullanıcılar
 * kendi ekranında sütunları yine açıp kapatabilir; bu, herkesin varsayılanıdır.
 */
export default function ReportColumnsModal({ measures, onClose, onDone }) {
  const [rows, setRows] = useState(() => measures
    .filter(m => m.inReport)
    .sort((a, b) => a.sortOrder - b.sortOrder)
    .map(m => ({ id: m.measureId, name: m.name, locked: m.isLocked, visible: m.isVisibleByDefault })))
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [confirm, setConfirm] = useState(false)
  const [dirty, setDirty] = useState(false)

  const update = (next) => { setRows(next); setDirty(true); setError('') }
  const move = (i, d) => {
    const next = [...rows]
    ;[next[i], next[i + d]] = [next[i + d], next[i]]
    update(next)
  }

  const addable = measures
    .filter(m => m.publishedVersionNo && !rows.some(r => r.id === m.measureId))
    .map(m => ({ value: m.measureId, label: m.name }))

  const add = (id) => {
    const m = measures.find(x => x.measureId === id)
    update([...rows, { id, name: m.name, locked: m.isLocked, visible: true }])
  }

  const save = async () => {
    setBusy(true)
    try {
      await setReportColumns(rows.map(r => ({ measureId: r.id, isVisibleByDefault: r.visible })))
      onDone('Rapor sütunları kaydedildi. Kullanıcılar raporu yeniden açtığında yeni düzeni görür.')
    } catch (err) {
      setError(errorText(err, 'Sütunlar kaydedilemedi.'))
      setConfirm(false)
    } finally {
      setBusy(false)
    }
  }

  return (
    <>
      <ViewModal open width="max-w-2xl" onClose={confirm ? () => {} : onClose}
        title="Rapor sütunları"
        subtitle="Sıra ve varsayılan görünürlük herkes için geçerlidir; kullanıcılar kendi ekranında sütunları yine açıp kapatabilir."
        footer={<>
          <button type="button" onClick={onClose} className={btnGhost}>Vazgeç</button>
          <button type="button" onClick={() => setConfirm(true)} disabled={!dirty || busy} className={btnPrimary}>Kaydet</button>
        </>}>
        <ul className="divide-y divide-slate-100 dark:divide-white/8 border border-slate-200 dark:border-white/10 rounded-lg">
          {rows.map((r, i) => (
            <li key={r.id} className="flex items-center gap-3 px-3 py-2">
              <span className="w-6 text-right text-xs tabular-nums text-slate-400">{i + 1}.</span>
              <span className="flex-1 min-w-0 truncate text-sm text-slate-800 dark:text-slate-100">
                {r.name}
                {r.locked && (
                  <span title="Kartlarda ve grafikte kullanılıyor; rapordan çıkarılamaz, gizlenebilir."
                    className="inline-flex items-center ml-2 text-slate-400">
                    <HiLockClosed className="w-3.5 h-3.5" />
                  </span>
                )}
              </span>
              <label className="flex items-center gap-1.5 text-xs text-slate-600 dark:text-slate-300 cursor-pointer select-none">
                <input type="checkbox" checked={r.visible} className="accent-emerald-500"
                  onChange={e => update(rows.map(x => (x.id === r.id ? { ...x, visible: e.target.checked } : x)))} />
                Görünür
              </label>
              <button type="button" aria-label="Yukarı taşı" onClick={() => move(i, -1)} disabled={i === 0} className={iconBtn}>
                <HiArrowUp className="w-3.5 h-3.5" />
              </button>
              <button type="button" aria-label="Aşağı taşı" onClick={() => move(i, 1)} disabled={i === rows.length - 1} className={iconBtn}>
                <HiArrowDown className="w-3.5 h-3.5" />
              </button>
              <button type="button" aria-label={`${r.name} sütununu rapordan çıkar`}
                title={r.locked ? 'Kartlarda ve grafikte kullanılıyor; çıkarılamaz.' : 'Rapordan çıkar'}
                onClick={() => update(rows.filter(x => x.id !== r.id))} disabled={r.locked}
                className={`${iconBtn} hover:text-red-600`}>
                <HiX className="w-3.5 h-3.5" />
              </button>
            </li>
          ))}
        </ul>

        {addable.length > 0 && (
          <div className="mt-4 w-72">
            <SingleDropdown label="Sütun ekle" value="" options={addable} placeholder="Yayındaki bir ölçü seçin" onChange={add} />
          </div>
        )}

        {error && <p className="mt-3 text-sm text-red-600 dark:text-red-400">{error}</p>}
      </ViewModal>

      {confirm && (
        <ConfirmModal isOpen variant="primary" title="Sütun düzeni kaydedilsin mi?"
          description="Sütunların sırası ve varsayılan görünürlüğü bütün kullanıcılar için değişir. Rakamlar değişmez."
          confirmText="Kaydet" cancelText="Vazgeç" loading={busy}
          onCancel={() => setConfirm(false)} onConfirm={save} />
      )}
    </>
  )
}
