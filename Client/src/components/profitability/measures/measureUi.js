export const FORMAT_OPTIONS = [
  { value: 'Percent', label: 'Yüzde (%)' },
  { value: 'Currency', label: 'Tutar (₺)' },
  { value: 'Number', label: 'Sayı' },
]

export const FORMAT_LABEL = Object.fromEntries(FORMAT_OPTIONS.map(o => [o.value, o.label]))

export const DECIMAL_OPTIONS = [0, 1, 2, 3, 4, 5, 6].map(n => ({ value: n, label: n === 0 ? 'Ondalıksız' : `${n} ondalık` }))

export const KIND_LABEL = { Temel: 'Temel', Hesaplanan: 'Hesaplanan' }

/** Sürüm durumları (sunucudaki MeasureVersionInfo.State). */
export const STATE = {
  Current: { label: 'Yayında', className: 'bg-emerald-100 text-emerald-700 dark:bg-emerald-500/20 dark:text-emerald-200' },
  Draft: { label: 'Taslak', className: 'bg-amber-100 text-amber-800 dark:bg-amber-500/20 dark:text-amber-200' },
  Previous: { label: 'Önceki sürüm', className: 'bg-slate-100 text-slate-600 dark:bg-white/10 dark:text-slate-300' },
  Discarded: { label: 'Yayınlanmadı', className: 'bg-slate-100 text-slate-400 dark:bg-white/5 dark:text-slate-500' },
}

export const errorText = (err, fallback) =>
  err?.response?.data?.message || err?.friendlyMessage || fallback

/**
 * Kırmızı eşik ekranda biçime göre yazılır: yüzde ölçüde "100" = %100 = 1,0.
 * Boş metin → null (renk kuralı yok); geçersiz → NaN.
 */
export function parseThreshold(text, format) {
  const t = String(text ?? '').trim().replace('%', '').replace(/\./g, '').replace(',', '.')
  if (t === '') return null
  const n = Number(t)
  if (!Number.isFinite(n)) return NaN
  return format === 'Percent' ? n / 100 : n
}

export function thresholdText(value, format) {
  if (value === null || value === undefined) return ''
  const n = format === 'Percent' ? value * 100 : value
  return n.toLocaleString('tr-TR', { maximumFractionDigits: 6, useGrouping: false })
}

/** Ölçünün (ya da sürümün) nasıl hesaplandığı tek satırda: "(Ödenen hasar + Muallak hasar) ÷ Net prim". */
export function calcText(m) {
  if (m.kind === 'Temel') return `Kaynak: ${m.sourceField ?? m.name}`
  return m.explanation?.plain ?? m.displayExpression ?? ''
}
