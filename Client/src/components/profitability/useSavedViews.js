import { useCallback, useEffect, useState } from 'react'
import { rowFieldsOf } from './useProfitabilityReport'
import { sameChart } from './chartConfig'
import {
  createProfitabilityView,
  deleteProfitabilityView,
  getProfitabilityViews,
  updateProfitabilityView,
} from '../../api/profitabilityApi'

const errorText = (err, fallback) =>
  err?.response?.data?.message || err?.friendlyMessage || fallback

const byName = (a, b) => a.name.localeCompare(b.name, 'tr')

/**
 * Görünümlerim: kullanıcının kendi kaydettiği rapor kurulumları. Liste sunucudan
 * bir kez yüklenir, her işlemden sonra yerelde güncellenir. İşlemler hata
 * metnini döndürür (başarılıysa null) ki menü hatayı ilgili satırda gösterebilsin.
 */
export function useSavedViews(enabled) {
  const [views, setViews] = useState([])
  const [loaded, setLoaded] = useState(false)
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    if (!enabled) return
    const controller = new AbortController()
    getProfitabilityViews(controller.signal)
      .then(res => { setViews([...(res.data.value ?? [])].sort(byName)); setLoaded(true) })
      .catch(() => { if (!controller.signal.aborted) setLoaded(true) })
    return () => controller.abort()
  }, [enabled])

  const act = useCallback(async (call, apply, fallback) => {
    setBusy(true)
    try {
      const res = await call()
      apply(res.data.value)
      return { error: null, value: res.data.value }
    } catch (err) {
      return { error: errorText(err, fallback), value: null }
    } finally {
      setBusy(false)
    }
  }, [])

  const create = (name, state) => act(
    () => createProfitabilityView(name, state),
    v => setViews(list => [...list, v].sort(byName)),
    'Görünüm kaydedilemedi.')

  const rename = (id, name) => act(
    () => updateProfitabilityView(id, { name }),
    v => setViews(list => list.map(x => (x.id === id ? v : x)).sort(byName)),
    'Görünüm yeniden adlandırılamadı.')

  const overwrite = (id, state) => act(
    () => updateProfitabilityView(id, { state }),
    v => setViews(list => list.map(x => (x.id === id ? v : x))),
    'Görünüm güncellenemedi.')

  const remove = (id) => act(
    () => deleteProfitabilityView(id),
    () => setViews(list => list.filter(x => x.id !== id)),
    'Görünüm silinemedi.')

  return { views, loaded, busy, create, rename, overwrite, remove }
}

/**
 * Ekranın kaydedilen hâli. Değer sırası ve filtre sırası karşılaştırmayı
 * etkilemesin diye anahtar sıralı üretilir ("değişti mi" kontrolü bununla yapılır).
 */
export function viewState(applied, rowFields, columns, chart = null) {
  const filters = Object.fromEntries(
    Object.entries(applied ?? {})
      .filter(([, f]) => f.values.length > 0)
      .sort(([a], [b]) => a.localeCompare(b))
      .map(([column, f]) => [column, { values: [...f.values], exclude: !!f.exclude }]),
  )
  // chart null: varsayılan grafik.
  return { v: 3, filters, rowFields: [...rowFields], columns: columns ?? null, chart: chart ?? null }
}

export function sameViewState(a, b) {
  if (!a || !b) return false
  const key = s => JSON.stringify({
    filters: Object.fromEntries(Object.entries(s.filters ?? {}).sort(([x], [y]) => x.localeCompare(y))
      .map(([c, f]) => [c, { values: [...f.values].map(v => v ?? '\u0000').sort(), exclude: !!f.exclude }])),
    rowFields: rowFieldsOf(s),
    columns: s.columns ? [...s.columns].sort() : null,
  })
  return key(a) === key(b)
    && sameChart(a.chart, b.chart)
}
