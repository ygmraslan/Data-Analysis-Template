import { OPTIONAL_PRODUCT_CODE } from '../../utils/detailFilter'

const OPTIONS = [
  { include: false, label: `${OPTIONAL_PRODUCT_CODE} Hariç` },
  { include: true,  label: `${OPTIONAL_PRODUCT_CODE} Dahil` },
]

/**
 * Opsiyonel ürün kapsam anahtarı. Varsayılan hariç.
 * OPTIONAL yalnızca KASKO ürün grubunda bulunduğu için diğer gruplarda gösterilmez.
 */
export default function OptionalProductToggle({ productGroup, value, onChange }) {
  if (productGroup !== 'KASKO') return null

  return (
    <div
      className="flex items-center gap-1 bg-slate-100 dark:bg-white/8 rounded-lg p-1"
      title="Opsiyonel ürün ürünü raporlara dahil edilsin mi?"
    >
      {OPTIONS.map(opt => (
        <button
          key={opt.label}
          type="button"
          onClick={() => onChange(opt.include)}
          className={`px-3 py-1.5 rounded-md text-xs font-semibold transition-all ${
            !!value === opt.include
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
