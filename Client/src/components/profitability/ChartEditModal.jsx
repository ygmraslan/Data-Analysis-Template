import { useState } from 'react'
import ViewModal, { btnGhost, btnPrimary } from './ViewModal'
import MeasurePicker from './MeasurePicker'
import ChartPlot from './ChartPlot'
import { axisOptions, chartModel, seriesColor } from './chartModel'
import { CLAIMS, DEFAULT_CHART, chartChoices, makeChart } from './chartConfig'

function Segment({ options, value, onChange, label }) {
  return (
    <div className="inline-flex rounded-lg bg-slate-100 dark:bg-white/10 p-0.5" role="radiogroup" aria-label={label}>
      {options.map(o => (
        <button key={String(o.value)} type="button" role="radio" aria-checked={value === o.value} onClick={() => onChange(o.value)}
          className={`px-2.5 py-1 rounded-md text-[11px] font-semibold transition-colors ${value === o.value
            ? 'bg-white dark:bg-white/20 text-slate-800 dark:text-white shadow-sm'
            : 'text-slate-500 dark:text-slate-300 hover:text-slate-700'}`}>
          {o.label}
        </button>
      ))}
    </div>
  )
}

/**
 * "Grafiği düzenle" penceresi: üstte iki aramalı seçici (sütunda ne görünsün:
 * tutarlar; çizgide ne görünsün: oranlar), altında uyarılar ve önizleme.
 * Uygula ile rapora ve Excel'e geçer.
 */
export default function ChartEditModal({ report, config, danger, onApply, onClose }) {
  const choices = chartChoices(report.measures)
  const [bars, setBars] = useState(config.bars)
  const [lines, setLines] = useState(config.lines)
  const [stacked, setStacked] = useState(config.type === 'stack')
  const [x, setX] = useState(config.x)

  const draft = makeChart({ bars, lines, stacked, x })
  const model = chartModel(report, draft)
  const axes = axisOptions(report, draft)

  const reset = () => {
    setBars(DEFAULT_CHART.bars.filter(c => choices.bars.some(b => b.code === c)))
    setLines(DEFAULT_CHART.lines.filter(c => choices.lines.some(l => l.code === c)))
    setStacked(false)
    setX(null)
  }

  const warnings = []
  if (stacked && bars.includes(CLAIMS) && (bars.includes('PAID_LOSS') || bars.includes('OUTSTANDING_LOSS')))
    warnings.push('Üst üste dizilişte Hasar (ödenen + muallak) ile Ödenen ya da Muallak hasar birlikte seçilince aynı tutar iki kez sayılır.')
  if (bars.length + lines.length === 0) warnings.push('Grafik boş kalmasın: sütunda ya da çizgide en az bir ölçü seçin.')

  const option = (s, unit) => ({ code: s.code, name: s.name, color: seriesColor(choices, s.code), hint: unit(s) })
  const barOptions = choices.bars.map(s => option(s, b => (b.code === CLAIMS || b.measure.format === 'Currency' ? '₺' : 'adet')))
  const lineOptions = choices.lines.map(s => option(s, () => '%'))

  return (
    <ViewModal open onClose={onClose} width="max-w-4xl"
      title="Grafiği düzenle"
      subtitle="Seçtikçe önizleme değişir; Uygula deyince rapora ve Excel'e geçer."
      footer={<>
        <button type="button" onClick={reset} className={`${btnGhost} mr-auto`}>Varsayılana dön</button>
        <button type="button" onClick={onClose} className={btnGhost}>Vazgeç</button>
        <button type="button" onClick={() => onApply(draft)} disabled={bars.length + lines.length === 0} className={btnPrimary}>Uygula</button>
      </>}>
      <div className="grid gap-4 sm:grid-cols-2">
        <div>
          <MeasurePicker label="Sütunda ne görünsün?" description="Değerler (tutar, adet) · sol eksen"
            options={barOptions} value={bars} onChange={setBars} placeholder="Sütun yok" />
          {bars.length > 1 && (
            <div className="mt-2 flex items-center gap-2">
              <span className="text-[11px] text-slate-400">Diziliş</span>
              <Segment label="Sütunların dizilişi" value={stacked} onChange={setStacked}
                options={[{ value: false, label: 'Yan yana' }, { value: true, label: 'Üst üste' }]} />
            </div>
          )}
        </div>
        <MeasurePicker label="Çizgide ne görünsün?" description="Oranlar (%) · sağ eksen"
          options={lineOptions} value={lines} onChange={setLines} placeholder="Çizgi yok" />
      </div>

      {warnings.length > 0 && (
        <div className="mt-3 space-y-1 rounded-lg border border-amber-200 dark:border-amber-500/30 bg-amber-50 dark:bg-amber-500/10 px-3 py-2">
          {warnings.map(w => <p key={w} className="text-xs text-amber-800 dark:text-amber-200">{w}</p>)}
        </div>
      )}

      <div className="mt-5 rounded-xl border border-slate-200 dark:border-white/10 px-4 pt-3 pb-2">
        <div className="flex flex-wrap items-start justify-between gap-2 mb-2">
          <div className="min-w-0">
            <p className="text-[11px] font-semibold text-slate-400 uppercase tracking-wide">Önizleme</p>
            <p className="text-xs text-slate-500 dark:text-slate-400 truncate">{model.title} · {model.subtitle}</p>
          </div>
          {axes.options.length > 1 && (
            <div className="flex items-center gap-2">
              <span className="text-[11px] text-slate-400">Yatay eksen</span>
              <Segment label="Yatay eksen" value={axes.fieldAxis ? axes.firstField.column : null} onChange={setX}
                options={axes.options.map(o => ({ value: o.column, label: o.label }))} />
            </div>
          )}
        </div>
        <ChartPlot model={model} danger={danger} height={320} />
      </div>
    </ViewModal>
  )
}
