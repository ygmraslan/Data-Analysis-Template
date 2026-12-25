import Card from '../ui/Card'
import Pagination from '../ui/Pagination'
import { SkeletonBlock } from '../ui/Skeleton'

const fmtMoney = (n) => {
  if (n === null || n === undefined) return '—'
  const v = Number(n)
  if (v >= 1_000_000) return `${(v / 1_000_000).toLocaleString('tr-TR', { maximumFractionDigits: 1 })} M`
  return v.toLocaleString('tr-TR', { maximumFractionDigits: 0 })
}

const fmtFull = (n) =>
  n === null || n === undefined ? '' : Number(n).toLocaleString('tr-TR', { maximumFractionDigits: 0 })

function UrunRozetleri({ liste, alinan }) {
  if (!liste) return <span className="text-slate-300 dark:text-slate-600">—</span>

  const alinanSet = new Set((alinan || '').split(',').map(x => x.trim()).filter(Boolean))

  return (
    <span className="inline-flex flex-wrap gap-1">
      {liste.split(',').map(x => x.trim()).filter(Boolean).map(kod => (
        <span
          key={kod}
          className={`px-1.5 py-0.5 rounded text-[10px] font-semibold ${
            alinanSet.has(kod)
              ? 'bg-emerald-100 dark:bg-emerald-500/20 text-emerald-700 dark:text-emerald-400'
              : 'bg-slate-100 dark:bg-white/8 text-slate-500 dark:text-slate-400'
          }`}
        >
          {kod}
        </span>
      ))}
    </span>
  )
}

export default function ConversionDetailTable({
  data,
  loading,
  page,
  onPageChange,
  onRowClick,
  actions,
}) {
  if (loading) {
    return (
      <Card title="Detay" padded={false}>
        <div className="p-5 space-y-2">
          {Array.from({ length: 10 }).map((_, i) => (
            <SkeletonBlock key={i} width="w-full" height="h-9" rounded="rounded-lg" />
          ))}
        </div>
      </Card>
    )
  }

  if (!data) return null

  const { items, totalCount, totalPages } = data

  if (!items?.length) {
    return (
      <Card title="Detay" actions={actions} padded={false}>
        <p className="px-6 py-12 text-center text-sm text-slate-400 dark:text-slate-500">
          Seçilen dönemde kayıt bulunamadı.
        </p>
      </Card>
    )
  }

  const TH = 'px-3 pb-2.5 pt-4 text-xs font-semibold uppercase tracking-wide whitespace-nowrap text-slate-400 dark:text-slate-500'
  const TD = 'px-3 py-2.5 text-xs whitespace-nowrap'

  return (
    <Card title="Detay" subtitle={`${totalCount.toLocaleString('tr-TR')} müşteri`} actions={actions} padded={false}>
      <div className="overflow-x-auto">
        <table className="w-full min-w-[1100px] border-collapse text-xs">
          <thead>
            <tr className="border-b border-slate-100 dark:border-white/8">
              <th className={`${TH} text-left pl-5`}>TC Kimlik</th>
              <th className={`${TH} text-left`}>Sigortalı</th>
              <th className={`${TH} text-left`}>Araç</th>
              <th className={`${TH} text-right`}>Teklif</th>
              <th className={`${TH} text-right`}>Poliçe</th>
              <th className={`${TH} text-left`}>Teklif Edilen</th>
              <th className={`${TH} text-left`}>Alınan</th>
              <th className={`${TH} text-right`}>Yazılan Prim</th>
              <th className={`${TH} text-right pr-5`}>Sigorta Bedeli</th>
            </tr>
          </thead>

          <tbody>
            {items.map((row, i) => {
              const satildi = row.policeAdedi > 0

              return (
                <tr
                  key={row.tcKimlik || i}
                  onClick={() => onRowClick?.(row)}
                  className={`border-b border-slate-50 dark:border-white/4 cursor-pointer transition-colors
                    hover:bg-emerald-50 dark:hover:bg-emerald-500/10
                    ${i % 2 === 1 ? 'bg-slate-50 dark:bg-white/2' : ''}`}
                >
                  <td className={`${TD} pl-5 text-left font-bold text-slate-800 dark:text-slate-200 tabular-nums`}>
                    {row.tcKimlik}
                  </td>
                  <td className={`${TD} text-left text-slate-600 dark:text-slate-300 max-w-[200px] truncate`} title={row.sigortali}>
                    {row.sigortali || '—'}
                  </td>
                  <td className={`${TD} text-left text-slate-600 dark:text-slate-300 max-w-[180px] truncate`}
                      title={`${row.marka || ''} ${row.model || ''}`.trim()}>
                    {row.aracSayisi > 1
                      ? <span className="text-slate-400">{row.aracSayisi} araç</span>
                      : `${row.marka || ''} ${row.model || ''}`.trim() || '—'}
                  </td>
                  <td className={`${TD} text-right tabular-nums font-semibold text-slate-700 dark:text-slate-200`}>
                    {row.teklifSayisi}
                  </td>
                  <td className={`${TD} text-right tabular-nums font-bold ${
                    satildi ? 'text-emerald-600 dark:text-emerald-400' : 'text-slate-300 dark:text-slate-600'
                  }`}>
                    {row.policeAdedi}
                  </td>
                  <td className={`${TD} text-left`}>
                    <UrunRozetleri liste={row.teklifUrunleri} alinan={row.alinanUrunler} />
                  </td>
                  <td className={`${TD} text-left`}>
                    {row.alinanUrunler
                      ? <UrunRozetleri liste={row.alinanUrunler} alinan={row.alinanUrunler} />
                      : <span className="text-slate-300 dark:text-slate-600">—</span>}
                  </td>
                  <td className={`${TD} text-right tabular-nums ${
                    satildi ? 'font-semibold text-slate-700 dark:text-slate-200' : 'text-slate-300 dark:text-slate-600'
                  }`} title={fmtFull(row.yazilanPrim)}>
                    {row.yazilanPrim > 0 ? fmtMoney(row.yazilanPrim) : '—'}
                  </td>
                  <td className={`${TD} pr-5 text-right tabular-nums text-slate-600 dark:text-slate-300`}
                      title={fmtFull(row.sigortaBedeli)}>
                    {fmtMoney(row.sigortaBedeli)}
                  </td>
                </tr>
              )
            })}
          </tbody>
        </table>
      </div>

      <Pagination
        page={page}
        totalPages={totalPages}
        totalCount={totalCount}
        onPageChange={onPageChange}
      />
    </Card>
  )
}
