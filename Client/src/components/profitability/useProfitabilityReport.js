import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import {
  getProfitabilityDefinition,
  getProfitabilityValues,
  runProfitabilityReport,
} from '../../api/profitabilityApi'

// Zaman serisi alanı: grafik, kartlar ve yıl seçimi buna göredir. Satır alanları
// (matrisin kırılımları) kullanıcı seçimidir; varsayılan yalnız poliçe yılıdır.
export const YEAR_COLUMN = 'YEAR'
export const DEFAULT_ROW_FIELDS = [YEAR_COLUMN]

// Eski görünümler { drillField } saklıyordu: yıl › alt kırılım.
export const rowFieldsOf = (state) =>
  Array.isArray(state?.rowFields) && state.rowFields.length > 0
    ? state.rowFields
    : state?.drillField ? [YEAR_COLUMN, state.drillField] : DEFAULT_ROW_FIELDS

const errorText = (err, fallback) =>
  err?.response?.data?.message || err?.friendlyMessage || fallback

// { [column]: { values: [...], exclude } } → API filtre listesi
export function toRequestFilters(filters) {
  return Object.entries(filters)
    .filter(([, f]) => f.values.length > 0)
    .map(([column, f]) => ({ column, values: f.values, exclude: f.exclude }))
}

const sameFilters = (a, b) =>
  JSON.stringify(toRequestFilters(a).sort((x, y) => x.column.localeCompare(y.column)))
  === JSON.stringify(toRequestFilters(b).sort((x, y) => x.column.localeCompare(y.column)))

/**
 * Karlılık Raporu sayfasının durumu. Filtreler önce taslakta değişir, "Uygula"
 * ile rapor çalışır. Satır
 * eylemleri (sadece bunu göster / hariç tut), yıl seçimi ve satır alanları ise
 * doğrudan uygulanır.
 */
export function useProfitabilityReport() {
  const [definition, setDefinition] = useState(null)
  const [definitionError, setDefinitionError] = useState('')

  const [draft, setDraft] = useState({})
  const [applied, setApplied] = useState(null) // null: henüz hiç uygulanmadı
  const [rowFields, setRowFields] = useState(DEFAULT_ROW_FIELDS)

  const [report, setReport] = useState(null)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState('')
  const [selectedYear, setSelectedYear] = useState(null)
  // İlk açılışta otomatik eklenen yıl filtresi (ileri yıllar hariç). Kullanıcının
  // seçimi değildir: kayıtlı görünüme yazılmaz, yeniden açılınca yine eklenir.
  const [autoYears, setAutoYears] = useState(null)

  const abort = useRef(null)

  useEffect(() => {
    const controller = new AbortController()
    getProfitabilityDefinition(controller.signal)
      .then(res => setDefinition(res.data.value))
      .catch(err => {
        if (controller.signal.aborted) return
        setDefinitionError(errorText(err, 'Rapor tanımı yüklenemedi.'))
      })
    return () => controller.abort()
  }, [])

  const run = useCallback((filters, groupBy, forceRefresh = false) => {
    abort.current?.abort()
    const controller = new AbortController()
    abort.current = controller

    setLoading(true)
    setError('')

    runProfitabilityReport({ filters: toRequestFilters(filters), groupBy, forceRefresh }, controller.signal)
      .then(res => {
        if (controller.signal.aborted) return
        const view = res.data.value
        setReport(view)
        setSelectedYear(prev => pickYear(view, prev))
        setLoading(false)
      })
      .catch(err => {
        if (controller.signal.aborted || err.code === 'ERR_CANCELED') return
        setError(errorText(err, 'Rapor hesaplanamadı.'))
        setLoading(false)
      })
  }, [])

  useEffect(() => () => abort.current?.abort(), [])

  const requiredMissing = useMemo(
    () => (definition?.filters ?? [])
      .filter(f => f.isRequired)
      .filter(f => !(draft[f.column]?.values.length > 0) || draft[f.column]?.exclude)
      .map(f => f.displayName),
    [definition, draft],
  )

  const pending = applied === null
    ? toRequestFilters(draft).length > 0
    : !sameFilters(draft, applied)

  const seriesColumn = definition?.seriesColumn ?? YEAR_COLUMN

  // İçinde bulunulan yıldan sonraki poliçe yılları (ileri başlangıçlı poliçeler)
  // listede durur ama ilk açılışta seçili gelmez. Yıl seçimi zaten varsa dokunulmaz.
  const withDefaultYears = async (filters) => {
    setAutoYears(null)
    if (filters[seriesColumn]) return filters
    try {
      const required = new Set((definition?.filters ?? []).filter(f => f.isRequired).map(f => f.column))
      const res = await getProfitabilityValues(seriesColumn,
        toRequestFilters(Object.fromEntries(Object.entries(filters).filter(([c]) => required.has(c)))))
      const thisYear = new Date().getFullYear()
      const future = (res.data.value.values ?? []).filter(v => v !== null && Number(v) > thisYear)
      if (future.length === 0) return filters
      const auto = { values: future, exclude: true }
      setAutoYears(auto)
      return { ...filters, [seriesColumn]: auto }
    } catch {
      return filters
    }
  }

  // Filtreleri taslağa ve uygulanana yazıp raporu çalıştırır; ilk açılışta
  // (ve kayıtlı görünüm açılınca) varsayılan yıl seçimi eklenir.
  const start = async (filters, fields) => {
    abort.current?.abort()
    setLoading(true)
    const next = await withDefaultYears(filters)
    setDraft(next)
    setApplied(next)
    run(next, fields)
  }

  const apply = () => {
    if (requiredMissing.length > 0) return
    if (applied === null) { start(draft, rowFields); return }
    setApplied(draft)
    run(draft, rowFields)
  }

  // Değer seçilmeden "Hariç tut" seçilebilsin diye değersiz ama hariç modundaki
  // filtre taslakta tutulur; değer seçilmedikçe sorguya girmez (toRequestFilters).
  const isEmpty = (f) => !f || (f.values.length === 0 && !f.exclude)

  const setFilter = (column, next) =>
    setDraft(d => {
      const copy = { ...d }
      if (isEmpty(next)) delete copy[column]
      else copy[column] = next
      return copy
    })

  // Zorunlu filtre (ürün grubu) değişince ona bağlı değer listeleri değişir;
  // diğer seçimler korunur, kullanıcı gerekirse temizler.
  const clearDraft = () =>
    setDraft(d => Object.fromEntries(
      Object.entries(d).filter(([column]) =>
        definition?.filters.some(f => f.column === column && f.isRequired)),
    ))

  // Satır eylemi: filtreyi hemen uygula (taslak da aynı olur).
  const applyNow = (column, next) => {
    const base = { ...(applied ?? draft) }
    if (isEmpty(next)) delete base[column]
    else base[column] = next
    setDraft(base)
    setApplied(base)
    run(base, rowFields)
  }

  // Satır alanları değişince rapor hemen yeniden çalışır (taslaktaki filtreler değil,
  // uygulanmış olanlarla).
  const changeRowFields = (fields) => {
    const next = fields.length > 0 ? fields : DEFAULT_ROW_FIELDS
    setRowFields(next)
    if (applied) run(applied, next)
  }

  const refresh = () => applied && run(applied, rowFields, true)

  // Kayıtlı görünümü aç: filtreler taslağa ve uygulanana yazılır, rapor hemen
  // çalışır. Tanımda artık olmayan filtre/kırılım sessizce atlanır; kaç tanesinin
  // atlandığı döner ki ekran kullanıcıya söyleyebilsin.
  const loadView = (filters, fields) => {
    // Yıl seçimi rapor filtresi değildir ama filtre olarak saklanır.
    const known = new Set([...(definition?.filters ?? []).map(f => f.column), YEAR_COLUMN])
    const knownFields = new Set((definition?.groupableFields ?? []).map(f => f.column))
    const next = {}
    let dropped = 0
    for (const [column, f] of Object.entries(filters ?? {})) {
      if (known.has(column) && Array.isArray(f?.values)) next[column] = { values: f.values, exclude: !!f.exclude }
      else dropped++
    }
    const wanted = [...new Set(fields ?? [])]
    const kept = wanted.filter(c => knownFields.has(c)).slice(0, definition?.maxRowFields || 3)
    dropped += wanted.length - kept.length
    const nextFields = kept.length > 0 ? kept : DEFAULT_ROW_FIELDS

    setDraft(next)
    setRowFields(nextFields)
    const missing = (definition?.filters ?? []).some(f => f.isRequired && !(next[f.column]?.values.length > 0))
    if (missing) {
      setApplied(null)
    } else {
      start(next, nextFields)
    }
    return dropped
  }

  return {
    definition, definitionError,
    draft, applied, setFilter, clearDraft, apply, applyNow, pending, requiredMissing,
    rowFields, changeRowFields,
    report, loading, error, refresh,
    selectedYear, setSelectedYear,
    loadView, autoYears, seriesColumn,
  }
}

// Seçili yıl: önceki seçim hâlâ varsa korunur; yoksa içinde bulunulan yıl, o da
// yoksa ondan önceki en son yıl (ileri yıl kartlarda kendiliğinden açılmaz). İçinde
// bulunulan yıl ekranda "henüz tamamlanmadı" uyarısıyla gösterilir.
function pickYear(view, previous) {
  const years = (view?.series ?? []).map(r => r.key).filter(k => k !== null)
  if (years.includes(previous)) return previous
  const thisYear = new Date().getFullYear()
  return years.filter(y => Number(y) <= thisYear).at(-1) ?? years.at(-1) ?? null
}
