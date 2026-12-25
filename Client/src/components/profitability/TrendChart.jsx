import { useState } from 'react'
import { HiAdjustments } from 'react-icons/hi'
import Card from '../ui/Card'
import ChartPlot from './ChartPlot'
import { chartModel } from './chartModel'
import ChartEditModal from './ChartEditModal'

/**
 * Ekrandaki grafik. Başlıkta "Grafiği düzenle" (sütunda ve çizgide ne
 * görüneceği, önizlemeli pencere) durur; Excel indir rapor üstünde Simülasyon'un yanındadır. Yıl ekseninde
 * bir yıla tıklamak kartları o yıla çevirir. Excel'deki grafik aynı ayarla çizilir.
 */
export default function TrendChart({ report, config, onChange, selectedYear, onSelectYear }) {
  const [editing, setEditing] = useState(false)
  const danger = report.measures.find(m => m.code === 'LOSS_RATIO')?.colorRule?.dangerAbove
  const model = chartModel(report, config)

  const actions = (
    <button type="button" onClick={() => setEditing(true)}
      className="flex items-center gap-1.5 px-2.5 py-1.5 rounded-lg text-xs font-semibold border border-slate-200 dark:border-white/10 text-slate-600 dark:text-slate-300 hover:border-slate-300">
      <HiAdjustments className="w-3.5 h-3.5" /> Grafiği düzenle
    </button>
  )

  return (
    <Card title={model.title} subtitle={`${model.subtitle}${model.fieldAxis ? '' : ' · bir yıla tıklayın'}`} actions={actions}>
      <ChartPlot model={model} danger={danger} selectedYear={selectedYear} onSelectYear={onSelectYear} />
      {editing && (
        <ChartEditModal report={report} config={config} danger={danger}
          onClose={() => setEditing(false)}
          onApply={(next) => { onChange(next); setEditing(false) }} />
      )}
    </Card>
  )
}
