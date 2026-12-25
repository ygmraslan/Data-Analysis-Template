import { useEffect } from 'react'
import Slicer from './Slicer'

const GROUP_ORDER = ['Poliçe', 'Araç', 'Sigortalı', 'Hasar']

/**
 * Bütün filtreler, gruplu (Poliçe / Araç / Sigortalı / Hasar). Seçimler sayfadaki
 * taslağa yazılır; üst şeritteki dilimleyicilerle aynı durumdur.
 */
export default function FilterPanel({ open, onClose, filters, draft, setFilter, loadValues, onApply, canApply }) {
  useEffect(() => {
    if (!open) return
    document.body.style.overflow = 'hidden'
    const esc = (e) => e.key === 'Escape' && onClose()
    window.addEventListener('keydown', esc)
    return () => { document.body.style.overflow = ''; window.removeEventListener('keydown', esc) }
  }, [open, onClose])

  if (!open) return null

  const groups = GROUP_ORDER
    .map(name => ({ name, items: filters.filter(f => (f.filterGroup ?? 'Diğer') === name) }))
    .concat([{ name: 'Diğer', items: filters.filter(f => !GROUP_ORDER.includes(f.filterGroup)) }])
    .filter(g => g.items.length > 0)

  const activeCount = Object.values(draft).filter(f => f.values.length > 0).length

  return (
    <div className="fixed inset-0 z-50 flex items-start justify-center p-4 pt-16">
      <div className="absolute inset-0 bg-black/40 dark:bg-black/60 backdrop-blur-sm" onClick={onClose} />
      <div className="relative w-full max-w-4xl max-h-[85vh] flex flex-col bg-white dark:bg-[#002147] rounded-2xl shadow-2xl border border-slate-200 dark:border-white/8">
        <div className="flex items-center justify-between px-5 py-4 border-b border-slate-100 dark:border-white/10">
          <div>
            <h3 className="text-base font-bold text-slate-800 dark:text-white">Filtreler</h3>
            <p className="text-xs text-slate-400">{activeCount > 0 ? `${activeCount} filtre seçili` : 'Seçim yoksa tüm değerler dahildir.'}</p>
          </div>
          <button type="button" onClick={onClose} className="text-slate-400 hover:text-slate-600 dark:hover:text-slate-200" aria-label="Kapat">
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
              <line x1="18" y1="6" x2="6" y2="18" /><line x1="6" y1="6" x2="18" y2="18" />
            </svg>
          </button>
        </div>

        <div className="flex-1 overflow-y-auto p-5 space-y-5">
          {groups.map(g => (
            <div key={g.name}>
              <p className="text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider mb-2">{g.name}</p>
              <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3">
                {g.items.map(f => (
                  <Slicer key={f.column} filter={f} value={draft[f.column]} compact
                    onChange={v => setFilter(f.column, v)} loadValues={loadValues} />
                ))}
              </div>
            </div>
          ))}
        </div>

        <div className="flex items-center justify-end gap-2 px-5 py-4 border-t border-slate-100 dark:border-white/10">
          <button type="button" onClick={onClose}
            className="px-4 py-2 rounded-lg text-sm font-medium text-slate-600 dark:text-slate-300 hover:bg-slate-100 dark:hover:bg-white/8">
            Kapat
          </button>
          <button type="button" disabled={!canApply} onClick={() => { onApply(); onClose() }}
            className="px-4 py-2 rounded-lg text-sm font-semibold bg-slate-900 dark:bg-emerald-500 hover:bg-slate-700 dark:hover:bg-emerald-400 text-white disabled:opacity-40 disabled:cursor-not-allowed">
            Uygula
          </button>
        </div>
      </div>
    </div>
  )
}
