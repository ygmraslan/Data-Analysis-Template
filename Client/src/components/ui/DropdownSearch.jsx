import { useEffect, useRef } from 'react'
import { HiSearch, HiX } from 'react-icons/hi'

/**
 * Açılır listenin üstündeki arama kutusu (Slicer'daki görünüm). Liste açılınca odaklanır.
 * Eşleştirme için utils/textSearch.js › matchesSearch kullanılır.
 */
export default function DropdownSearch({ value, onChange, placeholder = 'Ara...', autoFocus = true }) {
  const inputRef = useRef(null)
  useEffect(() => { if (autoFocus) inputRef.current?.focus() }, [autoFocus])

  return (
    <div className="p-2 border-b border-slate-100 dark:border-white/10">
      <div className="relative">
        <HiSearch className="absolute left-2 top-1/2 -translate-y-1/2 w-3 h-3 text-slate-400" />
        <input
          ref={inputRef}
          value={value}
          onChange={e => onChange(e.target.value)}
          placeholder={placeholder}
          className="w-full pl-6 pr-6 py-1 text-xs bg-slate-50 dark:bg-white/5 border border-slate-200 dark:border-white/10 rounded text-slate-700 dark:text-slate-200 placeholder-slate-400 focus:outline-none focus:border-emerald-300"
        />
        {value && (
          <HiX className="absolute right-2 top-1/2 -translate-y-1/2 w-3 h-3 text-slate-400 cursor-pointer" onClick={() => onChange('')} />
        )}
      </div>
    </div>
  )
}

/** Aramada sonuç yoksa listede gösterilen satır. */
export function NoMatch() {
  return <p className="px-3 py-2 text-xs text-slate-400">Sonuç yok</p>
}
