import axiosInstance from './axiosInstance'

// Karlılık Raporu. Yanıtlar { success, message, value, code } zarfındadır.

export const getProfitabilityDefinition = (signal) =>
  axiosInstance.get('/profitability/definition', { signal })

// filters: [{ column, values: [..., null = (Boş)], exclude }], groupBy: ['YEAR', ...]
export const runProfitabilityReport = ({ filters, groupBy, forceRefresh = false }, signal) =>
  axiosInstance.post('/profitability/query', { filters, groupBy, forceRefresh }, { signal })

// Ekrandaki raporun Excel'i (uygulanmış filtre ve kırılımla, aynı grafik ayarı ve
// görünümle). chart: { type, bars, lines, xColumn }.
// Dosya adı sunucudan gelir.
export const exportProfitabilityReport = ({ filters, groupBy, selectedYear, chart }) =>
  axiosInstance.post('/profitability/export', { filters, groupBy, selectedYear, chart }, { responseType: 'blob' })

// Görünümlerim: kullanıcının kendi kaydettiği kurulumlar. state ekranın biçimidir
// ({ v, filters, rowFields, columns, chart }; eski görünümlerde drillField); sunucu yalnız saklar.
export const getProfitabilityViews = (signal) =>
  axiosInstance.get('/profitability/views', { signal })

export const createProfitabilityView = (name, state) =>
  axiosInstance.post('/profitability/views', { name, state })

// Yalnız verilen alanlar değişir: { name } yeniden adlandırır, { state } üzerine kaydeder.
export const updateProfitabilityView = (id, { name, state }) =>
  axiosInstance.put(`/profitability/views/${id}`, { name, state })

export const deleteProfitabilityView = (id) =>
  axiosInstance.delete(`/profitability/views/${id}`)

// Yalnızca zorunlu filtreler (ürün grubu) listeyi daraltır.
export const getProfitabilityValues = (column, filters, signal) =>
  axiosInstance.post('/profitability/values', { column, filters }, { signal })

// ---- Ölçü editörü (Profitability.Measure.Edit) ----
// Formüller ölçü adlarıyla yazılır: BÖL([Ödenen hasar] + [Muallak hasar]; [Kazanılmış prim]).

export const getMeasures = (signal) =>
  axiosInstance.get('/profitability/measures', { signal })

export const getMeasureHistory = (id, signal) =>
  axiosInstance.get(`/profitability/measures/${id}/versions`, { signal })

export const checkMeasureFormula = (measureId, formula, signal) =>
  axiosInstance.post('/profitability/measures/check-formula', { measureId, formula }, { signal })

// draft: { name, description, formula, format, decimals, dangerAbove, changeNote }
export const createMeasure = (draft) =>
  axiosInstance.post('/profitability/measures', draft)

export const saveMeasureDraft = (id, draft) =>
  axiosInstance.put(`/profitability/measures/${id}/draft`, draft)

export const discardMeasureDraft = (id) =>
  axiosInstance.delete(`/profitability/measures/${id}/draft`)

export const previewMeasure = (measureId, draft, filters, signal) =>
  axiosInstance.post('/profitability/measures/preview', { measureId, draft, filters }, { signal })

// Formül simülasyonu: { measureCode, formula, filters, groupBy }. Kaydetmez; raporu
// görebilen herkes kullanabilir. Sonuç raporun kırılımında mevcut ve yeni değerlerdir.
export const simulateMeasure = (body, signal) =>
  axiosInstance.post('/profitability/simulate', body, { signal })

export const exportMeasureSimulation = (body) =>
  axiosInstance.post('/profitability/simulate/export', body, { responseType: 'blob' })

export const publishMeasure = (id, changeNote, addToReport) =>
  axiosInstance.post(`/profitability/measures/${id}/publish`, { changeNote, addToReport })

export const revertMeasure = (id, versionNo, changeNote) =>
  axiosInstance.post(`/profitability/measures/${id}/revert`, { versionNo, changeNote })

// columns: [{ measureId, isVisibleByDefault }] — sıra liste sırasıdır.
export const setReportColumns = (columns) =>
  axiosInstance.put('/profitability/measures/report-columns', columns)
