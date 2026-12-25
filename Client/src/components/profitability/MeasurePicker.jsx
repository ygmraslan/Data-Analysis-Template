import { useEffect, useRef, useState } from 'react'
import { HiCheck, HiChevronDown, HiSearch, HiX } from 'react-icons/hi'

/**
 * Aramalı çoklu ölçü seçici: seçilenler kutunun içinde renkli etiket olarak durur
 * (× ile çıkar); açılınca arama ve onay işaretli liste. Liste sırası korunur.
 * options: [{ code, name, color, hint? }]
 */
export default function MeasurePicker({ label, description, options, value, onChange, placeholder = 'Ölçü seçin' }) {
  const [open, setOpen] = useState(false)
  const [search, setSearch] = useState('')
  const ref = useRef(null)
  const inputRef = useRef(null)

  useEffect(() => {
    if (!open) return
    const close = (e) => { if (!ref.current?.contains(e.target)) { setOpen(false); setSearch('') } }
    const esc = (e) => { if (e.key === 'Escape') { e.stopPropagation(); setOpen(false); setSearch('') } }
    document.addEventListener('mousedown', close)
    document.addEventListener('keydown', esc, true)
    inputRef.current?.focus()
    return () => { document.removeEventListener('mousedown', close); document.removeEventListener('keydown', esc, true) }
  }, [open])

  const selected = options.filter(o => value.includes(o.code))
  const term = search.trim().toLocaleLowerCase('tr')
  const visible = term ? options.filter(o => o.name.toLocaleLowerCase('tr').includes(term)) : options

  const toggle = (code) => onChange(value.includes(code)
    ? value.filter(c => c !== code)
    : options.map(o => o.code).filter(c => c === code || value.includes(c)))

  return (
    <div ref={ref}>
      <p className="text-sm font-semibold text-slate-800 dark:text-white">{label}</p>
      {description && <p className="mt-0.5 mb-2 text-[11px] text-slate-400">{description}</p>}

      <div className="relative">
        <div role="button" tabIndex={0} aria-expanded={open} aria-haspopup="listbox"
          onClick={() => setOpen(o => !o)}
          onKeyDown={e => (e.key === 'Enter' || e.key === ' ') && (e.preventDefault(), setOpen(o => !o))}
          className={`min-h-[42px] w-full flex items-center gap-2 pl-2 pr-2.5 py-1.5 rounded-lg border cursor-pointer transition-colors ${open
            ? 'border-emerald-400 ring-2 ring-emerald-100 dark:ring-emerald-500/20 bg-white dark:bg-white/5'
            : 'border-slate-300 dark:border-white/15 bg-white dark:bg-white/5 hover:border-slate-400'}`}>
          <div className="flex-1 flex flex-wrap gap-1.5 min-w-0">
            {selected.length === 0 && <span className="px-1 text-sm text-slate-400">{placeholder}</span>}
            {selected.map(o => (
              <span key={o.code} className="inline-flex items-center gap-1.5 pl-2 pr-1 py-0.5 rounded-md bg-slate-100 dark:bg-white/10 text-xs font-medium text-slate-700 dark:text-slate-100">
                <span className="w-2 h-2 rounded-full" style={{ background: o.color }} />
                {o.name}
                <button type="button" aria-label={`${o.name} kaldır`}
                  onClick={e => { e.stopPropagation(); toggle(o.code) }}
                  className="p-0.5 rounded text-slate-400 hover:text-red-600 hover:bg-red-50 dark:hover:bg-red-500/15">
                  <HiX className="w-3 h-3" />
                </button>
              </span>
            ))}
          </div>
          <HiChevronDown className={`w-4 h-4 flex-shrink-0 text-slate-400 transition-transform ${open ? 'rotate-180' : ''}`} />
        </div>

        {open && (
          <div className="absolute left-0 right-0 top-full mt-1 z-50 rounded-lg border border-slate-200 dark:border-white/15 bg-white dark:bg-[#1a3a5c] shadow-xl overflow-hidden">
            <div className="p-2 border-b border-slate-100 dark:border-white/10">
              <div className="relative">
                <HiSearch className="absolute left-2.5 top-1/2 -translate-y-1/2 w-3.5 h-3.5 text-slate-400" />
                <input ref={inputRef} value={search} onChange={e => setSearch(e.target.value)} placeholder="Ölçü ara…"
                  className="w-full pl-8 pr-2 py-1.5 text-sm rounded-md bg-slate-50 dark:bg-white/5 border border-slate-200 dark:border-white/10 text-slate-700 dark:text-slate-100 placeholder-slate-400 outline-none focus:border-emerald-300" />
              </div>
            </div>
            <ul role="listbox" aria-multiselectable="true" className="max-h-60 overflow-y-auto py-1">
              {visible.map(o => {
                const on = value.includes(o.code)
                return (
                  <li key={o.code} role="option" aria-selected={on}>
                    <button type="button" onClick={() => toggle(o.code)}
                      className={`w-full flex items-center gap-2.5 px-3 py-1.5 text-left text-sm transition-colors ${on
                        ? 'bg-emerald-50 dark:bg-emerald-500/15 text-emerald-800 dark:text-emerald-200'
                        : 'text-slate-700 dark:text-slate-200 hover:bg-slate-50 dark:hover:bg-white/10'}`}>
                      <span className={`w-4 h-4 flex-shrink-0 rounded border flex items-center justify-center ${on ? 'bg-emerald-500 border-emerald-500' : 'border-slate-300 dark:border-slate-500'}`}>
                        {on && <HiCheck className="w-3 h-3 text-white" />}
                      </span>
                      <span className="w-2.5 h-2.5 flex-shrink-0 rounded-full" style={{ background: o.color }} />
                      <span className="flex-1 truncate">{o.name}</span>
                      {o.hint && <span className="text-[11px] text-slate-400">{o.hint}</span>}
                    </button>
                  </li>
                )
              })}
              {visible.length === 0 && <li className="px-3 py-3 text-xs text-slate-400">"{search}" ile eşleşen ölçü yok.</li>}
            </ul>
          </div>
        )}
      </div>
    </div>
  )
}
