import { useState, useEffect, useRef } from 'react'
import {
  ResponsiveContainer, BarChart, Bar, XAxis, YAxis,
  CartesianGrid, Tooltip, Legend,
} from 'recharts'
import { getConversionBreakdownComparison } from '../../api/conversionApi'
import Card from '../ui/Card'
import ChartTooltip from '../ui/ChartTooltip'
import { SkeletonChart } from '../ui/Skeleton'

const RENK = { onceki: '#94a3b8', simdi: '#3B82F6' }

const fmtAdet = (n) =>
  n === null || n === undefined ? '—' : Number(n).toLocaleString('tr-TR')

const fmtOran = (n) =>
  n === null || n === undefined
    ? '—'
    : `%${Number(n).toLocaleString('tr-TR', { maximumFractionDigits: 2 })}`

const EDGE = 'border-r border-slate-100 dark:border-white/8'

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

export default function YearlyBreakdownSection({ yil, mebdeDahil }) {
  const [secili, setSecili] = useState(0)
  const [sonuc, setSonuc] = useState({ anahtar: null, data: null, error: '' })
  const abort = useRef(null)

  const anahtar = `${yil}|${mebdeDahil}`

  useEffect(() => {
    abort.current?.abort()
    const controller = new AbortController()
    abort.current = controller

    getConversionBreakdownComparison(yil, mebdeDahil, controller.signal)
      .then(res => {
        if (!controller.signal.aborted) setSonuc({ anahtar, data: res.data, error: '' })
      })
      .catch(err => {
        if (controller.signal.aborted || err.code === 'ERR_CANCELED') return
        setSonuc({
          anahtar,
          data: null,
          error: err.response?.data?.message || 'Kırılım verisi yüklenemedi.',
        })
      })

    return () => controller.abort()
  }, [anahtar, yil, mebdeDahil])

  if (sonuc.anahtar !== anahtar) {
    return <Card><SkeletonChart height={300} /></Card>
  }

  if (sonuc.error) {
    return (
      <Card>
        <p className="py-10 text-center text-sm text-red-500">{sonuc.error}</p>
      </Card>
    )
  }

  const data = sonuc.data
  if (!data?.boyutlar?.length) {
    return (
      <Card>
        <p className="py-10 text-center text-sm text-slate-400 dark:text-slate-500">
          Kırılım verisi yok.
        </p>
      </Card>
    )
  }

  const boyut = data.boyutlar[Math.min(secili, data.boyutlar.length - 1)]

  const secici = (
    <div className="flex flex-wrap items-center gap-1 bg-slate-100 dark:bg-white/8 rounded-lg p-1">
      {data.boyutlar.map((b, i) => (
        <button
          key={b.boyut}
          type="button"
          onClick={() => setSecili(i)}
          className={`px-2.5 py-1 rounded-md text-[11px] font-semibold transition-all ${
            i === secili
              ? 'bg-white dark:bg-white/15 text-slate-800 dark:text-white shadow-sm'
              : 'text-slate-500 dark:text-slate-400 hover:text-slate-700 dark:hover:text-slate-200'
          }`}
        >
          {b.boyutAdi}
        </button>
      ))}
    </div>
  )

  if (!boyut.satirlar?.length) {
    return (
      <Card title={`${boyut.boyutAdi} Kırılımı`} actions={secici}>
        <p className="py-10 text-center text-sm text-slate-400 dark:text-slate-500">
          Bu kırılımda veri yok.
        </p>
      </Card>
    )
  }

  const grafikVeri = boyut.satirlar.map(r => ({
    etiket: r.etiket,
    onceki: r.oncekiPolice,
    simdi:  r.simdiPolice,
  }))

  const kiyasVar   = boyut.satirlar.some(r => r.oncekiTeklif || r.oncekiPolice)
  const tekYilVar  = boyut.satirlar.some(r => r.tekYilda)

  return (
    <Card
      title={`${boyut.boyutAdi} Kırılımı`}
      subtitle={kiyasVar ? undefined : `${data.oncekiYil} yılına ait veri bulunmuyor.`}
      actions={secici}
      padded={false}
    >
      <div className="p-5 pb-0">
        <ResponsiveContainer width="100%" height={280}>
          <BarChart data={grafikVeri} margin={{ top: 8, right: 8, bottom: 8, left: 0 }}>
            <CartesianGrid strokeDasharray="3 3" stroke="rgba(148,163,184,0.12)" vertical={false} />
            <XAxis
              dataKey="etiket"
              tick={{ fontSize: 10, fill: '#94a3b8', dy: 6 }}
              tickLine={false} axisLine={false}
              interval={0} angle={-25} textAnchor="end" height={70}
            />
            <YAxis
              tick={{ fontSize: 10, fill: '#94a3b8' }} tickLine={false} axisLine={false} width={46}
              tickFormatter={v => (v >= 1000 ? `${(v / 1000).toFixed(0)}B` : v)}
            />
            <Tooltip
              cursor={{ fill: 'rgba(148,163,184,0.08)' }}
              content={({ active, payload, label }) => {
                if (!active || !payload?.length) return null
                return (
                  <ChartTooltip className="text-xs">
                    <p className="text-slate-500 dark:text-slate-400 mb-1.5">{label}</p>
                    {payload.map(p => (
                      <p key={p.dataKey} className="text-slate-600 dark:text-slate-300">
                        <span className="inline-block w-2 h-2 rounded-full mr-1.5" style={{ background: p.color }} />
                        {p.name}: <span className="font-semibold">{fmtAdet(p.value)}</span>
                      </p>
                    ))}
                  </ChartTooltip>
                )
              }}
            />
            <Legend wrapperStyle={{ fontSize: 11, paddingTop: 8 }} iconType="circle" />

            {kiyasVar && (
              <Bar dataKey="onceki" name={String(data.oncekiYil)} fill={RENK.onceki} radius={[3, 3, 0, 0]} />
            )}
            <Bar dataKey="simdi" name={String(data.yil)} fill={RENK.simdi} radius={[3, 3, 0, 0]} />
          </BarChart>
        </ResponsiveContainer>
      </div>

      <div className="overflow-x-auto">
        <table className="w-full min-w-[820px] border-collapse text-xs">
          <thead>
            <tr>
              <th className={`px-3 pt-4 pb-2 text-left text-xs font-semibold uppercase tracking-wide
                text-slate-300 dark:text-slate-600 pl-5 ${EDGE}`} />
              <th colSpan={3} className={`px-3 pt-4 pb-2 text-center text-xs font-semibold uppercase tracking-wide
                text-slate-300 dark:text-slate-600 ${EDGE}`}>{data.oncekiYil}</th>
              <th colSpan={3} className={`px-3 pt-4 pb-2 text-center text-xs font-semibold uppercase tracking-wide
                text-slate-300 dark:text-slate-600 ${EDGE}`}>{data.yil}</th>
              <th colSpan={3} className="px-3 pt-4 pb-2 text-center text-xs font-semibold uppercase tracking-wide
                text-slate-300 dark:text-slate-600">Değişim</th>
            </tr>
            <tr className="border-b border-slate-100 dark:border-white/8">
              <th className={`px-3 pb-2.5 pl-5 text-left text-xs font-semibold uppercase tracking-wide
                text-slate-400 dark:text-slate-500 ${EDGE}`}>{boyut.boyutAdi}</th>
              {[0, 1].map(blok => (
                ['Teklif', 'Poliçe', 'Oran'].map((l, i) => (
                  <th key={`${blok}-${l}`}
                      className={`px-3 pb-2.5 text-right text-xs font-semibold uppercase tracking-wide whitespace-nowrap
                        text-slate-400 dark:text-slate-500 ${i === 2 ? EDGE : ''}`}>
                    {l}
                  </th>
                ))
              ))}
              {['Teklif', 'Poliçe', 'Oran'].map((l, i) => (
                <th key={`d-${l}`}
                    className={`px-3 pb-2.5 text-right text-xs font-semibold uppercase tracking-wide whitespace-nowrap
                      text-slate-400 dark:text-slate-500 ${i === 2 ? 'pr-5' : ''}`}>
                  {l}
                </th>
              ))}
            </tr>
          </thead>

          <tbody>
            {boyut.satirlar.map((r, i) => (
              <tr key={r.etiket}
                  className={`border-b border-slate-50 dark:border-white/4
                    ${i % 2 === 1 ? 'bg-slate-50 dark:bg-white/2' : ''}`}>
                <td
                  title={r.tekYilda ? 'Yalnızca bir yılın ilk 15 listesinde yer alıyor.' : undefined}
                  className={`px-3 py-3.5 pl-5 text-left text-xs whitespace-nowrap ${EDGE}
                    ${r.tekYilda
                      ? 'italic text-slate-400 dark:text-slate-500'
                      : 'font-bold text-slate-800 dark:text-slate-200'}`}
                >
                  {r.etiket}
                </td>

                <td className="px-3 py-3.5 text-right tabular-nums text-slate-600 dark:text-slate-300">{fmtAdet(r.oncekiTeklif)}</td>
                <td className="px-3 py-3.5 text-right tabular-nums text-slate-600 dark:text-slate-300">{fmtAdet(r.oncekiPolice)}</td>
                <td className={`px-3 py-3.5 text-right tabular-nums font-bold text-slate-800 dark:text-white ${EDGE}`}>{fmtOran(r.oncekiOran)}</td>

                <td className="px-3 py-3.5 text-right tabular-nums text-slate-600 dark:text-slate-300">{fmtAdet(r.simdiTeklif)}</td>
                <td className="px-3 py-3.5 text-right tabular-nums text-slate-600 dark:text-slate-300">{fmtAdet(r.simdiPolice)}</td>
                <td className={`px-3 py-3.5 text-right tabular-nums font-bold text-slate-800 dark:text-white ${EDGE}`}>{fmtOran(r.simdiOran)}</td>

                <td className="px-3 py-3.5 text-right tabular-nums"><Degisim deger={r.teklifDegisim} /></td>
                <td className="px-3 py-3.5 text-right tabular-nums"><Degisim deger={r.policeDegisim} /></td>
                <td className="px-3 py-3.5 pr-5 text-right tabular-nums"><Degisim deger={r.oranFarkiPuan} puan /></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <div className="px-5 py-3 border-t border-slate-100 dark:border-white/8">
        <p className="text-[11px] text-slate-400 dark:text-slate-500">
          Her yıl için en yüksek hacimli 15 değer gösterilir.
          {tekYilVar && ' İtalik etiketler yalnızca bir yılın listesinde yer alıyor; diğer yıldaki sıfırlar o yıl iş olmadığı anlamına gelmez.'}
        </p>
      </div>
    </Card>
  )
}
