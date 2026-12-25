import { useState } from 'react'
import Card from '../ui/Card'
import AlertMessage from '../ui/AlertMessage'
import { SingleDropdown } from '../customSegment/Dropdown'
import { KPI_CARDS } from './kpiConfig'
import { change, formatChange, formatMeasure, inYear, isImmatureYear, yearNote } from './format'

function tone(delta, upIsBad) {
  if (delta === null || Math.abs(delta) < 0.005) return 'text-slate-500 bg-slate-100 dark:bg-white/8 dark:text-slate-300'
  const bad = upIsBad ? delta > 0 : delta < 0
  return bad
    ? 'text-red-600 bg-red-50 dark:bg-red-500/15 dark:text-red-300'
    : 'text-emerald-600 bg-emerald-50 dark:bg-emerald-500/15 dark:text-emerald-300'
}

function Kpi({ measure, current, previous, previousYear, compare, upIsBad, danger }) {
  const isPercent = measure.format === 'Percent'
  const delta = change(current, previous, isPercent)

  return (
    <Card className={danger ? 'border-red-200 dark:border-red-500/25' : ''}>
      <p className="text-[11px] font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wide" title={measure.displayExpression}>
        {measure.name}
      </p>
      <p className={`mt-2 text-2xl font-bold tabular-nums ${danger ? 'text-red-500' : 'text-slate-900 dark:text-white'}`}>
        {formatMeasure(current, measure)}
      </p>
      {compare && (
        <div className="mt-2 flex items-center gap-2 text-[11px]">
          <span className={`px-1.5 py-0.5 rounded font-semibold tabular-nums ${tone(delta, upIsBad)}`}>
            {formatChange(delta, isPercent)}
          </span>
          <span className="text-slate-400 dark:text-slate-500 tabular-nums">
            {previousYear}: {formatMeasure(previous, measure)}
          </span>
        </div>
      )}
    </Card>
  )
}

const pct = (a, b) => change(a, b, false)

function Commentary({ year, cur, prev }) {
  const claim = pct(cur.SEVERITY, prev.SEVERITY)
  const premium = pct(cur.AVG_EARNED_PREMIUM, prev.AVG_EARNED_PREMIUM)
  if (claim === null || premium === null) return null

  const dir = (v) => (v >= 0 ? 'arttı' : 'azaldı')
  const abs = (v) => `%${Math.abs(v).toLocaleString('tr-TR', { maximumFractionDigits: 1 })}`
  const gap = claim - premium
  const verdict = Math.abs(gap) < 1
    ? 'Hasar ve prim birlikte hareket etti.'
    : gap > 0
      ? 'Hasar primden hızlı arttı; H/P bu yüzden yükseliyor.'
      : 'Prim hasardan hızlı arttı; H/P bu yüzden iyileşiyor.'

  return (
    <p className="text-sm text-slate-600 dark:text-slate-300">
      {inYear(year)} ortalama hasar {abs(claim)} {dir(claim)}, ortalama kazanılmış prim {abs(premium)} {dir(premium)}. {verdict}
    </p>
  )
}

function Decomposition({ measures, year, previousYear, cur, prev, compare }) {
  const rows = [
    { code: 'FREQUENCY', op: '' },
    { code: 'SEVERITY', op: '×' },
    { code: 'RISK_PREMIUM', op: '=' },
    { code: 'AVG_EARNED_PREMIUM', op: '÷' },
    { code: 'LOSS_RATIO', op: '=' },
  ]

  return (
    <div className="mt-3 overflow-x-auto">
      <table className="text-xs tabular-nums">
        <thead>
          <tr className="text-slate-400 dark:text-slate-500">
            <th className="w-6" />
            <th className="text-left font-semibold pr-6 py-1">Gösterge</th>
            {compare && <th className="text-right font-semibold px-4">{previousYear}</th>}
            <th className="text-right font-semibold px-4">{year}</th>
            {compare && <th className="text-right font-semibold pl-4">Değişim</th>}
          </tr>
        </thead>
        <tbody>
          {rows.map(r => {
            const m = measures[r.code]
            if (!m) return null
            const isPercent = m.format === 'Percent'
            const strong = r.op === '='
            return (
              <tr key={r.code} className={strong ? 'border-t border-slate-200 dark:border-white/10 font-semibold text-slate-800 dark:text-white' : 'text-slate-600 dark:text-slate-300'}>
                <td className="text-slate-400 text-center">{r.op}</td>
                <td className="pr-6 py-1" title={m.displayExpression}>{m.name}</td>
                {compare && <td className="text-right px-4">{formatMeasure(prev[r.code], m)}</td>}
                <td className="text-right px-4">{formatMeasure(cur[r.code], m)}</td>
                {compare && (
                  <td className="text-right pl-4">{formatChange(change(cur[r.code], prev[r.code], isPercent), isPercent)}</td>
                )}
              </tr>
            )
          })}
        </tbody>
      </table>
      <p className="mt-2 text-[11px] text-slate-400 dark:text-slate-500">
        Hasar/Prim, risk priminin (frekans × ortalama hasar) ortalama kazanılmış prime oranıdır.
      </p>
    </div>
  )
}

/**
 * Seçili yılın dört göstergesi. Varsayılan en son yıldır; içinde bulunulan yıl
 * "henüz tamamlanmadı" uyarısıyla gösterilir. Önceki yılla kıyas isteğe bağlıdır.
 */
export default function KpiCards({ report, year, onYearChange }) {
  const [compare, setCompare] = useState(false)
  const [showHow, setShowHow] = useState(false)

  const row = report?.series.find(r => r.key === year)
  if (!row) return null

  const years = report.series.map(r => r.key).filter(k => k !== null)
  const previousYear = String(Number(year) - 1)
  const prevRow = report.series.find(r => r.key === previousYear)
  const canCompare = !!prevRow
  const comparing = compare && canCompare

  const cur = row.values
  const prev = prevRow?.values ?? {}
  const measures = Object.fromEntries(report.measures.map(m => [m.code, m]))
  const hpRule = measures.LOSS_RATIO?.colorRule
  const immature = isImmatureYear(year)

  return (
    <div className="space-y-3">
      <div className="flex flex-wrap items-center gap-x-4 gap-y-2">
        <div className="flex items-center gap-2 text-xs font-semibold text-slate-500 dark:text-slate-400">
          Yıl
          <div className="w-44">
            <SingleDropdown
              value={year}
              options={[...years].reverse().map(y => ({ value: y, label: yearNote(y) ? `${y} (${yearNote(y)})` : y }))}
              onChange={onYearChange} />
          </div>
        </div>

        <label className={`flex items-center gap-2 text-xs select-none ${canCompare ? 'cursor-pointer text-slate-600 dark:text-slate-300' : 'opacity-40 cursor-not-allowed text-slate-400'}`}
          title={canCompare ? undefined : `${previousYear} verisi yok`}>
          <button type="button" role="switch" aria-checked={comparing} disabled={!canCompare}
            onClick={() => setCompare(c => !c)}
            className={`relative w-8 h-4.5 rounded-full transition-colors ${comparing ? 'bg-emerald-500' : 'bg-slate-300 dark:bg-white/20'}`}>
            <span className={`absolute top-0.5 left-0.5 w-3.5 h-3.5 rounded-full bg-white shadow transition-transform ${comparing ? 'translate-x-3.5' : ''}`} />
          </button>
          {previousYear} ile kıyasla
        </label>

        <button type="button" onClick={() => setShowHow(s => !s)}
          className="text-xs font-semibold text-emerald-600 dark:text-emerald-400 hover:underline">
          {showHow ? 'Hesaplamayı gizle' : 'Nasıl hesaplandı ›'}
        </button>
      </div>

      {immature && (
        <AlertMessage type="warning"
          message={`${year} henüz tamamlanmadı: yılın kalan aylarının primi ve gelişecek hasarlar yansımadığı için değerler kesinleşmemiştir.${comparing ? ` ${previousYear} ile kıyas, tam bir yılla kısmi bir yılı karşılaştırır.` : ''}`} />
      )}

      <div className="grid grid-cols-2 xl:grid-cols-4 gap-3">
        {KPI_CARDS.filter(c => measures[c.code]).map(c => (
          <Kpi key={c.code}
            measure={measures[c.code]}
            current={cur[c.code]}
            previous={prev[c.code]}
            previousYear={previousYear}
            compare={comparing}
            upIsBad={c.upIsBad}
            danger={c.code === 'LOSS_RATIO' && hpRule?.dangerAbove !== undefined && cur[c.code] > hpRule.dangerAbove} />
        ))}
      </div>

      {comparing && <Commentary year={year} cur={cur} prev={prev} />}

      {showHow && (
        <Decomposition measures={measures} year={year} previousYear={previousYear} cur={cur} prev={prev} compare={comparing} />
      )}
    </div>
  )
}
