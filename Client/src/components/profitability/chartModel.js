// Karlılık grafiğinin modeli: ayardan seriler, veri ve başlık. Ekrandaki grafik ve
// "Grafiği düzenle" önizlemesi ortak kullanır.
import { isImmatureYear, labelOf } from './format'
import { CLAIMS, TOP_COUNT, chartChoices, valueOf } from './chartConfig'

export const COLORS = {
  EARNED_PREMIUM: '#3B82F6', [CLAIMS]: '#F43F5E', PAID_LOSS: '#F97316', OUTSTANDING_LOSS: '#F59E0B',
  WRITTEN_PREMIUM: '#8B5CF6', LOSS_RATIO: '#10B981', FREQUENCY: '#6366F1',
}
const PALETTE = ['#0EA5E9', '#14B8A6', '#A855F7', '#EAB308', '#64748B', '#EC4899']
const colorOf = (code, i) => COLORS[code] ?? PALETTE[i % PALETTE.length]

/** Serinin rengi; ölçünün seçenekler içindeki yerine göre sabit (seçim değişince kaymaz). */
export function seriesColor(choices, code) {
  const all = [...choices.bars, ...choices.lines]
  return colorOf(code, Math.max(0, all.findIndex(s => s.code === code)))
}

/** Yatay eksen seçenekleri: zaman alanı ya da (zaman değilse) matrisin ilk satır alanı. */
export function axisOptions(report, config) {
  const seriesField = report.seriesField
  const firstField = report.groupFields[0]
  const canField = !!firstField && firstField.column !== seriesField?.column
  const fieldAxis = canField && config.x === firstField.column
  return {
    fieldAxis,
    firstField,
    options: [
      { column: null, label: seriesField?.displayName ?? 'Yıl', active: !fieldAxis },
      ...(canField ? [{ column: firstField.column, label: `${firstField.displayName} (ilk ${TOP_COUNT})`, active: fieldAxis }] : []),
    ],
  }
}

/** Ayardan grafiğin verisi, serileri, başlığı. Ekrandaki grafik ve pencere önizlemesi ortak. */
export function chartModel(report, config) {
  const choices = chartChoices(report.measures)
  const { fieldAxis, firstField } = axisOptions(report, config)
  const seriesField = report.seriesField

  const nodes = fieldAxis
    ? [...report.rows]
      .sort((a, b) => (b.values.EARNED_PREMIUM ?? -Infinity) - (a.values.EARNED_PREMIUM ?? -Infinity))
      .slice(0, TOP_COUNT)
    : report.series.filter(r => r.key !== null)

  const pick = (list, codes) => codes.map(c => list.find(x => x.code === c)).filter(Boolean)
  const bars = pick(choices.bars, config.bars).map(s => ({ ...s, line: false }))
  const lines = pick(choices.lines, config.lines).map(s => ({ ...s, line: true }))
  const series = [...bars, ...lines].map(s => ({ ...s, color: seriesColor(choices, s.code), percent: s.measure.format === 'Percent' }))

  return {
    fieldAxis,
    series,
    stacked: config.type === 'stack',
    data: nodes.map(n => ({
      key: n.key,
      label: labelOf(n.key),
      immature: !fieldAxis && isImmatureYear(n.key),
      ...Object.fromEntries(series.map(s => [s.code, valueOf(n, s.code)])),
    })),
    title: series.length ? series.map(s => s.name).join(', ') : 'Grafik',
    subtitle: fieldAxis
      ? `${firstField.displayName} · kazanılmış prime göre ilk ${TOP_COUNT}`
      : `${seriesField?.displayName ?? 'Yıl'} bazında`,
  }
}
