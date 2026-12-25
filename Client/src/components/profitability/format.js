// Karlılık Raporu sayı biçimleri. Ölçünün biçimi ve ondalık sayısı tanımdan gelir
// (Percent / Number / Currency); tutarlar Excel'deki gibi tam TL gösterilir.

const cache = new Map()

function formatter(style, decimals) {
  const key = `${style}:${decimals}`
  if (!cache.has(key)) {
    cache.set(key, new Intl.NumberFormat('tr-TR', {
      style: style === 'Percent' ? 'percent' : 'decimal',
      minimumFractionDigits: decimals,
      maximumFractionDigits: decimals,
    }))
  }
  return cache.get(key)
}

export const EMPTY = '—'

export function formatMeasure(value, measure) {
  if (value === null || value === undefined) return EMPTY
  return formatter(measure?.format ?? 'Number', measure?.decimals ?? 0).format(value)
}

// Kısa tutar: grafik ekseni ve kartlar için (1,5 Mr, 250 Mn, 10 B).
export function formatShort(value) {
  if (value === null || value === undefined) return EMPTY
  const abs = Math.abs(value)
  const f = (n, d) => n.toLocaleString('tr-TR', { maximumFractionDigits: d })
  if (abs >= 1e9) return `${f(value / 1e9, 2)} Mr`
  if (abs >= 1e6) return `${f(value / 1e6, 0)} Mn`
  if (abs >= 1e3) return `${f(value / 1e3, 0)} B`
  return f(value, 0)
}

// Değişim: oranlarda puan farkı, diğerlerinde yüzde değişim.
export function change(current, previous, isPercent) {
  if (current === null || current === undefined || previous === null || previous === undefined) return null
  if (isPercent) return (current - previous) * 100
  if (previous === 0) return null
  return ((current - previous) / Math.abs(previous)) * 100
}

export function formatChange(value, isPercent) {
  if (value === null) return EMPTY
  const sign = value > 0 ? '+' : value < 0 ? '−' : ''
  const abs = Math.abs(value).toLocaleString('tr-TR', { minimumFractionDigits: isPercent ? 2 : 1, maximumFractionDigits: isPercent ? 2 : 1 })
  return isPercent ? `${sign}${abs} puan` : `${sign}%${abs}`
}

export const BLANK_LABEL = '(Boş)'
export const labelOf = (key) => (key === null || key === undefined ? BLANK_LABEL : key)

export function formatDateTime(iso) {
  if (!iso) return ''
  return new Date(iso).toLocaleString('tr-TR', { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit' })
}

export function formatTime(iso) {
  if (!iso) return ''
  return new Date(iso).toLocaleTimeString('tr-TR', { hour: '2-digit', minute: '2-digit' })
}

// İçinde bulunulan yıl hasarları henüz gelişmediği için "olgunlaşmamış" sayılır.
export const isImmatureYear = (key) => Number(key) >= new Date().getFullYear()

// Yıl etiketi: içinde bulunulan yıl "devam ediyor", sonraki yıllar (ileri başlangıçlı
// poliçeler) "ileri tarihli"; tamamlanmış yıl için boş.
export function yearNote(key) {
  const n = Number(key), now = new Date().getFullYear()
  return n > now ? 'ileri tarihli' : n === now ? 'devam ediyor' : ''
}

// Yılın bulunma eki: 2025'te, 2026'da, 2020'de.
const UNITS = ['', "'de", "'de", "'te", "'te", "'te", "'da", "'de", "'de", "'da"]
const TENS = ['', "'da", "'de", "'da", "'ta", "'de", "'ta", "'te", "'de", "'da"]
export function inYear(year) {
  const n = Number(year)
  const unit = n % 10
  const ten = Math.floor(n / 10) % 10
  return `${year}${unit ? UNITS[unit] : ten ? TENS[ten] : "'de"}`
}
