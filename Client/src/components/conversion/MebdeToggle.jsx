const OPTIONS = [
  { dahil: false, label: 'Mebde Hariç' },
  { dahil: true,  label: 'Mebde Dahil' },
]

/**
 * Mebdeinden iptal kapsam anahtarı. Varsayılan hariç.
 * Dahil edildiğinde bu iptaller poliçe adedinden düşülür.
 */
export default function MebdeToggle({ value, onChange }) {
  return (
    <div
      className="flex items-center gap-1 bg-slate-100 dark:bg-white/8 rounded-lg p-1"
      title="Mebdeinden iptaller poliçe adedinden düşülsün mü?"
    >
      {OPTIONS.map(opt => (
        <button
          key={opt.label}
          type="button"
          onClick={() => onChange(opt.dahil)}
          className={`px-3 py-1.5 rounded-md text-xs font-semibold transition-all ${
            !!value === opt.dahil
              ? 'bg-white dark:bg-white/15 text-slate-800 dark:text-white shadow-sm'
              : 'text-slate-500 dark:text-slate-400 hover:text-slate-700 dark:hover:text-slate-200'
          }`}
        >
          {opt.label}
        </button>
      ))}
    </div>
  )
}
