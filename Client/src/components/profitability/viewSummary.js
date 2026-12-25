import { BLANK_LABEL } from './format'
import { DEFAULT_ROW_FIELDS, rowFieldsOf } from './useProfitabilityReport'
import { CHART_TYPES, DEFAULT_CHART, chartChoices } from './chartConfig'

const MAX_VALUES = 3

const valueText = (values) => {
  const shown = values.slice(0, MAX_VALUES).map(v => v ?? BLANK_LABEL).join(', ')
  return values.length > MAX_VALUES ? `${shown} +${values.length - MAX_VALUES}` : shown
}

/**
 * Görünüm kurulumunun okunur özeti: kaydetme penceresinde "ne kaydedilecek",
 * sekmenin ipucunda ve yönetim penceresinde "bu görünüm ne" sorusunun cevabı.
 * lines: [{ label, value, exclude }], short: tek satırlık özet.
 */
export function summarizeView(state, definition) {
  const filterDefs = definition?.filters ?? []
  const fieldDefs = definition?.groupableFields ?? []
  const nameOf = (column) =>
    filterDefs.find(f => f.column === column)?.displayName
    ?? fieldDefs.find(f => f.column === column)?.displayName
    ?? column
  const requiredCols = new Set(filterDefs.filter(f => f.isRequired).map(f => f.column))

  const entries = Object.entries(state?.filters ?? {}).filter(([, f]) => f?.values?.length > 0)
  // Zorunlu filtre (ürün grubu) önce, diğerleri tanımdaki sırayla.
  const order = (c) => (requiredCols.has(c) ? -1 : filterDefs.findIndex(f => f.column === c))
  entries.sort(([a], [b]) => order(a) - order(b))

  const lines = entries.map(([column, f]) => ({
    label: f.exclude ? `${nameOf(column)} (hariç)` : nameOf(column),
    value: valueText(f.values),
    exclude: !!f.exclude,
  }))

  const fields = rowFieldsOf(state)
  const fieldsText = fields.map(nameOf).join(' › ')
  const customFields = fields.join('|') !== DEFAULT_ROW_FIELDS.join('|')
  lines.push({ label: 'Satır alanları', value: fieldsText })

  const total = (definition?.measures ?? []).filter(m => m.inReport).length
  lines.push({
    label: 'Sütunlar',
    value: state?.columns ? `${state.columns.length} / ${total} sütun` : 'Varsayılan sütunlar',
  })

  const chart = state?.chart ?? DEFAULT_CHART
  const choices = chartChoices(definition?.measures ?? [])
  const names = (list, codes) => (codes ?? []).map(c => list.find(x => x.code === c)?.name).filter(Boolean)
  const type = CHART_TYPES.find(t => t.value === chart.type) ?? CHART_TYPES[0]
  const shown = [...names(choices.bars, chart.bars), ...names(choices.lines, chart.lines)]
  const axis = chart.x ? ` · ${nameOf(chart.x)} ekseni` : ''
  lines.push({ label: 'Grafik', value: `${type.label}${axis}: ${shown.join(', ') || 'ölçü yok'}` })


  const required = entries.filter(([c]) => requiredCols.has(c)).map(([, f]) => valueText(f.values))
  const others = entries.length - required.length
  const shortParts = [
    ...required,
    others > 0 ? `${others} filtre` : null,
    customFields ? `${fieldsText} kırılımı` : null,
  ].filter(Boolean)

  return { lines, short: shortParts.join(' · ') || 'Filtre yok' }
}

/** Kaydetme penceresinde önerilen ad: "KASKO · Yakıt tipi" gibi. */
export function suggestViewName(state, definition) {
  const { short } = summarizeView(state, definition)
  return short.replace(/ kırılımı$/, '').slice(0, 100)
}
