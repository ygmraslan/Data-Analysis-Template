import { useState } from 'react'
import Card from '../ui/Card'
import { SkeletonBlock } from '../ui/Skeleton'

const fmtAdet = (n) =>
  n === null || n === undefined ? '—' : Number(n).toLocaleString('tr-TR')

const fmtOran = (n) =>
  n === null || n === undefined
    ? '—'
    : `%${Number(n).toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`

const fmtPara = (n) => {
  if (n === null || n === undefined) return '—'
  const v = Number(n)
  if (v >= 1_000_000_000) return `${(v / 1_000_000_000).toLocaleString('tr-TR', { maximumFractionDigits: 2 })} Mr`
  if (v >= 1_000_000)     return `${(v / 1_000_000).toLocaleString('tr-TR', { maximumFractionDigits: 1 })} M`
  return v.toLocaleString('tr-TR', { maximumFractionDigits: 0 })
}

const fmtTam = (n) =>
  n === null || n === undefined ? undefined : Number(n).toLocaleString('tr-TR', { maximumFractionDigits: 0 })

const EDGE = 'border-r border-slate-100 dark:border-white/8'

/** Değişim hücresi; yönüne göre renklenir, yönsüzse sessiz kalır. */
function Degisim({ deger, puan = false }) {
  if (deger === null || deger === undefined)
    return <span className="text-slate-300 dark:text-slate-600">—</span>

  const v = Number(deger)
  const renk = v > 0
    ? 'text-emerald-600 dark:text-emerald-400'
    : v < 0 ? 'text-red-500 dark:text-red-400' : 'text-slate-400 dark:text-slate-500'

  const metin = puan
    ? `${v > 0 ? '+' : ''}${v.toLocaleString('tr-TR', { maximumFractionDigits: 2 })} p`
    : `${v > 0 ? '+' : ''}%${v.toLocaleString('tr-TR', { maximumFractionDigits: 1 })}`

  return <span className={`font-bold ${renk}`}>{metin}</span>
}

const OLCULER = [
  { key: 'teklifAdedi',      label: 'Teklif', fmt: fmtAdet },
  { key: 'policeAdedi',      label: 'Poliçe', fmt: fmtAdet },
  { key: 'policelesmeOrani', label: 'Oran',   fmt: fmtOran, strong: true },
  { key: 'yazilanPrim',      label: 'Prim',   fmt: fmtPara, tam: true },
]

export default function YearlySummaryTable({ data, loading }) {
  const [yontemIndex, setYontemIndex] = useState(0)

  if (loading) {
    return (
      <Card title="Aylık Tablo" padded={false}>
        <div className="p-5 space-y-2">
          {[0, 1, 2, 3, 4].map(i => (
            <SkeletonBlock key={i} width="w-full" height="h-9" rounded="rounded-lg" />
          ))}
        </div>
      </Card>
    )
  }

  if (!data?.yontemler?.length) return null

  const seri = data.yontemler[Math.min(yontemIndex, data.yontemler.length - 1)]
  const satirlar = [...seri.aylar, seri.toplam]

  const yontemSecici = data.yontemler.length > 1 && (
    <div className="flex items-center gap-1 bg-slate-100 dark:bg-white/8 rounded-lg p-1">
      {data.yontemler.map((y, i) => (
        <button
          key={y.yontem}
          type="button"
          onClick={() => setYontemIndex(i)}
          className={`px-2.5 py-1 rounded-md text-[11px] font-semibold transition-all ${
            i === yontemIndex
              ? 'bg-white dark:bg-white/15 text-slate-800 dark:text-white shadow-sm'
              : 'text-slate-500 dark:text-slate-400 hover:text-slate-700 dark:hover:text-slate-200'
          }`}
        >
          {y.yontem}
        </button>
      ))}
    </div>
  )

  const GRUPLAR = [
    { label: '',                   span: 1 },
    { label: String(data.oncekiYil), span: OLCULER.length },
    { label: String(data.yil),       span: OLCULER.length },
    { label: 'Değişim',              span: 3 },
  ]

  return (
    <Card title="Aylık Tablo" actions={yontemSecici} padded={false}>
      <div className="overflow-x-auto">
        <table className="w-full min-w-[900px] border-collapse text-xs">
          <thead>
            <tr>
              {GRUPLAR.map((g, i) => (
                <th
                  key={i}
                  colSpan={g.span}
                  className={`px-3 pt-4 pb-2 text-center text-xs font-semibold uppercase tracking-wide
                    text-slate-300 dark:text-slate-600
                    ${i < GRUPLAR.length - 1 ? EDGE : ''}`}
                >
                  {g.label}
                </th>
              ))}
            </tr>

            <tr className="border-b border-slate-100 dark:border-white/8">
              <th className={`px-3 pb-2.5 pl-5 text-left text-xs font-semibold uppercase tracking-wide
                text-slate-400 dark:text-slate-500 ${EDGE}`}>
                Ay
              </th>

              {[0, 1].map(blok =>
                OLCULER.map((o, i) => (
                  <th
                    key={`${blok}-${o.key}`}
                    className={`px-3 pb-2.5 text-right text-xs font-semibold uppercase tracking-wide whitespace-nowrap
                      text-slate-400 dark:text-slate-500
                      ${i === OLCULER.length - 1 ? EDGE : ''}`}
                  >
                    {o.label}
                  </th>
                ))
              )}

              {['Teklif', 'Poliçe', 'Oran'].map((l, i) => (
                <th
                  key={l}
                  className={`px-3 pb-2.5 text-right text-xs font-semibold uppercase tracking-wide whitespace-nowrap
                    text-slate-400 dark:text-slate-500 ${i === 2 ? 'pr-5' : ''}`}
                >
                  {l}
                </th>
              ))}
            </tr>
          </thead>

          <tbody>
            {satirlar.map((r, i) => {
              const toplam = r.ay === 0
              return (
                <tr
                  key={r.ay}
                  className={`border-b border-slate-50 dark:border-white/4
                    ${toplam
                      ? 'bg-slate-50 dark:bg-white/6 border-t-2 border-t-slate-200 dark:border-t-white/10'
                      : i % 2 === 1 ? 'bg-slate-50 dark:bg-white/2' : ''}`}
                >
                  <td className={`px-3 py-3.5 pl-5 text-left text-xs whitespace-nowrap ${EDGE}
                    ${toplam
                      ? 'font-bold text-slate-900 dark:text-white'
                      : 'font-bold text-slate-800 dark:text-slate-200'}`}>
                    {r.ayAdi}
                  </td>

                  {[r.onceki, r.simdi].map((veri, blok) =>
                    OLCULER.map((o, ci) => (
                      <td
                        key={`${blok}-${o.key}`}
                        title={o.tam ? fmtTam(veri?.[o.key]) : undefined}
                        className={`px-3 py-3.5 text-right text-xs tabular-nums whitespace-nowrap
                          ${o.strong
                            ? 'font-bold text-slate-800 dark:text-white'
                            : 'text-slate-600 dark:text-slate-300'}
                          ${ci === OLCULER.length - 1 ? EDGE : ''}`}
                      >
                        {o.fmt(veri?.[o.key])}
                      </td>
                    ))
                  )}

                  <td className="px-3 py-3.5 text-right text-xs tabular-nums whitespace-nowrap">
                    <Degisim deger={r.teklifDegisim} />
                  </td>
                  <td className="px-3 py-3.5 text-right text-xs tabular-nums whitespace-nowrap">
                    <Degisim deger={r.policeDegisim} />
                  </td>
                  <td className="px-3 py-3.5 pr-5 text-right text-xs tabular-nums whitespace-nowrap">
                    <Degisim deger={r.oranFarkiPuan} puan />
                  </td>
                </tr>
              )
            })}
          </tbody>
        </table>
      </div>

      <div className="px-5 py-3 border-t border-slate-100 dark:border-white/8">
        <p className="text-[11px] text-slate-400 dark:text-slate-500">
          Oran değişimi puan cinsindendir (<span className="font-semibold">p</span>): %9,00'dan %9,50'ye çıkış +0,50 p.
          {seri.yontem === 'Gruplanmış'
            ? ' Toplam satırı dönemin tamamı üzerinden tekilleştirilir, aylık satırların toplamı değildir: birkaç ayda teklif almış bir müşteri her ayda görünür ama dönem genelinde tek sayılır.'
            : ' Toplam satırı dönemin tamamı üzerinden hesaplanır, aylık oranların ortalaması alınmaz.'}
        </p>
      </div>
    </Card>
  )
}
