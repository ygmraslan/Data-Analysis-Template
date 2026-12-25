import { useState } from 'react'
import {
  ResponsiveContainer, BarChart, Bar, LineChart, Line,
  XAxis, YAxis, CartesianGrid, Tooltip, Legend,
} from 'recharts'
import Card from '../ui/Card'
import ChartTooltip from '../ui/ChartTooltip'
import { SkeletonChart } from '../ui/Skeleton'

const RENK = { onceki: '#94a3b8', simdi: '#3B82F6', oran: '#10B981', oranOnceki: '#94a3b8' }

const fmtAdet = (n) =>
  n === null || n === undefined ? '—' : Number(n).toLocaleString('tr-TR')

const fmtOran = (n) =>
  n === null || n === undefined
    ? '—'
    : `%${Number(n).toLocaleString('tr-TR', { maximumFractionDigits: 2 })}`

const kisa = (v) => (v >= 1000 ? `${(v / 1000).toFixed(0)}B` : v)

const EKSEN = { tick: { fontSize: 10, fill: '#94a3b8' }, tickLine: false, axisLine: false }

function Ipucu({ active, payload, label, bicim, fark }) {
  if (!active || !payload?.length) return null

  const d = payload[0].payload

  return (
    <ChartTooltip className="text-xs">
      <p className="text-slate-500 dark:text-slate-400 mb-1.5">{label}</p>
      {payload.map(p => (
        <p key={p.dataKey} className="text-slate-600 dark:text-slate-300">
          <span className="inline-block w-2 h-2 rounded-full mr-1.5" style={{ background: p.color }} />
          {p.name}: <span className="font-semibold">{bicim(p.value)}</span>
        </p>
      ))}
      {fark(d) !== null && (
        <p className="mt-1 pt-1 border-t border-slate-100 dark:border-white/10 font-semibold text-slate-700 dark:text-slate-200">
          {fark(d)}
        </p>
      )}
    </ChartTooltip>
  )
}

export default function YearlyTrendSection({ data, loading }) {
  const [yontemIndex, setYontemIndex] = useState(0)

  if (loading) {
    return (
      <div className="grid grid-cols-1 xl:grid-cols-2 gap-4">
        <Card><SkeletonChart height={280} /></Card>
        <Card><SkeletonChart height={280} /></Card>
      </div>
    )
  }

  if (!data?.yontemler?.length) return null

  const seri = data.yontemler[Math.min(yontemIndex, data.yontemler.length - 1)]

  const veri = seri.aylar.map(a => ({
    ay: a.ayAdi.slice(0, 3),
    oncekiPolice: a.onceki?.policeAdedi ?? null,
    simdiPolice:  a.simdi?.policeAdedi ?? null,
    oncekiOran:   a.onceki?.policelesmeOrani ?? null,
    simdiOran:    a.simdi?.policelesmeOrani ?? null,
    policeDegisim: a.policeDegisim,
    oranFarki:     a.oranFarkiPuan,
  }))

  // Geçmiş yıl hiç veri taşımıyorsa o seri çizilmez; sıfır çubuk "iş yok" demek olur.
  const kiyasVar = veri.some(v => v.oncekiPolice)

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

  const yokNotu = kiyasVar ? undefined : `${data.oncekiYil} yılına ait veri bulunmuyor.`

  return (
    <div className="grid grid-cols-1 xl:grid-cols-2 gap-4">
      <Card title="Aylık Poliçe Adedi" subtitle={yokNotu} actions={yontemSecici}>
        <ResponsiveContainer width="100%" height={280}>
          <BarChart data={veri} margin={{ top: 8, right: 8, bottom: 4, left: 0 }}>
            <CartesianGrid strokeDasharray="3 3" stroke="rgba(148,163,184,0.12)" vertical={false} />
            <XAxis dataKey="ay" {...EKSEN} />
            <YAxis {...EKSEN} width={46} tickFormatter={kisa} />
            <Tooltip
              cursor={{ fill: 'rgba(148,163,184,0.08)' }}
              content={
                <Ipucu
                  bicim={fmtAdet}
                  fark={d => (d.policeDegisim === null || d.policeDegisim === undefined
                    ? null
                    : `${d.policeDegisim > 0 ? '+' : ''}%${Number(d.policeDegisim).toLocaleString('tr-TR', { maximumFractionDigits: 1 })}`)}
                />
              }
            />
            <Legend wrapperStyle={{ fontSize: 11, paddingTop: 8 }} iconType="circle" />

            {kiyasVar && (
              <Bar dataKey="oncekiPolice" name={String(data.oncekiYil)} fill={RENK.onceki} radius={[3, 3, 0, 0]} />
            )}
            <Bar dataKey="simdiPolice" name={String(data.yil)} fill={RENK.simdi} radius={[3, 3, 0, 0]} />
          </BarChart>
        </ResponsiveContainer>
      </Card>

      {/* Oran ayrı grafikte duruyor: adetle aynı eksene konulamaz, iki farklı
          ölçeği üst üste koymak çubukla çizginin kesiştiği yeri anlamlıymış
          gibi gösterir — oysa eksen kaydırılınca o kesişim istenen yere gelir. */}
      <Card title="Aylık Poliçeleşme Oranı" subtitle={yokNotu}>
        <ResponsiveContainer width="100%" height={280}>
          <LineChart data={veri} margin={{ top: 8, right: 12, bottom: 4, left: 0 }}>
            <CartesianGrid strokeDasharray="3 3" stroke="rgba(148,163,184,0.12)" vertical={false} />
            <XAxis dataKey="ay" {...EKSEN} />
            <YAxis {...EKSEN} width={46} unit="%" domain={['auto', 'auto']} />
            <Tooltip
              content={
                <Ipucu
                  bicim={fmtOran}
                  fark={d => (d.oranFarki === null || d.oranFarki === undefined
                    ? null
                    : `${d.oranFarki > 0 ? '+' : ''}${Number(d.oranFarki).toLocaleString('tr-TR', { maximumFractionDigits: 2 })} puan`)}
                />
              }
            />
            <Legend wrapperStyle={{ fontSize: 11, paddingTop: 8 }} iconType="circle" />

            {kiyasVar && (
              <Line
                type="monotone" dataKey="oncekiOran" name={String(data.oncekiYil)}
                stroke={RENK.oranOnceki} strokeWidth={2} strokeDasharray="4 3"
                dot={{ r: 3, fill: RENK.oranOnceki, strokeWidth: 0 }} connectNulls={false}
              />
            )}
            <Line
              type="monotone" dataKey="simdiOran" name={String(data.yil)}
              stroke={RENK.oran} strokeWidth={2}
              dot={{ r: 3, fill: RENK.oran, strokeWidth: 0 }} connectNulls={false}
            />
          </LineChart>
        </ResponsiveContainer>
      </Card>
    </div>
  )
}
