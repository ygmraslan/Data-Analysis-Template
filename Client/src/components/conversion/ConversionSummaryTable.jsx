import Card from '../ui/Card'
import { SkeletonBlock } from '../ui/Skeleton'

const fmtCount = (n) =>
  n === null || n === undefined ? '—' : Number(n).toLocaleString('tr-TR')

const fmtPercent = (n) =>
  n === null || n === undefined
    ? '—'
    : `%${Number(n).toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`

const fmtMoney = (n) => {
  if (n === null || n === undefined) return '—'
  const v = Number(n)
  if (v >= 1_000_000_000) return `${(v / 1_000_000_000).toLocaleString('tr-TR', { maximumFractionDigits: 2 })} Mr`
  if (v >= 1_000_000)     return `${(v / 1_000_000).toLocaleString('tr-TR', { maximumFractionDigits: 1 })} M`
  return v.toLocaleString('tr-TR', { maximumFractionDigits: 0 })
}

const fmtFull = (n) =>
  n === null || n === undefined ? '' : Number(n).toLocaleString('tr-TR', { maximumFractionDigits: 0 })

const GROUPS = [
  { label: '',               span: 1 },
  { label: 'Adet',           span: 3 },
  { label: 'Prim',           span: 5 },
  { label: 'Sigorta Bedeli', span: 2 },
]

const COLUMNS = [
  { key: 'yontem',               label: 'Yöntem',     left: true, fmt: (v) => v },
  { key: 'teklifAdedi',          label: 'Teklif',     fmt: fmtCount },
  { key: 'policeAdedi',          label: 'Poliçe',     fmt: fmtCount },
  { key: 'policelesmeOrani',     label: 'Oran',       fmt: fmtPercent, strong: true, edge: true },
  { key: 'policeOrtPrim',        label: 'Poliçe Ort', fmt: fmtMoney, full: true },
  { key: 'teklifOrtPrim',        label: 'Teklif Ort', fmt: fmtMoney, full: true },
  { key: 'yazilanPrim',          label: 'Yazılan',    fmt: fmtMoney, full: true },
  { key: 'teklifPrimi',          label: 'Teklif',     fmt: fmtMoney, full: true },
  { key: 'policelesmeOraniPrim', label: 'Oran',       fmt: fmtPercent, strong: true, edge: true },
  { key: 'policeOrtBedel',       label: 'Poliçe Ort', fmt: fmtMoney, full: true },
  { key: 'teklifOrtBedel',       label: 'Teklif Ort', fmt: fmtMoney, full: true },
]

const EDGE = 'border-r border-slate-100 dark:border-white/8'

export default function ConversionSummaryTable({ rows, loading, actions }) {
  if (loading) {
    return (
      <Card title="Özet" padded={false}>
        <div className="p-5 space-y-2">
          <SkeletonBlock width="w-full" height="h-10" rounded="rounded-lg" />
          <SkeletonBlock width="w-full" height="h-10" rounded="rounded-lg" />
        </div>
      </Card>
    )
  }

  if (!rows?.length) return null

  return (
    <Card title="Özet" actions={actions} padded={false}>
      <div className="overflow-x-auto">
        <table className="w-full min-w-[960px] border-collapse text-xs">
          <thead>
            <tr>
              {GROUPS.map((g, i) => (
                <th
                  key={i}
                  colSpan={g.span}
                  className={`px-3 pt-4 pb-2 text-center text-xs font-semibold uppercase tracking-wide
                    text-slate-300 dark:text-slate-600
                    ${i < GROUPS.length - 1 ? EDGE : ''}`}
                >
                  {g.label}
                </th>
              ))}
            </tr>

            <tr className="border-b border-slate-100 dark:border-white/8">
              {COLUMNS.map((col, i) => (
                <th
                  key={col.key}
                  className={`px-3 pb-2.5 text-xs font-semibold uppercase tracking-wide whitespace-nowrap
                    text-slate-400 dark:text-slate-500
                    ${col.left ? 'text-left pl-5' : 'text-right'}
                    ${i === 0 || col.edge ? EDGE : ''}
                    ${i === COLUMNS.length - 1 ? 'pr-5' : ''}`}
                >
                  {col.label}
                </th>
              ))}
            </tr>
          </thead>

          <tbody>
            {rows.map((row, i) => (
              <tr
                key={row.yontem || i}
                className={`border-b border-slate-50 dark:border-white/4
                  ${i % 2 === 1 ? 'bg-slate-50 dark:bg-white/2' : ''}`}
              >
                {COLUMNS.map((col, ci) => {
                  if (col.left) {
                    return (
                      <td
                        key={col.key}
                        className={`px-3 py-3.5 pl-5 text-left text-xs font-bold text-slate-800 dark:text-slate-200 whitespace-nowrap ${EDGE}`}
                      >
                        {col.fmt(row[col.key])}
                      </td>
                    )
                  }

                  return (
                    <td
                      key={col.key}
                      className={`px-3 py-3.5 text-right text-xs tabular-nums whitespace-nowrap
                        ${col.strong
                          ? 'font-bold text-slate-800 dark:text-white'
                          : 'text-slate-600 dark:text-slate-300'}
                        ${col.edge ? EDGE : ''}
                        ${ci === COLUMNS.length - 1 ? 'pr-5' : ''}`}
                      title={col.full ? fmtFull(row[col.key]) : undefined}
                    >
                      {col.fmt(row[col.key])}
                    </td>
                  )
                })}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </Card>
  )
}
