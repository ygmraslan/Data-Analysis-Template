import { formatDate } from '../../utils/formatDate'
import { CATEGORIES, personOf } from './logDefs'

export function ResultTag({ tab, result }) {
  const r = tab.results[result]
  return r ? <span className={`inline-block rounded-full px-2 py-px text-xs font-semibold whitespace-nowrap ${r.tag}`}>{r.label}</span> : null
}

function CategoryLabel({ category }) {
  const c = CATEGORIES[category]
  return c ? <span className={`font-semibold whitespace-nowrap ${c.color}`}>{c.label}</span> : null
}

/** Satırın tamamı tıklanır; klavye ve ekran okuyucu için asıl düğme işlem cümlesidir. */
export default function LogTable({ tab, isAudit, rows, onOpen }) {
  // Tarayıcı ve e-posta dar ekranda gizlenir; ikisi de ayrıntı penceresinde var.
  const columns = [
    { name: 'Tarih', cell: r => formatDate(r.createdDate), className: 'whitespace-nowrap' },
    { name: 'Kullanıcı', cell: r => personOf(r), className: 'font-semibold text-slate-800 dark:text-white' },
    isAudit
      ? { name: 'Tür', cell: r => <CategoryLabel category={r.category} /> }
      : { name: 'E-posta', cell: r => r.email || '–', className: 'hidden lg:table-cell break-all' },
    {
      name: isAudit ? 'İşlem' : 'Hareket',
      cell: r => (
        <button type="button" className="text-left hover:underline"
          onClick={e => { e.stopPropagation(); onOpen(r) }}>{r.sentence}</button>
      ),
    },
    { name: 'Sonuç', cell: r => <ResultTag tab={tab} result={r.result} /> },
    { name: 'IP adresi', cell: r => r.ipAddress || '–', className: 'whitespace-nowrap' },
    { name: 'Tarayıcı', cell: r => (r.browser === 'Unknown' ? 'Bilinmiyor' : r.browser) || '–', className: 'hidden lg:table-cell whitespace-nowrap' },
  ]
  const hidden = (c) => (c.className?.includes('hidden') ? 'hidden lg:table-cell' : '')

  return (
    <>
      <table className="hidden sm:table w-full text-[13px] text-slate-600 dark:text-slate-300">
        <thead>
          <tr className="text-left text-xs text-slate-500 dark:text-slate-400 border-b border-slate-200 dark:border-white/10">
            {columns.map(c => <th key={c.name} className={`px-2 xl:px-3 py-2.5 font-semibold whitespace-nowrap first:pl-4 last:pr-4 ${hidden(c)}`}>{c.name}</th>)}
          </tr>
        </thead>
        <tbody>
          {rows.map(r => (
            <tr key={r.id} onClick={() => onOpen(r)}
              className="cursor-pointer align-top border-b border-slate-100 dark:border-white/5 last:border-0 hover:bg-slate-50 dark:hover:bg-white/5">
              {columns.map(c => <td key={c.name} className={`px-2 xl:px-3 py-2.5 tabular-nums first:pl-4 last:pr-4 ${c.className ?? ''}`}>{c.cell(r)}</td>)}
            </tr>
          ))}
        </tbody>
      </table>

      <ul className="sm:hidden divide-y divide-slate-100 dark:divide-white/8">
        {rows.map(r => (
          <li key={r.id}>
            <button type="button" onClick={() => onOpen(r)} className="w-full text-left px-4 py-3 space-y-1 text-[13px] text-slate-600 dark:text-slate-300">
              <span className="flex items-start justify-between gap-3">
                <b className="font-semibold text-slate-800 dark:text-white">{personOf(r)}</b>
                <ResultTag tab={tab} result={r.result} />
              </span>
              <span className="block">{r.sentence}</span>
              <span className="flex flex-wrap gap-x-3 text-xs text-slate-500 dark:text-slate-400 tabular-nums">
                <span>{formatDate(r.createdDate)}</span>
                {isAudit && <CategoryLabel category={r.category} />}
                <span>{r.ipAddress}</span>
              </span>
            </button>
          </li>
        ))}
      </ul>
    </>
  )
}
