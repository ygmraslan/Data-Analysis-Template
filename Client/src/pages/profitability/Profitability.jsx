import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { HiBeaker, HiCalculator, HiCollection, HiFilter, HiPencilAlt, HiRefresh, HiX } from 'react-icons/hi'
import { exportProfitabilityReport, getProfitabilityValues, simulateMeasure } from '../../api/profitabilityApi'
import { usePermission } from '../../hooks/usePermission'
import { useExport } from '../../hooks/useExport'
import ExportButton from '../../components/ui/ExportButton'
import PageTitle from '../../components/ui/PageTitle'
import Card from '../../components/ui/Card'
import AlertMessage from '../../components/ui/AlertMessage'
import { SkeletonChart } from '../../components/ui/Skeleton'
import Slicer from '../../components/profitability/Slicer'
import FilterPanel from '../../components/profitability/FilterPanel'
import FilterChips from '../../components/profitability/FilterChips'
import KpiCards from '../../components/profitability/KpiCards'
import TrendChart from '../../components/profitability/TrendChart'
import ReportMatrix from '../../components/profitability/ReportMatrix'
import ViewsBar from '../../components/profitability/ViewsBar'
import SaveViewModal from '../../components/profitability/SaveViewModal'
import ManageViewsModal from '../../components/profitability/ManageViewsModal'
import ConfirmModal from '../../components/ui/ConfirmModal'
import SimulationModal from '../../components/profitability/SimulationModal'
import ExportConfirmModal from '../../components/profitability/ExportConfirmModal'
import { summarizeView } from '../../components/profitability/viewSummary'
import { sameViewState, useSavedViews, viewState } from '../../components/profitability/useSavedViews'
import { formatDateTime, formatTime } from '../../components/profitability/format'
import {
  YEAR_COLUMN, rowFieldsOf, toRequestFilters, useProfitabilityReport,
} from '../../components/profitability/useProfitabilityReport'
import {
  DEFAULT_CHART, chartChoices, normalizeChart, toRequestChart,
} from '../../components/profitability/chartConfig'

function StatusLine({ report, loading, onRefresh, actions }) {
  if (!report) return null
  const parts = [`Veri: ${formatDateTime(report.dataDate)}`]
  if (report.source === 'Calculated') parts.push(`hesaplandı (${(report.queryDurationMs / 1000).toLocaleString('tr-TR', { maximumFractionDigits: 1 })} sn)`)
  if (report.source === 'Cache') parts.push(`önbellekten · ${formatTime(report.calculatedAt)}'de hesaplanmıştı`)

  return (
    <div className="flex flex-wrap items-center gap-x-2 gap-y-1 text-xs text-slate-400 dark:text-slate-500">
      <span>{parts.join(' · ')}</span>
      {report.source !== 'Unavailable' && (
        <button type="button" onClick={onRefresh} disabled={loading}
          className="inline-flex items-center gap-1 font-medium text-slate-500 hover:text-slate-800 dark:hover:text-white disabled:opacity-50">
          <HiRefresh className={`w-3 h-3 ${loading ? 'animate-spin' : ''}`} /> Yeniden hesapla
        </button>
      )}
      <div className="ml-auto flex items-center gap-2">
        {actions}
      </div>
    </div>
  )
}

/** Matrise eklenmiş simülasyonun şeridi: hangi ölçü, hangi formülle; düzenle ya da kaldır. */
function SimulationBar({ name, formula, loading, error, onEdit, onRemove }) {
  return (
    <div className="flex flex-wrap items-center gap-x-3 gap-y-2 rounded-xl border border-violet-200 dark:border-violet-500/30 bg-violet-50 dark:bg-violet-500/10 px-4 py-2.5">
      <HiBeaker className="w-4 h-4 flex-shrink-0 text-violet-600 dark:text-violet-300" />
      <p className="text-sm text-slate-700 dark:text-slate-200">
        <span className="font-semibold">Simülasyon matriste:</span> {name} yeni formülle — {formula}.
        <span className="ml-1 text-xs text-slate-500 dark:text-slate-400">"(yeni)" ve "Fark" sütunlarına bakın; hiçbir şey kaydedilmez.</span>
      </p>
      {loading && <span className="text-xs text-slate-500">Hesaplanıyor…</span>}
      {error && <span className="text-xs text-red-600 dark:text-red-400">{error}</span>}
      <div className="ml-auto flex items-center gap-2">
        <button type="button" onClick={onEdit}
          className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-semibold border border-violet-200 dark:border-violet-500/30 text-violet-700 dark:text-violet-200 hover:bg-white dark:hover:bg-white/10">
          <HiPencilAlt className="w-3.5 h-3.5" /> Formülü düzenle
        </button>
        <button type="button" onClick={onRemove}
          className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-semibold text-slate-600 dark:text-slate-300 hover:bg-white dark:hover:bg-white/10">
          <HiX className="w-3.5 h-3.5" /> Simülasyonu kaldır
        </button>
      </div>
    </div>
  )
}

function EmptyState({ requiredNames, views, onOpenView }) {
  return (
    <Card>
      <div className="py-14 text-center space-y-3">
        <p className="text-sm font-semibold text-slate-700 dark:text-slate-200">Rapor için seçim yapın</p>
        <ol className="inline-block text-left text-sm text-slate-500 dark:text-slate-400 space-y-1">
          <li>1. {requiredNames.join(', ') || 'Ürün grubunu'} seçin (zorunlu).</li>
          <li>2. İsterseniz ürün, yenileme tipi, marka ya da diğer filtreleri ekleyin.</li>
          <li>3. <span className="font-semibold">Uygula</span>'ya basın.</li>
        </ol>
        {views.length > 0 && (
          <div className="pt-4 space-y-2">
            <p className="text-xs text-slate-400">ya da kayıtlı bir görünümü açın</p>
            <div className="flex flex-wrap justify-center gap-2 max-w-2xl mx-auto">
              {views.slice(0, 8).map(v => (
                <button key={v.id} type="button" onClick={() => onOpenView(v)}
                  className="flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-xs font-semibold border border-sky-200 dark:border-sky-500/30 text-sky-700 dark:text-sky-300 hover:bg-sky-50 dark:hover:bg-sky-500/10">
                  <HiCollection className="w-3.5 h-3.5" /> {v.name}
                </button>
              ))}
              {views.length > 8 && (
                <span className="px-2 py-1.5 text-xs text-slate-400">+{views.length - 8} görünüm daha (Görünümler menüsünde)</span>
              )}
            </div>
          </div>
        )}
      </div>
    </Card>
  )
}

export default function Profitability() {
  const { hasPermission } = usePermission()
  const canView = hasPermission('Profitability.Report.View')
  const canExport = hasPermission('Profitability.Report.Export')

  const r = useProfitabilityReport()
  const { definition } = r

  // Grafik ayarı (null: varsayılan) ve görünüm (grafik / tablo / ikisi).
  const [chosenChart, setChosenChart] = useState(null)
  const chart = chosenChart ?? DEFAULT_CHART

  // Excel ekranda görüneni alır: uygulanmış filtreler (taslak değil), satır
  // alanları, kartlardaki yıl, grafik ayarı ve görünüm. Ekran az önce hesapladığı
  // için sonuç önbellekten gelir.
  const { trigger: downloadExcel, loading: excelLoading, error: excelError } = useExport(() =>
    exportProfitabilityReport({
      filters: toRequestFilters(r.applied ?? {}),
      groupBy: r.rowFields,
      selectedYear: r.selectedYear,
      chart: toRequestChart(chart),
    }))
  const [panelOpen, setPanelOpen] = useState(false)
  // null: tanımdaki varsayılan görünür sütunlar; kullanıcı değiştirince liste tutulur.
  const [chosenCodes, setChosenCodes] = useState(null)
  const visibleCodes = useMemo(
    () => chosenCodes
      ?? definition?.measures.filter(m => m.inReport && m.isVisibleByDefault).map(m => m.code)
      ?? null,
    [chosenCodes, definition],
  )

  // Değer listeleri: yalnız zorunlu filtreye (ürün grubu) göre değişir, o yüzden
  // anahtar kolon + zorunlu seçimdir.
  const valuesCache = useRef(new Map())
  const requiredFilters = useMemo(() => {
    const required = new Set((definition?.filters ?? []).filter(f => f.isRequired).map(f => f.column))
    return toRequestFilters(Object.fromEntries(Object.entries(r.draft).filter(([c]) => required.has(c))))
  }, [definition, r.draft])

  const loadValues = useCallback(async (column) => {
    const key = `${column}|${JSON.stringify(requiredFilters)}`
    if (valuesCache.current.has(key)) return valuesCache.current.get(key)
    const res = await getProfitabilityValues(column, requiredFilters)
    const value = res.data.value
    if (!value.dataLoading) valuesCache.current.set(key, value)
    return value
  }, [requiredFilters])

  const pinned = definition?.filters.filter(f => f.isPinned) ?? []
  const others = definition?.filters.filter(f => !f.isPinned) ?? []
  const otherActive = others.filter(f => r.draft[f.column]?.values.length > 0).length
  const seriesColumn = definition?.seriesColumn ?? YEAR_COLUMN
  const seriesName = definition?.groupableFields.find(f => f.column === seriesColumn)?.displayName ?? 'Yıl'

  // Yıl seçimi: zaman alanının değerleri bir kez yüklenir (zorunlu filtreye göre).
  const [yearOptions, setYearOptions] = useState([])
  const hasApplied = r.applied !== null
  useEffect(() => {
    if (!hasApplied) return
    let live = true
    loadValues(seriesColumn)
      .then(v => live && setYearOptions(
        (v.values ?? []).filter(x => x !== null).sort((a, b) => Number(a) - Number(b))))
      .catch(() => {})
    return () => { live = false }
  }, [hasApplied, loadValues, seriesColumn])

  // Seçili yıllar uygulanmış yıl filtresinden çıkar; filtre yoksa hepsi seçilidir.
  const yearFilter = r.applied?.[seriesColumn]
  const selectedYears = !yearFilter || yearFilter.values.length === 0
    ? yearOptions
    : yearFilter.exclude
      ? yearOptions.filter(y => !yearFilter.values.includes(y))
      : yearOptions.filter(y => yearFilter.values.includes(y))
  const setYears = (next) => {
    if (next.length === 0) return
    r.applyNow(seriesColumn, next.length === yearOptions.length ? null : { values: next, exclude: false })
  }
  // Yıl menüsü matriste; "Yalnız grafik"te grafiğin başlığında.
  const yearsMenu = { label: seriesName, options: yearOptions, selected: selectedYears, onChange: setYears }
  const canApply = r.requiredMissing.length === 0 && (r.pending || r.applied === null)

  const toggleColumn = (code) =>
    setChosenCodes(visibleCodes.includes(code) ? visibleCodes.filter(c => c !== code) : [...visibleCodes, code])

  const onRowFilter = (column, key, exclude) => r.applyNow(column, { values: [key], exclude })

  // Görünümlerim: kaydedilen hâl ekranda uygulanmış olandır (taslak değil).
  const sv = useSavedViews(canView)
  const [activeViewId, setActiveViewId] = useState(null)
  const [viewNotice, setViewNotice] = useState('')
  const activeView = sv.views.find(v => v.id === activeViewId) ?? null
  // Otomatik eklenen yıl seçimi (ileri yıllar hariç) görünüme yazılmaz.
  const savedFilters = r.applied && r.autoYears && r.applied[r.seriesColumn] === r.autoYears
    ? Object.fromEntries(Object.entries(r.applied).filter(([c]) => c !== r.seriesColumn))
    : r.applied
  const currentState = r.applied ? viewState(savedFilters, r.rowFields, chosenCodes, chosenChart) : null
  const viewDirty = !!activeView && !!currentState && !sameViewState(currentState, activeView.state)

  const openView = (view) => {
    const s = view.state ?? {}
    const known = new Set((definition?.measures ?? []).filter(m => m.inReport).map(m => m.code))
    const columns = Array.isArray(s.columns) ? s.columns.filter(c => known.has(c)) : null
    let dropped = r.loadView(s.filters, rowFieldsOf(s))
    if (columns && s.columns.length !== columns.length) dropped += s.columns.length - columns.length
    setChosenCodes(columns)
    setChosenChart(normalizeChart(s.chart, chartChoices(definition?.measures ?? [])))
    setActiveViewId(view.id)
    setViewNotice(dropped > 0
      ? `"${view.name}" görünümündeki ${dropped} seçim artık raporda bulunmadığı için atlandı. Görünümü bu hâliyle saklamak için "Görünümü güncelle"yi kullanın.`
      : '')
  }

  const createView = async (name) => {
    const res = await sv.create(name, currentState)
    if (!res.error) setActiveViewId(res.value.id)
    return res
  }

  const [simOpen, setSimOpen] = useState(false)
  const [exportOpen, setExportOpen] = useState(false)
  // Simülasyon raporun uygulanmış seçimiyle çalışır; dizi her çizimde yeniden kurulmasın.
  const appliedFilters = useMemo(() => (r.applied ? toRequestFilters(r.applied) : null), [r.applied])

  // Rapor matrisine eklenen simülasyon { measureCode, formula }: matris, ölçünün yanında
  // "(yeni)" ve "Fark" sütunlarıyla gösterilir; filtre, satır alanı ya da veri değişince
  // yeniden hesaplanır. Grafik, kartlar ve Excel bugünkü değerlerle kalır.
  const [simulation, setSimulation] = useState(null)
  const [simResult, setSimResult] = useState(null)
  const simKey = simulation && appliedFilters && r.report
    ? JSON.stringify([simulation.measureCode, simulation.formula, appliedFilters, r.rowFields, r.report.calculatedAt])
    : null
  useEffect(() => {
    if (!simKey) return
    const controller = new AbortController()
    simulateMeasure({ ...simulation, filters: appliedFilters, groupBy: r.rowFields }, controller.signal)
      .then(res => setSimResult({ key: simKey, data: res.data.value }))
      .catch(err => {
        if (!controller.signal.aborted)
          setSimResult({ key: simKey, error: err?.response?.data?.message || 'Simülasyon hesaplanamadı.' })
      })
    return () => controller.abort()
  }, [simKey, simulation, appliedFilters, r.rowFields])
  const sim = simResult?.key === simKey ? simResult : null
  const simMatrix = sim?.data?.matrix?.total ? sim.data : null
  const matrixCodes = simMatrix && visibleCodes
    ? [...new Set([...visibleCodes, simMatrix.measure.code, simMatrix.newCode, simMatrix.diffCode])]
    : visibleCodes

  const [saveOpen, setSaveOpen] = useState(false)
  const [manageOpen, setManageOpen] = useState(false)
  // Görünümü güncelleme ve değişiklikleri geri alma onayla yapılır: { kind, view }.
  const [confirmAction, setConfirmAction] = useState(null)

  const runConfirmed = async () => {
    const { kind, view } = confirmAction
    if (kind === 'overwrite') await overwriteView(view)
    else openView(view)
    setConfirmAction(null)
  }

  const overwriteView = async (view) => {
    const res = await sv.overwrite(view.id, currentState)
    setViewNotice(res.error ?? '')
    return res
  }

  const deleteView = async (view) => {
    const res = await sv.remove(view.id)
    if (!res.error && view.id === activeViewId) setActiveViewId(null)
    return res
  }

  if (!canView) {
    return (
      <div className="space-y-6">
        <PageTitle title="Karlılık Raporu" />
        <AlertMessage type="warning" message="Bu raporu görüntüleme yetkiniz yok." />
      </div>
    )
  }

  const report = r.report
  const showReport = report && report.source !== 'Unavailable' && report.total

  return (
    <div className="space-y-5">
      <PageTitle
        title="Karlılık Raporu"
        subtitle="Teknik sonuç · poliçe yılına göre kazanılmış prim, hasar ve H/P"
        action={
          <div className="flex items-center gap-2">
            {hasPermission('Profitability.Measure.Edit') && (
              <Link to="/profitability/measures"
                className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-xs font-semibold border border-slate-300 text-slate-700 hover:bg-slate-50 dark:border-white/25 dark:text-slate-100 dark:hover:bg-white/10">
                <HiCalculator className="w-3.5 h-3.5" /> Ölçüleri düzenle
              </Link>
            )}
          </div>
        }
      />

      {r.definitionError && <AlertMessage type="error" message={r.definitionError} />}

      <Card overflowVisible>
        {definition && (
          <div className="pb-3 mb-4 border-b border-slate-100 dark:border-white/8">
            <ViewsBar
              views={sv.views}
              activeId={activeView?.id ?? null}
              dirty={viewDirty}
              canSave={!!currentState}
              busy={sv.busy}
              onSaveNew={() => setSaveOpen(true)}
              onOverwrite={view => setConfirmAction({ kind: 'overwrite', view })}
              onRevert={view => setConfirmAction({ kind: 'revert', view })}
              onManage={() => setManageOpen(true)} />
          </div>
        )}

        <div className="flex flex-wrap items-end gap-3">
          {pinned.map(f => (
            <Slicer key={f.column} filter={f} value={r.draft[f.column]}
              onChange={v => r.setFilter(f.column, v)} loadValues={loadValues} />
          ))}

          <button type="button" onClick={() => setPanelOpen(true)} disabled={!definition}
            className={`flex items-center gap-1.5 px-3 py-2 rounded-lg text-xs font-semibold border transition-all ${
              otherActive > 0
                ? 'bg-emerald-50 dark:bg-emerald-500/15 border-emerald-300 dark:border-emerald-500/40 text-emerald-700 dark:text-emerald-300'
                : 'bg-white dark:bg-white/5 border-slate-200 dark:border-white/10 text-slate-600 dark:text-slate-300 hover:border-slate-300'
            }`}>
            <HiFilter className="w-3.5 h-3.5" />
            {otherActive > 0 ? `Diğer filtreler (${otherActive})` : `+${others.length} filtre`}
          </button>

          <div className="flex items-center gap-3 ml-auto">
            {r.pending && r.applied !== null && (
              <span className="text-xs text-amber-600 dark:text-amber-400">Değişiklikler henüz uygulanmadı</span>
            )}
            <button type="button" onClick={r.apply} disabled={!canApply || r.loading}
              title={r.requiredMissing.length ? `${r.requiredMissing.join(', ')} seçilmeli` : undefined}
              className="px-5 py-2 rounded-lg text-sm font-semibold bg-slate-900 dark:bg-emerald-500 hover:bg-slate-700 dark:hover:bg-emerald-400 text-white disabled:opacity-40 disabled:cursor-not-allowed">
              Uygula
            </button>
          </div>
        </div>

        <div className="mt-3 empty:hidden">
          <FilterChips filters={definition?.filters ?? []} draft={r.draft} setFilter={r.setFilter} onClear={r.clearDraft} />
        </div>
      </Card>

      {saveOpen && currentState && (
        <SaveViewModal
          state={currentState}
          definition={definition}
          pendingChanges={r.pending}
          busy={sv.busy}
          onSave={createView}
          onClose={() => setSaveOpen(false)} />
      )}

      {confirmAction && (
        <ConfirmModal
          isOpen
          variant="warning"
          title={{ overwrite: 'Görünümü güncelle', revert: 'Değişiklikleri geri al', open: 'Kaydedilmemiş değişiklikler' }[confirmAction.kind]}
          description={{
            overwrite: `"${confirmAction.view.name}" görünümü şimdiki seçimle güncellensin mi? Görünümün önceki hâli kaybolur.`,
            revert: `Yaptığınız değişiklikler bırakılıp "${confirmAction.view.name}" görünümünün kayıtlı hâline dönülsün mü?`,
            open: `"${activeView?.name}" görünümünde kaydedilmemiş değişiklikler var ve kaybolacak. "${confirmAction.view.name}" yine de açılsın mı?`,
          }[confirmAction.kind]}
          confirmText={{ overwrite: 'Güncelle', revert: 'Geri al', open: 'Aç' }[confirmAction.kind]}
          cancelText="Vazgeç"
          loading={sv.busy}
          onCancel={() => setConfirmAction(null)}
          onConfirm={runConfirmed} />
      )}

      {exportOpen && currentState && showReport && (
        <ExportConfirmModal
          state={currentState}
          definition={definition}
          report={report}
          seriesColumn={seriesColumn}
          selectedYear={r.selectedYear}
          visibleCount={visibleCodes?.length ?? 0}
          pendingChanges={r.pending}
          loading={excelLoading}
          onClose={() => setExportOpen(false)}
          onConfirm={async () => { await downloadExcel(); setExportOpen(false) }} />
      )}

      {simOpen && r.applied && (
        <SimulationModal
          open
          onClose={() => setSimOpen(false)}
          measures={definition?.measures ?? []}
          filters={appliedFilters}
          groupBy={r.rowFields}
          groupableFields={definition?.groupableFields ?? []}
          maxRowFields={definition?.maxRowFields || 3}
          contextLabel={summarizeView(currentState, definition).short}
          initialCode={simulation?.measureCode}
          initialFormula={simulation?.formula}
          onApplyToReport={next => { setSimulation(next); setSimOpen(false) }}
          canExport={canExport} />
      )}

      <ManageViewsModal
        open={manageOpen}
        views={sv.views}
        activeId={activeView?.id ?? null}
        definition={definition}
        busy={sv.busy}
        onOpen={view => (viewDirty ? setConfirmAction({ kind: 'open', view }) : openView(view))}
        onRename={(v, name) => sv.rename(v.id, name)}
        onDelete={deleteView}
        onClose={() => setManageOpen(false)} />

      <FilterPanel
        open={panelOpen}
        onClose={() => setPanelOpen(false)}
        filters={others}
        draft={r.draft}
        setFilter={r.setFilter}
        loadValues={loadValues}
        onApply={r.apply}
        canApply={canApply} />

      {r.error && <AlertMessage type="error" message={r.error} />}
      {viewNotice && <AlertMessage type="warning" message={viewNotice} />}

      {report?.source === 'StaleWhileLoading' && (
        <AlertMessage type="warning"
          message={`Kaynak veri şu an yükleniyor. ${formatDateTime(report.dataDate)} tarihli sonuç gösteriliyor; yükleme bitince "Yeniden hesapla" ile güncelleyin.`} />
      )}
      {report?.source === 'Unavailable' && !r.loading && (
        <AlertMessage type="warning" message="Kaynak veri şu an yükleniyor ve bu seçim için önceki bir sonuç yok. Birkaç dakika sonra tekrar deneyin." />
      )}

      {r.applied === null && !r.loading && definition && (
        <EmptyState
          requiredNames={definition.filters.filter(f => f.isRequired).map(f => f.displayName)}
          views={sv.views}
          onOpenView={openView} />
      )}

      {r.loading && !showReport && (
        <Card><SkeletonChart height={300} /></Card>
      )}

      {showReport && visibleCodes && (
        <div className={`space-y-5 transition-opacity ${r.loading ? 'opacity-50 pointer-events-none' : ''}`}>
          <StatusLine report={report} loading={r.loading} onRefresh={r.refresh}
            actions={<>
              <button type="button" onClick={() => setSimOpen(true)}
                className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-xs font-semibold border border-slate-300 text-slate-700 hover:bg-slate-50 dark:border-white/25 dark:text-slate-100 dark:hover:bg-white/10">
                <HiBeaker className="w-3.5 h-3.5" /> Simülasyon
              </button>
              {canExport && <ExportButton onClick={() => setExportOpen(true)} loading={excelLoading} />}
            </>}
          />
          {excelError && <AlertMessage type="error" message={`${excelError} Seçimi kontrol edip tekrar deneyin.`} />}
          {r.selectedYear && <KpiCards report={report} year={r.selectedYear} onYearChange={r.setSelectedYear} />}
          <TrendChart report={report} config={chart} onChange={setChosenChart}
            selectedYear={r.selectedYear} onSelectYear={r.setSelectedYear} />
          {simulation && (
            <SimulationBar name={definition?.measures.find(m => m.code === simulation.measureCode)?.name ?? simulation.measureCode}
              formula={sim?.data?.explanation?.plain ?? simulation.formula}
              loading={!sim} error={sim?.error}
              onEdit={() => setSimOpen(true)} onRemove={() => setSimulation(null)} />
          )}
          <ReportMatrix
            key={r.rowFields.join('|')}
            report={simMatrix?.matrix ?? report}
            visibleCodes={matrixCodes}
            onToggleColumn={toggleColumn}
            rowFields={r.rowFields}
            groupableFields={definition?.groupableFields ?? []}
            maxRowFields={definition?.maxRowFields || 3}
            onChangeRowFields={r.changeRowFields}
            years={yearsMenu}
            selectedYear={r.selectedYear}
            onSelectYear={r.setSelectedYear}
            onRowFilter={onRowFilter} />
        </div>
      )}
    </div>
  )
}
