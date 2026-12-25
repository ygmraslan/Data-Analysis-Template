/** Sayılar aynı zamanda tür süzgecidir. */
export default function LogCards({ tab, cards, value, onChange }) {
  return (
    <div role="group" aria-label="Kayıt türü" className="grid grid-cols-2 sm:grid-cols-5 gap-2 lg:gap-3">
      {tab.cards.map(c => {
        const on = value === c.key
        const n = cards ? c.value(cards) : null
        const alarm = c.alarm && n > 0
        return (
          <button key={c.key} type="button" aria-pressed={on} onClick={() => onChange(c.key)}
            className={`last:col-span-2 sm:last:col-span-1 flex flex-col text-left rounded-xl border p-3 lg:px-4 bg-white dark:bg-[#0d1f3c] transition-colors ${on
              ? 'border-emerald-500 ring-1 ring-inset ring-emerald-500'
              : 'border-slate-200 dark:border-white/10 hover:border-slate-400 dark:hover:border-white/30'}`}>
            <span className="text-xs font-semibold text-slate-500 dark:text-slate-400">{c.label}</span>
            <span className="text-xl leading-8 font-bold tabular-nums text-slate-800 dark:text-white">{n === null ? '–' : n.toLocaleString('tr-TR')}</span>
            <span className={`text-xs ${alarm ? 'font-semibold text-red-600 dark:text-red-400' : 'text-slate-500 dark:text-slate-400'}`}>
              {cards ? c.note(cards) : '\u00a0'}
            </span>
          </button>
        )
      })}
    </div>
  )
}
