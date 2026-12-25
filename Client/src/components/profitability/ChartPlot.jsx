// Karlılık grafiğinin çizimi: ekrandaki grafik ve "Grafiği düzenle" önizlemesi ortak.
import {
  ResponsiveContainer, ComposedChart, Bar, Line, Cell, XAxis, YAxis,
  CartesianGrid, Tooltip, Legend, ReferenceLine,
} from 'recharts'
import ChartTooltip from '../ui/ChartTooltip'
import { formatMeasure, formatShort } from './format'
import { CLAIMS } from './chartConfig'
import { COLORS } from './chartModel'

const AXIS = { tick: { fontSize: 10, fill: '#94a3b8' }, tickLine: false, axisLine: false }

function Tip({ active, payload, label, series, yearAxis }) {
  if (!active || !payload?.length) return null
  const d = payload[0].payload
  return (
    <ChartTooltip className="text-xs">
      <p className="text-slate-500 dark:text-slate-400 mb-1.5">
        {label}{d.immature && ' · olgunlaşmamış'}
      </p>
      {series.map(s => (
        <p key={s.code} className="text-slate-600 dark:text-slate-300">
          <span className="inline-block w-2 h-2 rounded-full mr-1.5" style={{ background: s.color }} />
          {s.name}: <span className="font-semibold">
            {s.percent ? formatMeasure(d[s.code], s.measure) : `${formatShort(d[s.code])}${s.code === CLAIMS || s.measure.format === 'Currency' ? ' ₺' : ''}`}
          </span>
        </p>
      ))}
      {yearAxis && <p className="mt-1 text-[10px] text-slate-400">Kartları bu yıla göre görmek için tıklayın.</p>}
    </ChartTooltip>
  )
}

/** Grafiğin kendisi; tıklanınca yıl seçimi yalnız ekrandaki grafikte (onSelectYear verilirse). */
export default function ChartPlot({ model, danger, selectedYear, onSelectYear, height = 300 }) {
  const { series, data, fieldAxis, stacked } = model
  if (series.length === 0) {
    return <p className="py-16 text-center text-sm text-slate-400">Grafikte gösterilecek ölçü seçin.</p>
  }
  const hasLeft = series.some(s => !s.percent)
  const axisOf = (s) => (s.percent && hasLeft ? 'right' : 'left')
  const clickable = !fieldAxis && !!onSelectYear
  const opacity = (d) => (clickable && selectedYear && d.key !== selectedYear ? 0.35 : d.immature ? 0.6 : 1)
  const click = (entry) => clickable && entry?.payload?.key && onSelectYear(entry.payload.key)

  return (
    <ResponsiveContainer width="100%" height={height}>
      <ComposedChart data={data} margin={{ top: 8, right: 8, bottom: 4, left: 0 }}>
        <CartesianGrid strokeDasharray="3 3" stroke="rgba(148,163,184,0.12)" vertical={false} />
        <XAxis dataKey="label" {...AXIS} interval={0} />
        <YAxis yAxisId="left" {...AXIS} width={56}
          tickFormatter={hasLeft ? formatShort : v => `%${Math.round(v * 100)}`} />
        {hasLeft && series.some(s => s.percent) && (
          <YAxis yAxisId="right" orientation="right" {...AXIS} width={44}
            tickFormatter={v => `%${Math.round(v * 100)}`} />
        )}
        <Tooltip cursor={{ fill: 'rgba(148,163,184,0.08)' }} content={<Tip series={series} yearAxis={clickable} />} />
        <Legend wrapperStyle={{ fontSize: 11, paddingTop: 8 }} iconType="circle" />
        {danger !== undefined && series.some(s => s.code === 'LOSS_RATIO') && (
          <ReferenceLine yAxisId={axisOf({ percent: true })} y={danger} stroke={COLORS[CLAIMS]} strokeDasharray="4 4" strokeOpacity={0.6} />
        )}
        {series.map(s => (s.line
          ? (
            <Line key={s.code} yAxisId={axisOf(s)} dataKey={s.code} name={s.name} stroke={s.color} strokeWidth={2}
              dot={{ r: 3 }} activeDot={{ r: 5 }} isAnimationActive={false} />
          ) : (
            <Bar key={s.code} yAxisId="left" dataKey={s.code} name={s.name} fill={s.color}
              stackId={stacked ? 'stack' : undefined} isAnimationActive={false}
              radius={stacked ? 0 : [3, 3, 0, 0]} cursor={clickable ? 'pointer' : 'default'} onClick={click}>
              {data.map(d => <Cell key={d.label} fillOpacity={opacity(d)} />)}
            </Bar>
          )))}
      </ComposedChart>
    </ResponsiveContainer>
  )
}
