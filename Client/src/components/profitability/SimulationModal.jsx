import { useEffect, useMemo, useState } from 'react'
import { HiDownload, HiInformationCircle, HiPencilAlt, HiX } from 'react-icons/hi'
import ViewModal, { btnGhost, btnPrimary, btnSmallSecondary } from './ViewModal'
import { exportMeasureSimulation, simulateMeasure } from '../../api/profitabilityApi'
import { useExport } from '../../hooks/useExport'
import { SingleDropdown } from '../customSegment/Dropdown'
import FormulaBuilder from './measures/editor/FormulaBuilder'
import ReportMatrix from './ReportMatrix'
import { EMPTY_SELECTION, buildFormula, convertSelection, missingText, selectionFromTemplate } from './measures/editor/model'
import { formatDateTime, formatMeasure } from './format'

const errorText = (err, fallback) => err?.response?.data?.message || err?.friendlyMessage || fallback
const same = (a, b) => a.replace(/\s+/g, '') === b.replace(/\s+/g, '')

const diffOf = (node, percent) => {
  if (node.current === null || node.simulated === null) return null
  if (percent) return (node.simulated - node.current) * 100
  return node.current === 0 ? null : (node.simulated / node.current - 1) * 100
}

function Diff({ value, percent }) {
  if (value === null) return <span className="text-slate-400">—</span>
  const text = Math.abs(value).toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
  const sign = value > 0.00005 ? '+' : value < -0.00005 ? '−' : ''
  // Oranlarda (H/P, frekans) artış kötüleşmedir.
  const color = !percent || sign === '' ? 'text-slate-600 dark:text-slate-300'
    : sign === '+' ? 'text-red-600 dark:text-red-400' : 'text-emerald-600 dark:text-emerald-400'
  return <span className={`font-semibold ${color}`}>{percent ? `${sign}${text} puan` : `${sign}%${text}`}</span>
}

function Tile({ label, children, tone }) {
  const tones = {
    plain: 'border-slate-200 dark:border-white/10',
    good: 'border-emerald-200 dark:border-emerald-500/30 bg-emerald-50/60 dark:bg-emerald-500/10',
    bad: 'border-red-200 dark:border-red-500/30 bg-red-50/60 dark:bg-red-500/10',
  }
  return (
    <div className={`min-w-0 rounded-xl border px-4 py-3 ${tones[tone ?? 'plain']}`}>
      <p className="text-[11px] font-semibold uppercase tracking-wide text-slate-400 truncate">{label}</p>
      {/* Uç formüllerde sayı çok uzun olabilir: kutudan taşmaz, satıra bölünür. */}
      <p className="mt-1 text-lg font-bold leading-snug tabular-nums text-slate-900 dark:text-white [overflow-wrap:anywhere]">{children}</p>
    </div>
  )
}

/**
 * Formül simülasyonu: yayındaki bir hesaplanan ölçünün formülü değiştirilmiş gibi
 * Bugün / Yeni / Fark. Hiçbir şey kaydedilmez. Pencere boş açılır: ölçü açılır
 * listeden seçilir, "Formülü değiştir" ile formül kurucu (Bölme, Çıkarma, … ve ölçü
 * listeleri) yayındaki formülle dolu açılır, "Formülü kapat" ile kapanır. Sonuç rapordaki matrisle
 * gösterilir (satır alanı eklenebilir, sütun seçilebilir). Rapor ekranında raporun
 * seçimiyle, ölçü ekranında pencerenin kendi seçimiyle (contextControls) açılır.
 */
export default function SimulationModal({
  open, onClose, measures, initialCode, initialFormula,
  filters, groupBy, groupableFields = [], maxRowFields = 3,
  contextLabel, contextControls, canExport, onApplyToReport,
}) {
  const choices = useMemo(
    () => measures.filter(m => m.kind === 'Hesaplanan' && m.displayExpression).sort((a, b) => (a.sortOrder ?? 0) - (b.sortOrder ?? 0)),
    [measures],
  )
  const [code, setCode] = useState(initialCode ?? '')
  const measure = choices.find(m => m.code === code)
  const published = measure?.displayExpression ?? ''
  const [rowFields, setRowFields] = useState(groupBy)

  // Formül kurucu: null kapalı. Ölçü ekranından taslak formülle açılınca kurucu,
  // ilk yanıttaki kalıpla dolar (seeded).
  const [builder, setBuilder] = useState(() => (initialCode && initialFormula
    ? { kind: 'custom', selection: { ...EMPTY_SELECTION, formula: initialFormula }, seeded: true }
    : null))
  const built = builder ? buildFormula(builder.kind, builder.selection) : ''
  const missing = builder && !builder.seeded ? missingText(builder.kind, builder.selection) : null
  const formula = built || published
  const changed = !!built && !same(built, published)

  const [result, setResult] = useState({ status: 'idle' })
  const body = useMemo(() => ({ measureCode: code, formula, filters, groupBy: rowFields }), [code, formula, filters, rowFields])
  const ready = !!code && formula.trim().length > 0 && filters !== null

  useEffect(() => {
    if (!open || !ready) return
    const controller = new AbortController()
    const timer = setTimeout(() => {
      setResult(r => ({ ...r, status: 'loading' }))
      simulateMeasure(body, controller.signal)
        .then(res => {
          const data = res.data.value
          setResult({ status: 'ready', data })
          setBuilder(b => (b?.seeded ? selectionFromTemplate(data.explanation?.template, body.formula) : b))
        })
        .catch(err => {
          if (controller.signal.aborted) return
          setResult(r => ({ ...r, status: 'error', error: errorText(err, 'Simülasyon yapılamadı.') }))
          setBuilder(b => (b?.seeded ? { kind: 'custom', selection: b.selection } : b))
        })
    }, 400)
    return () => { clearTimeout(timer); controller.abort() }
  }, [open, ready, body])

  const { trigger: download, loading: downloading, error: downloadError } = useExport(() => exportMeasureSimulation(body))

  // Sütunlar: ölçünün bugünkü değeri; formül değişince yeni değeri ve farkı da.
  // Kullanıcının açıp kapattıkları ayrıca tutulur.
  const [extra, setExtra] = useState(() => new Set())
  const [hidden, setHidden] = useState(() => new Set())
  const data = result.data
  const base = data ? [code, ...(changed ? [data.newCode, data.diffCode] : [])] : []
  const visibleCodes = [...base.filter(c => !hidden.has(c)), ...extra]
  const toggleColumn = (c) => {
    const flip = (set, setter) => setter(prev => { const n = new Set(prev); n.has(c) ? n.delete(c) : n.add(c); return n })
    if (visibleCodes.includes(c)) extra.has(c) ? flip(extra, setExtra) : flip(hidden, setHidden)
    else hidden.has(c) ? flip(hidden, setHidden) : flip(extra, setExtra)
  }

  const changeMeasure = (next) => {
    setCode(next)
    setBuilder(null)
    setResult({ status: 'idle' })
    setExtra(new Set())
    setHidden(new Set())
  }
  // Kurucu yayındaki formülle dolu açılır; kullanıcı yalnız işareti ya da bir ölçüyü
  // değiştirebilir. Kalıp henüz gelmediyse ilk yanıtla doldurulur.
  const openBuilder = () => setBuilder(result.data?.measure?.code === code && result.data.currentExplanation
    ? selectionFromTemplate(result.data.currentExplanation.template, published)
    : { kind: 'custom', selection: { ...EMPTY_SELECTION, formula: published }, seeded: true })
  const changeKind = (kind) => setBuilder(b => ({ kind, selection: convertSelection(b.kind, kind, b.selection, built) }))
  const changeSelection = (selection) => setBuilder(b => ({ ...b, selection }))

  const others = useMemo(
    () => measures.filter(m => m.code !== code).sort((a, b) => (a.sortOrder ?? 0) - (b.sortOrder ?? 0)),
    [measures, code],
  )

  const info = data?.measure
  const percent = info?.format === 'Percent'
  const fmt = info && { format: info.format, decimals: info.decimals }
  const total = data?.total
  const totalDiff = total ? diffOf(total, percent) : null
  // Oranlarda düşüş iyidir; tutarlarda yön yorumlanmaz.
  const diffTone = !percent || totalDiff === null || Math.abs(totalDiff) < 0.005 ? 'plain' : totalDiff > 0 ? 'bad' : 'good'
  const check = result.status === 'error'
    ? { status: 'invalid', error: result.error }
    : { status: result.status === 'ready' ? 'valid' : 'checking', explanation: data?.explanation }

  return (
    <ViewModal open={open} onClose={onClose} width="max-w-6xl"
      title="Formül simülasyonu"
      subtitle={`${contextLabel ? `${contextLabel} · ` : ''}Hiçbir şey kaydedilmez; rapor ve ölçü değişmez.`}
      footer={<>
        {downloadError && <span className="mr-auto text-xs text-red-600">{downloadError}</span>}
        {canExport && code && (
          <button type="button" onClick={download} disabled={result.status !== 'ready' || downloading} className={btnSmallSecondary}>
            <HiDownload className="w-3.5 h-3.5" /> {downloading ? 'Hazırlanıyor…' : 'Tabloyu Excel\'e indir'}
          </button>
        )}
        <button type="button" onClick={onClose} className={btnGhost}>Kapat</button>
        {onApplyToReport && (
          <button type="button" onClick={() => onApplyToReport({ measureCode: code, formula: built })}
            disabled={!changed || result.status !== 'ready'} className={btnPrimary}
            title="Rapor ekranındaki matriste ölçünün yanına (yeni) ve Fark sütunları eklenir">
            Rapor matrisine ekle
          </button>
        )}
      </>}>
      <div className="space-y-5">
        {contextControls}

        <div className="flex flex-wrap items-end gap-3">
          <div className="w-64">
            <SingleDropdown label="Ölçü" value={code} onChange={changeMeasure} placeholder="Ölçü seçin"
              options={choices.map(m => ({ value: m.code, label: m.name }))} />
          </div>
          {measure && (
            <div className="flex-1 min-w-[16rem] rounded-lg bg-slate-50 dark:bg-white/5 px-3 py-2">
              <p className="text-[11px] font-semibold uppercase tracking-wide text-slate-400">Bugünkü hesap</p>
              <p className="text-sm text-slate-700 dark:text-slate-200">{data?.currentExplanation?.plain ?? published}</p>
            </div>
          )}
          {measure && !builder && (
            <button type="button" onClick={openBuilder}
              className="inline-flex items-center gap-1.5 px-3.5 py-2.5 rounded-lg text-sm font-semibold bg-emerald-600 text-white hover:bg-emerald-700">
              <HiPencilAlt className="w-4 h-4" /> Formülü değiştir
            </button>
          )}
        </div>

        {!measure && (
          <div className="rounded-xl border border-dashed border-slate-300 dark:border-white/15 py-10 text-center">
            <p className="text-sm font-semibold text-slate-600 dark:text-slate-300">Denemek istediğiniz ölçüyü seçin</p>
            <p className="mt-1 text-xs text-slate-400">Bugünkü değerleri görürsünüz; "Formülü değiştir" bugünkü formülü açar, değiştirdiğiniz yerin farkını görürsünüz.</p>
          </div>
        )}

        {measure && builder && (
          <div className="rounded-xl border border-emerald-200 dark:border-emerald-500/30 bg-emerald-50/30 dark:bg-emerald-500/5 p-4">
            <div className="flex items-center justify-between gap-2 mb-4">
              <p className="text-sm font-semibold text-slate-800 dark:text-white">Yeni formül</p>
              <button type="button" onClick={() => setBuilder(null)}
                className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-semibold text-slate-600 dark:text-slate-300 border border-slate-200 dark:border-white/15 hover:bg-white dark:hover:bg-white/10">
                <HiX className="w-3.5 h-3.5" /> Formülü kapat
              </button>
            </div>
            {builder.seeded
              ? <p className="text-sm text-slate-400">Formül yükleniyor…</p>
              : <FormulaBuilder resultName={measure.name} kind={builder.kind} selection={builder.selection}
                  measures={others} check={check} missing={missing} onKind={changeKind} onChange={changeSelection} />}
          </div>
        )}

        {measure && (
          <div className="space-y-3">
            {result.status === 'error' && !builder && <p className="text-sm text-red-600 dark:text-red-400">{result.error}</p>}
            {!data && result.status !== 'error' && <p className="text-sm text-slate-400">Hesaplanıyor…</p>}
            {data && (
              <div className={`space-y-3 transition-opacity ${result.status === 'loading' ? 'opacity-50' : result.status === 'error' ? 'opacity-40' : ''}`}>
                {changed && total && (
                  <div className="grid gap-3 sm:grid-cols-3">
                    <Tile label={`Bugün · ${info?.name ?? ''}`}>{formatMeasure(total.current, fmt)}</Tile>
                    <Tile label="Yeni formülle">{formatMeasure(total.simulated, fmt)}</Tile>
                    <Tile label="Fark" tone={diffTone}><Diff value={totalDiff} percent={percent} /></Tile>
                  </div>
                )}
                {changed && data.alsoAffected.length > 0 && (
                  <p className="flex items-start gap-1.5 text-xs text-slate-500 dark:text-slate-400">
                    <HiInformationCircle className="w-4 h-4 flex-shrink-0 text-sky-500" />
                    Bu ölçüyü kullanan {data.alsoAffected.join(', ')} de değişir (matriste bugünkü değerleriyle durur).
                  </p>
                )}
                {data.matrix?.total && (
                  <ReportMatrix key={rowFields.join('|')}
                    title={`Sonuç · veri ${formatDateTime(data.dataDate)}`}
                    report={data.matrix}
                    visibleCodes={visibleCodes}
                    onToggleColumn={toggleColumn}
                    rowFields={rowFields}
                    groupableFields={groupableFields}
                    maxRowFields={maxRowFields}
                    onChangeRowFields={fields => setRowFields(fields.length ? fields : groupBy)} />
                )}
              </div>
            )}
          </div>
        )}
      </div>
    </ViewModal>
  )
}
