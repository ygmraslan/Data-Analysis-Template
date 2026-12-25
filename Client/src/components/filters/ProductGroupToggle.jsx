const PRODUCT_GROUPS = ['KASKO', 'TRAFIK']

/** Ürün grubu seçici — global filtreli sayfaların ortak başlık kontrolü. */
export default function ProductGroupToggle({ value, onChange }) {
  return (
    <div className="flex items-center gap-1 bg-slate-100 dark:bg-white/8 rounded-lg p-1">
      {PRODUCT_GROUPS.map(pg => (
        <button
          key={pg}
          type="button"
          onClick={() => onChange(pg)}
          className={`px-5 py-1.5 rounded-md text-xs font-semibold transition-all ${
            value === pg
              ? 'bg-white dark:bg-white/15 text-slate-800 dark:text-white shadow-sm'
              : 'text-slate-500 dark:text-slate-400 hover:text-slate-700 dark:hover:text-slate-200'
          }`}
        >
          {pg}
        </button>
      ))}
    </div>
  )
}
