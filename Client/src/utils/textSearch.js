// Açılır listelerdeki arama: Türkçe büyük/küçük harf (I/ı, İ/i) doğru eşleşir.
// "istanbul" → "İSTANBUL", "ıgdır" → "IĞDIR" bulunur.
const norm = (s) => String(s ?? '').toLocaleLowerCase('tr-TR')

/** term boşsa her şey eşleşir; birden fazla alan verilirse herhangi biri yeter. */
export function matchesSearch(term, ...fields) {
  const q = norm(term).trim()
  if (!q) return true
  return fields.some(f => norm(f).includes(q))
}

// Bu sayıdan az seçenekli listelerde arama kutusu gösterilmez (ör. ondalık basamak, + − ×).
export const SEARCH_MIN_OPTIONS = 7
