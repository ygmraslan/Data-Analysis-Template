import { FORMAT_LABEL, thresholdText } from '../measureUi'

// Ölçü düzenleme ekranının modeli: hesap türleri, seçimlerden formül kurma, ad kuralları.
// Formül sunucuya ölçü adlarıyla gider: BÖL([Ödenen hasar] + [Muallak hasar]; [Net prim]).

export const KINDS = [
  { value: 'ratio', label: 'Bölme', symbol: '÷' },
  { value: 'difference', label: 'Çıkarma', symbol: '−' },
  { value: 'sum', label: 'Toplama', symbol: '+' },
  { value: 'product', label: 'Çarpma', symbol: '×' },
  { value: 'custom', label: 'Serbest formül', symbol: '' },
]

// Pay, payda ve toplama listesindeki her terim: { name, op }. op ölçünün önündeki işlemdir
// (+, - ya da *); ilk terimde kullanılmaz. Çarpma önce yapılır: A − B × C = A − (B × C).
export const EMPTY_SELECTION = { num: [], den: [], a: '', b: '', items: [], formula: '' }

export const OPS = [
  { value: '+', symbol: '+', label: 'Topla' },
  { value: '-', symbol: '−', label: 'Çıkar' },
  { value: '*', symbol: '×', label: 'Çarp' },
]
export const OP_SYMBOL = Object.fromEntries(OPS.map(o => [o.value, o.symbol]))

const ref = (name) => `[${name}]`
const chain = (terms) => terms.map((t, i) => (i ? ` ${t.op} ` : '') + ref(t.name)).join('')
export const term = (name, op = '+') => ({ name, op })

/** Seçimlerden formül; seçim eksikse boş metin. */
export function buildFormula(kind, s) {
  switch (kind) {
    case 'ratio': return s.num.length && s.den.length ? `BÖL(${chain(s.num)}; ${chain(s.den)})` : ''
    case 'difference': return s.a && s.b ? `${ref(s.a)} - ${ref(s.b)}` : ''
    case 'product': return s.a && s.b ? `${ref(s.a)} * ${ref(s.b)}` : ''
    case 'sum': return s.items.length >= 2 ? chain(s.items) : ''
    case 'custom': return s.formula.trim()
    default: return ''
  }
}

/** Seçim eksikse ne yapılacağını söyleyen kısa metin; tamamsa null. */
export function missingText(kind, s) {
  switch (kind) {
    case 'ratio':
      if (!s.num.length) return 'Üste bölünecek ölçüyü ekleyin.'
      if (!s.den.length) return 'Alta bölen ölçüyü ekleyin.'
      return null
    case 'difference':
    case 'product':
      return s.a && s.b ? null : 'İki ölçüyü de seçin.'
    case 'sum':
      return s.items.length >= 2 ? null : 'En az iki ölçü ekleyin.'
    case 'custom':
      return s.formula.trim() ? null : 'Formülü yazın.'
    default:
      return 'Hesap türünü seçin.'
  }
}

// Sunucu kalıbındaki terimler; eski kalıpta yalnız adlar varsa hepsi toplamadır.
const termsOf = (terms, names) => (terms?.length ? terms.map(t => term(t.name, t.op)) : (names ?? []).map(n => term(n)))

/** Sunucunun formül kalıbından seçimler (var olan ölçüyü açarken); kalıp yoksa serbest formül. */
export function selectionFromTemplate(template, formula) {
  if (!template) return { kind: 'custom', selection: { ...EMPTY_SELECTION, formula: formula ?? '' } }
  return {
    kind: template.type,
    selection: {
      ...EMPTY_SELECTION,
      num: termsOf(template.numeratorTerms, template.numerator),
      den: termsOf(template.denominatorTerms, template.denominator),
      a: template.a ?? '',
      b: template.b ?? '',
      items: termsOf(template.itemTerms, template.items),
      formula: formula ?? '',
    },
  }
}

/** Bir türden diğerine geçerken seçili ölçüleri elden geldiğince taşır. */
export function convertSelection(from, to, s, formula) {
  const picked = from === 'ratio' ? [...s.num, ...s.den].map(t => t.name)
    : from === 'sum' ? s.items.map(t => t.name)
      : from === 'custom' ? []
        : [s.a, s.b].filter(Boolean)
  const next = { ...EMPTY_SELECTION, formula: to === 'custom' ? formula || s.formula : '' }
  if (to === 'ratio') { next.num = picked.slice(0, 1).map(n => term(n)); next.den = picked.slice(1, 2).map(n => term(n)) }
  if (to === 'sum') next.items = picked.map(n => term(n))
  if (to === 'difference' || to === 'product') { next.a = picked[0] ?? ''; next.b = picked[1] ?? '' }
  return next
}

const text = (terms) => terms.map((t, i) => (i ? ` ${OP_SYMBOL[t.op]} ` : '') + t.name).join('')
const group = (terms) => (terms.length > 1 ? `(${text(terms)})` : text(terms))

/** Seçimlerden ad önerisi; serbest formülde öneri yok. */
export function suggestName(kind, s) {
  switch (kind) {
    case 'ratio': return s.num.length && s.den.length ? `${group(s.num)} / ${group(s.den)}` : ''
    case 'difference': return s.a && s.b ? `${s.a} − ${s.b}` : ''
    case 'product': return s.a && s.b ? `${s.a} × ${s.b}` : ''
    case 'sum': return s.items.length >= 2 ? text(s.items) : ''
    default: return ''
  }
}

const fold = (s) => s.trim().toLocaleLowerCase('tr-TR')

/** Ad kuralları; sorun yoksa null. */
export function nameProblem(name, measures, selfId) {
  const n = name.trim()
  if (!n) return 'Ad boş olamaz.'
  if (n.length > 100) return 'Ad en fazla 100 karakter olabilir.'
  if (/[[\]{}]/.test(n)) return 'Adda [ ] { } kullanılamaz.'
  const clash = measures.find(m => m.measureId !== selfId && fold(m.name) === fold(n))
  return clash ? `"${clash.name}" adında bir ölçü zaten var.` : null
}

const lookText = (s) => `${FORMAT_LABEL[s.format] ?? s.format}, ${s.decimals === 0 ? 'ondalıksız' : `${s.decimals} ondalık`}`
const redText = (s) => (s.dangerAbove == null ? 'yok' : `${thresholdText(s.dangerAbove, s.format)}${s.format === 'Percent' ? '%' : ''} üstü`)

/** Yayındaki sürümden (before) bu hâle (after) neyin değiştiği: kısa satırlar. */
export function describeChanges(before, after) {
  if (!before) return []
  const lines = []
  if (before.name !== after.name) lines.push(`Ad: ${before.name} → ${after.name}`)
  if ((before.plain ?? '') !== (after.plain ?? '')) lines.push(`Hesap: ${before.plain} → ${after.plain}`)
  if (lookText(before) !== lookText(after)) lines.push(`Biçim: ${lookText(before)} → ${lookText(after)}`)
  if (redText(before) !== redText(after)) lines.push(`Kırmızı eşik: ${redText(before)} → ${redText(after)}`)
  if ((before.description ?? '') !== (after.description ?? '')) lines.push('Açıklama değişti')
  return lines
}
