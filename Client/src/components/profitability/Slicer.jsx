import { useEffect, useMemo, useRef, useState } from 'react'
import { HiChevronDown, HiSearch, HiX } from 'react-icons/hi'
import { BLANK_LABEL, labelOf } from './format'

// Açılır panelin genişliği (w-72); sağda bu kadar yer yoksa panel sola doğru açılır.
const PANEL_WIDTH = 288

// Değer listesinin anahtarı: null "(Boş)" demektir, React anahtarı olamaz.
const keyOf = (v) => (v === null ? '\u0000blank' : v)

// Değerin ekrandaki adı: filtre format verirse o (ör. "0" → "İndirimsiz"), yoksa değerin kendisi.
const labelFor = (filter, v) => (v !== null && filter.format ? filter.format(v) : labelOf(v))

function summary(value, filter) {
  if (!value || value.values.length === 0) return filter.isRequired ? 'Seçin' : 'Tümü'
  const first = labelFor(filter, value.values[0])
  const text = value.values.length === 1 ? first : `${value.values.length} seçili`
  return value.exclude ? `Hariç: ${text}` : text
}

/**
 * Dilimleyici: arama, çoklu (ya da tek) seçim, "hariç tut" (filter.noExclude ile kapatılır) ve "(Boş)" değeri.
 * Değerler ilk açılışta yüklenir. Seçim taslağa yazılır; rapor "Uygula" ile çalışır.
 */
export default function Slicer({ filter, value, onChange, loadValues, compact = false }) {
  const [open, setOpen] = useState(false)
  const [alignRight, setAlignRight] = useState(false)
  const [search, setSearch] = useState('')
  const [state, setState] = useState({ loading: false, values: null, truncated: false, error: '', dataLoading: false })
  const ref = useRef(null)
  const inputRef = useRef(null)

  const selected = useMemo(() => new Set((value?.values ?? []).map(keyOf)), [value])
  const exclude = !!value?.exclude
  const active = (value?.values.length ?? 0) > 0

  useEffect(() => {
    if (!open) return
    const close = (e) => { if (ref.current && !ref.current.contains(e.target)) { setOpen(false); setSearch('') } }
    document.addEventListener('mousedown', close)
    inputRef.current?.focus()
    return () => document.removeEventListener('mousedown', close)
  }, [open])

  const openPanel = () => {
    if (open) { setOpen(false); return }
    const left = ref.current?.getBoundingClientRect().left ?? 0
    setAlignRight(left + PANEL_WIDTH > document.documentElement.clientWidth - 8)
    setOpen(true)
    setState(s => ({ ...s, loading: true, error: '' }))
    loadValues(filter.column)
      .then(r => setState({ loading: false, values: r.values, truncated: r.truncated, dataLoading: r.dataLoading, error: '' }))
      .catch(err => setState(s => ({ ...s, loading: false, error: err?.response?.data?.message || 'Değerler yüklenemedi.' })))
  }

  const options = useMemo(() => {
    const list = state.values ?? []
    const q = search.trim().toLocaleLowerCase('tr-TR')
    return q ? list.filter(v => labelFor(filter, v).toLocaleLowerCase('tr-TR').includes(q)) : list
  }, [state.values, search, filter])

  const toggle = (v) => {
    if (filter.isSingleSelect) {
      onChange({ values: [v], exclude: false })
      setOpen(false)
      setSearch('')
      return
    }
    const current = value?.values ?? []
    const next = selected.has(keyOf(v)) ? current.filter(x => keyOf(x) !== keyOf(v)) : [...current, v]
    onChange({ values: next, exclude })
  }

  return (
    <div ref={ref} className={`relative ${compact ? '' : 'min-w-[160px]'}`}>
      <p className="text-[10px] font-semibold text-slate-400 dark:text-slate-500 uppercase tracking-wide mb-1">
        {filter.displayName}{filter.isRequired && <span className="text-emerald-500"> *</span>}
      </p>
      <button
        type="button"
        onClick={openPanel}
        title={active ? value.values.map(v => labelFor(filter, v)).join(', ') : undefined}
        className={`w-full flex items-center justify-between gap-2 px-3 py-2 text-xs font-medium rounded-lg border transition-all
          ${active
            ? exclude
              ? 'bg-rose-50 dark:bg-rose-500/15 border-rose-300 dark:border-rose-500/40 text-rose-700 dark:text-rose-300'
              : 'bg-emerald-50 dark:bg-emerald-500/15 border-emerald-300 dark:border-emerald-500/40 text-emerald-700 dark:text-emerald-300'
            : filter.isRequired
              ? 'bg-white dark:bg-white/5 border-amber-300 dark:border-amber-500/40 text-slate-500 dark:text-slate-300'
              : 'bg-white dark:bg-white/5 border-slate-200 dark:border-white/10 text-slate-600 dark:text-slate-300 hover:border-slate-300 dark:hover:border-white/20'
          }`}
      >
        <span className="truncate max-w-[180px]">{summary(value, filter)}</span>
        <HiChevronDown className={`w-3.5 h-3.5 flex-shrink-0 opacity-60 transition-transform ${open ? 'rotate-180' : ''}`} />
      </button>

      {open && (
        <div className={`absolute top-full ${alignRight ? 'right-0' : 'left-0'} mt-1 w-72 max-w-[calc(100vw-1rem)] bg-white dark:bg-[#1a3a5c] border border-slate-200 dark:border-white/15 rounded-lg shadow-xl z-50 overflow-hidden`}>
          {!filter.isSingleSelect && (
            <div className="flex items-center justify-between gap-2 px-2.5 py-2 border-b border-slate-100 dark:border-white/10">
              {filter.noExclude ? <span /> : (
              <div className="flex items-center gap-0.5 bg-slate-100 dark:bg-white/8 rounded-md p-0.5">
                {[false, true].map(ex => (
                  <button
                    key={String(ex)}
                    type="button"
                    onClick={() => onChange({ values: value?.values ?? [], exclude: ex })}
                    className={`px-2 py-0.5 rounded text-[11px] font-semibold transition-all ${
                      exclude === ex
                        ? 'bg-white dark:bg-white/15 shadow-sm text-slate-800 dark:text-white'
                        : 'text-slate-500 dark:text-slate-400'
                    }`}
                  >
                    {ex ? 'Hariç tut' : 'Dahil et'}
                  </button>
                ))}
              </div>
              )}
              {active && (
                <button type="button" onClick={() => onChange(null)}
                  className="text-[11px] font-medium text-slate-500 hover:text-slate-800 dark:hover:text-white">
                  Temizle
                </button>
              )}
            </div>
          )}

          <div className="p-2 border-b border-slate-100 dark:border-white/10">
            <div className="relative">
              <HiSearch className="absolute left-2 top-1/2 -translate-y-1/2 w-3 h-3 text-slate-400" />
              <input
                ref={inputRef}
                value={search}
                onChange={e => setSearch(e.target.value)}
                placeholder="Ara..."
                className="w-full pl-6 pr-6 py-1 text-xs bg-slate-50 dark:bg-white/5 border border-slate-200 dark:border-white/10 rounded text-slate-700 dark:text-slate-200 placeholder-slate-400 focus:outline-none focus:border-emerald-300"
              />
              {search && (
                <HiX className="absolute right-2 top-1/2 -translate-y-1/2 w-3 h-3 text-slate-400 cursor-pointer" onClick={() => setSearch('')} />
              )}
            </div>
          </div>

          <div className="max-h-64 overflow-y-auto py-1">
            {state.loading && <p className="px-3 py-2 text-xs text-slate-400">Yükleniyor…</p>}
            {state.error && <p className="px-3 py-2 text-xs text-red-500">{state.error}</p>}
            {state.dataLoading && (
              <p className="px-3 py-2 text-xs text-amber-600">Kaynak veri şu an yükleniyor; liste birazdan gelir.</p>
            )}
            {!state.loading && !state.error && options.map(v => {
              const isSel = selected.has(keyOf(v))
              return (
                <button
                  key={keyOf(v)}
                  type="button"
                  onClick={() => toggle(v)}
                  className={`w-full text-left px-2.5 py-1 text-xs flex items-center gap-2 transition-colors ${
                    isSel
                      ? 'bg-emerald-50 dark:bg-emerald-500/20 text-emerald-700 dark:text-emerald-300 font-medium'
                      : 'text-slate-600 dark:text-slate-200 hover:bg-slate-50 dark:hover:bg-white/10'
                  }`}
                >
                  <span className={`w-3 h-3 flex-shrink-0 border flex items-center justify-center ${filter.isSingleSelect ? 'rounded-full' : 'rounded'} ${
                    isSel ? 'bg-emerald-500 border-emerald-500' : 'border-slate-300 dark:border-slate-500'}`}>
                    {isSel && <span className="w-1.5 h-1.5 bg-white rounded-full" />}
                  </span>
                  <span className={v === null ? 'italic text-slate-400' : ''}>{v === null ? BLANK_LABEL : labelFor(filter, v)}</span>
                </button>
              )
            })}
            {!state.loading && !state.error && state.values && options.length === 0 && (
              <p className="px-3 py-2 text-xs text-slate-400">Sonuç bulunamadı</p>
            )}
          </div>

          {state.truncated && (
            <p className="px-3 py-1.5 text-[10px] text-slate-400 border-t border-slate-100 dark:border-white/10">
              Liste uzun; ilk 5.000 değer gösteriliyor.
            </p>
          )}
        </div>
      )}
    </div>
  )
}
