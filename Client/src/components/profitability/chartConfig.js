// Grafik ayarı. Sunucudaki
// ReportChartOptions ile aynı biçim; Excel'deki grafik de bu ayarla çizilir.

/** Ödenen + muallak hasar: ölçü değil, grafikte hazır seri. */
export const CLAIMS = '@HASAR'
export const TOP_COUNT = 10

export const CHART_TYPES = [
  { value: 'combo', label: 'Sütun + çizgi' },
  { value: 'bar', label: 'Yalnız sütun' },
  { value: 'stack', label: 'Üst üste sütun' },
  { value: 'line', label: 'Yalnız çizgi' },
]

export const DEFAULT_CHART = { type: 'combo', bars: ['EARNED_PREMIUM', CLAIMS], lines: ['LOSS_RATIO'], x: null }

const isPercent = (m) => m.format === 'Percent'

/**
 * Seçilebilir seriler: sütunlar tutar/adet ölçüleri (sol eksen), çizgiler oranlar
 * (sağ eksen). Hasar toplamı, ödenen ve muallak hasar raporda varsa eklenir.
 */
export function chartChoices(measures) {
  const inReport = measures.filter(m => m.inReport).sort((a, b) => a.sortOrder - b.sortOrder)
  const has = (code) => measures.some(m => m.code === code)
  const bars = inReport.filter(m => !isPercent(m)).map(m => ({ code: m.code, name: m.name, measure: m }))
  if (has('PAID_LOSS') && has('OUTSTANDING_LOSS')) {
    const at = bars.findIndex(b => b.code === 'EARNED_PREMIUM') + 1
    bars.splice(at, 0, { code: CLAIMS, name: 'Hasar (ödenen + muallak)', measure: { format: 'Number', decimals: 0 } })
  }
  const lines = inReport.filter(isPercent).map(m => ({ code: m.code, name: m.name, measure: m }))
  return { bars, lines }
}

/**
 * Tür seçilmez, seçimden çıkar: sütun ve çizgi varsa karma, yalnız biri varsa o;
 * üst üste dizilişte çizgi de olabilir.
 */
export function chartType(bars, lines, stacked) {
  if (bars.length && stacked) return 'stack'
  if (bars.length && lines.length) return 'combo'
  if (bars.length) return 'bar'
  if (lines.length) return 'line'
  return 'combo'
}

/** Pencerede seçilenden grafik ayarı. */
export const makeChart = ({ bars, lines, stacked, x }) => ({ type: chartType(bars, lines, stacked), bars, lines, x })

/**
 * Kayıtlı ya da gelen ayarı bilinen değerlere indirger; null varsayılandır.
 * Eski görünümlerde "Yalnız sütun" çizgileri, "Yalnız çizgi" sütunları göstermezdi.
 */
export function normalizeChart(chart, choices) {
  if (!chart || typeof chart !== 'object') return null
  const known = (list, codes) => (Array.isArray(codes) ? codes.filter(c => list.some(x => x.code === c)) : [])
  const type = CHART_TYPES.some(t => t.value === chart.type) ? chart.type : DEFAULT_CHART.type
  return makeChart({
    bars: type === 'line' ? [] : known(choices.bars, chart.bars),
    lines: type === 'bar' ? [] : known(choices.lines, chart.lines),
    stacked: type === 'stack',
    x: typeof chart.x === 'string' ? chart.x : null,
  })
}

/** Sunucuya giden biçim (ReportChartOptions). */
export const toRequestChart = (chart) => ({
  type: chart.type, bars: chart.bars, lines: chart.lines, xColumn: chart.x,
})

export const valueOf = (node, code) =>
  code === CLAIMS
    ? (node.values.PAID_LOSS ?? 0) + (node.values.OUTSTANDING_LOSS ?? 0)
    : node.values[code] ?? null

export function sameChart(a, b) {
  const key = (c) => JSON.stringify(c ?? DEFAULT_CHART)
  return key(a) === key(b)
}
