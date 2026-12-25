/** İki seçenekli düğme grubu. */
export default function Toggle({ label, value, options, onChange }) {
  return (
    <div className="flex items-center gap-2 flex-shrink-0">
      {label && <span className="text-xs font-semibold text-slate-500 dark:text-slate-400">{label}</span>}
      <div className="inline-flex gap-1 rounded-lg bg-slate-100 dark:bg-white/5 p-1" role="radiogroup" aria-label={label}>
        {options.map(o => {
          const on = value === o.key
          return (
            <button key={o.key} type="button" role="radio" aria-checked={on} onClick={() => onChange(o.key)}
              className={`px-3 py-1 text-xs font-semibold rounded-md whitespace-nowrap transition-colors ${on
                ? 'bg-white dark:bg-[#0d1f3c] text-emerald-600 dark:text-emerald-400 shadow-sm'
                : 'text-slate-500 dark:text-slate-400 hover:text-slate-800 dark:hover:text-white'}`}>
              {o.label}
            </button>
          )
        })}
      </div>
    </div>
  )
}
