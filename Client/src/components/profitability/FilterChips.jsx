import { HiX } from 'react-icons/hi'
import { labelOf } from './format'

// Seçili filtrelerin özeti; zorunlu filtre (ürün grubu) silinemez, değiştirilir. Filtrenin format'ı
// verilirse değerler onunla yazılır (ör. taksit 1 → Peşin).
export default function FilterChips({ filters, draft, setFilter, onClear }) {
  const items = filters.filter(f => draft[f.column]?.values.length > 0 && !f.isRequired)
  if (items.length === 0) return null

  return (
    <div className="flex flex-wrap items-center gap-1.5">
      {items.map(f => {
        const v = draft[f.column]
        const format = f.format ?? labelOf
        const text = v.values.length <= 2 ? v.values.map(format).join(', ') : `${v.values.length} değer`
        return (
          <span key={f.column}
            title={v.values.map(format).join(', ')}
            className={`inline-flex items-center gap-1 pl-2 pr-1 py-0.5 rounded-full text-[11px] border ${
              v.exclude
                ? 'bg-rose-50 dark:bg-rose-500/10 border-rose-200 dark:border-rose-500/30 text-rose-700 dark:text-rose-300'
                : 'bg-slate-50 dark:bg-white/5 border-slate-200 dark:border-white/10 text-slate-600 dark:text-slate-300'
            }`}>
            <span className="font-semibold">{f.displayName}{v.exclude ? ' ≠' : ':'}</span>
            <span className="max-w-[220px] truncate">{text}</span>
            <button type="button" onClick={() => setFilter(f.column, null)} aria-label={`${f.displayName} filtresini kaldır`}
              className="p-0.5 rounded-full hover:bg-black/5 dark:hover:bg-white/10">
              <HiX className="w-3 h-3" />
            </button>
          </span>
        )
      })}
      <button type="button" onClick={onClear}
        className="text-[11px] font-medium text-slate-500 hover:text-slate-800 dark:hover:text-white ml-1">
        Temizle
      </button>
    </div>
  )
}
