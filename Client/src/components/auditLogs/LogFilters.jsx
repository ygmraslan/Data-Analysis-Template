import { useEffect, useId, useState } from 'react'
import DateField from '../ui/DateField'
import Toggle from '../ui/Toggle'
import { RANGES, daysAgo, isoDay } from './logDefs'

const LABEL = 'block text-xs font-semibold text-slate-500 dark:text-slate-400 mb-1'
const field = (on) => `block w-full h-9 rounded-lg border px-2.5 text-[13px] bg-white dark:bg-[#0d1f3c] dark:[color-scheme:dark] text-slate-700 dark:text-slate-200 placeholder-slate-400 focus:outline-none focus:border-emerald-500 ${on
  ? 'border-emerald-500' : 'border-slate-200 dark:border-white/10'}`

/** Yazarken her harfte sorgu gitmesin diye kısa bir bekleme. */
function TextFilter({ label, value, placeholder, onChange }) {
  const [text, setText] = useState(value)
  const [applied, setApplied] = useState(value)
  // Temizle ya da "Bu kişinin işlemleri" değeri dışarıdan değiştirir.
  if (applied !== value) { setApplied(value); setText(value) }

  useEffect(() => {
    if (text === value) return
    const t = setTimeout(() => onChange(text), 350)
    return () => clearTimeout(t)
  }, [text, value, onChange])

  return (
    <label className="block min-w-0">
      <span className={LABEL}>{label}</span>
      <input type="search" value={text} placeholder={placeholder} autoComplete="off" onChange={e => setText(e.target.value)} className={field(!!text)} />
    </label>
  )
}

function SelectFilter({ label, value, options, onChange }) {
  return (
    <label className="block min-w-0">
      <span className={LABEL}>{label}</span>
      <select value={value} onChange={e => onChange(e.target.value)} className={field(!!value)}>
        <option value="">Tümü</option>
        {options.map(([v, l]) => <option key={v} value={v}>{l}</option>)}
      </select>
    </label>
  )
}

export default function LogFilters({ tab, isAudit, filter, modules, dirty, setSearch, setIp, onChange, onClear }) {
  const id = useId()
  const today = isoDay(new Date())
  const setRange = (range) => onChange(range === 'custom'
    // Tarih seçimi görünen aralıktan başlar.
    ? { range, from: isoDay(daysAgo(filter.range === 'custom' ? 6 : Number(filter.range) - 1)), to: today }
    : { range, from: null, to: null })

  return (
    <div className="p-4 space-y-3">
      <div className={`grid grid-cols-2 gap-3 items-end ${isAudit
        ? 'md:grid-cols-4 xl:grid-cols-[auto_repeat(4,minmax(0,1fr))_auto]'
        : 'md:grid-cols-3 xl:grid-cols-[auto_repeat(3,minmax(0,1fr))_auto]'}`}>
        <div className={`col-span-2 ${isAudit ? 'md:col-span-3' : 'md:col-span-2'} xl:col-span-1`} role="group" aria-labelledby={id}>
          <span id={id} className={LABEL}>Tarih</span>
          <div className="h-9 flex items-center"><Toggle value={filter.range} options={RANGES} onChange={setRange} /></div>
        </div>
        {/* Dar ekranda tarihin yanında, genişte satırın sonunda durur; seçim yokken yer kaplamaz ama sıra bozulmaz. */}
        <div className={`${dirty ? '' : 'hidden md:block md:invisible'} col-span-2 md:col-span-1 xl:order-last md:justify-self-end`}>
          <button type="button" onClick={onClear} className="h-9 text-xs font-semibold text-emerald-700 dark:text-emerald-400 hover:underline whitespace-nowrap">
            Temizle
          </button>
        </div>
        <TextFilter label="Kişi" value={filter.search} placeholder="Ad veya e-posta" onChange={setSearch} />
        {isAudit && (
          <SelectFilter label="Ekran" value={filter.module} options={modules.map(m => [m, m])} onChange={module => onChange({ module })} />
        )}
        <SelectFilter label="Sonuç" value={filter.result} options={Object.entries(tab.results).map(([k, r]) => [k, r.label])}
          onChange={result => onChange({ result })} />
        <TextFilter label="IP adresi" value={filter.ip} placeholder="Baştan yazın" onChange={setIp} />
      </div>
      {filter.range === 'custom' && (
        <div className="flex flex-wrap gap-3">
          <div className="w-44"><span className={LABEL}>Başlangıç</span>
            <DateField value={filter.from} max={filter.to ?? today} onChange={from => onChange({ from })} /></div>
          <div className="w-44"><span className={LABEL}>Bitiş</span>
            <DateField value={filter.to} min={filter.from} max={today} onChange={to => onChange({ to })} /></div>
        </div>
      )}
    </div>
  )
}
