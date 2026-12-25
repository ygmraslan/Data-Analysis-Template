import { useEffect, useMemo, useRef, useState } from 'react'
import { Link, useBlocker, useLocation, useNavigate, useParams } from 'react-router-dom'
import { HiArrowLeft, HiBeaker } from 'react-icons/hi'
import {
  createMeasure, discardMeasureDraft, getMeasureHistory, getMeasures, publishMeasure, saveMeasureDraft,
} from '../../api/profitabilityApi'
import { usePermission } from '../../hooks/usePermission'
import Card from '../../components/ui/Card'
import AlertMessage from '../../components/ui/AlertMessage'
import ConfirmModal from '../../components/ui/ConfirmModal'
import { SingleDropdown } from '../../components/customSegment/Dropdown'
import { btnGhost, btnPrimary } from '../../components/profitability/ViewModal'
import NoteConfirmModal from '../../components/profitability/measures/NoteConfirmModal'
import { DECIMAL_OPTIONS, errorText, parseThreshold, thresholdText } from '../../components/profitability/measures/measureUi'
import FormulaBuilder from '../../components/profitability/measures/editor/FormulaBuilder'
import PreviewTable from '../../components/profitability/measures/editor/PreviewTable'
import EditorSimulation from '../../components/profitability/measures/editor/EditorSimulation'
import { useFormulaCheck, useLivePreview, useProductGroups } from '../../components/profitability/measures/editor/useFormulaInsight'
import {
  EMPTY_SELECTION, buildFormula, convertSelection, describeChanges, missingText, nameProblem, selectionFromTemplate, suggestName,
} from '../../components/profitability/measures/editor/model'

const FORMATS = [
  { value: 'Percent', label: 'Yüzde %' },
  { value: 'Currency', label: 'Tutar ₺' },
  { value: 'Number', label: 'Sayı' },
]
// Önizlemede ad ve biçim rakamı değiştirmez; sabit gönderilir ki ad yazarken yeniden hesaplanmasın.
const PREVIEW_NAME = 'Yeni ölçü (önizleme)'
const EMPTY_FORM = { name: '', description: '', format: 'Percent', decimals: 2, threshold: '' }
const input = 'w-full px-3 py-2.5 text-sm rounded-lg border border-slate-200 dark:border-white/10 bg-white dark:bg-white/5 text-slate-800 dark:text-slate-100 outline-none focus:border-emerald-400'
const label = 'block mb-1.5 text-[11px] font-semibold uppercase tracking-wide text-slate-500 dark:text-slate-400'
const btnSecondary = 'px-4 py-2 rounded-lg text-sm font-semibold border border-slate-300 text-slate-700 hover:bg-slate-50 dark:border-white/25 dark:text-slate-100 dark:hover:bg-white/10 disabled:opacity-40 disabled:cursor-not-allowed'
const btnDanger = 'px-4 py-2 rounded-lg text-sm font-semibold border border-red-200 text-red-600 hover:bg-red-50 dark:border-red-400/40 dark:text-red-300 dark:hover:bg-red-500/15 disabled:opacity-40'
const pill = 'px-2 py-0.5 rounded-md text-xs font-semibold'

/**
 * Ölçü düzenleme: yeni ölçü (/profitability/measures/new) ya da var olanı düzenleme
 * (/profitability/measures/:id). Tek sayfa: hesap, gerçek rakamlarla önizleme, görünüm.
 * Taslak raporu değiştirmez; yayınlarken neden değiştirildiği not edilir.
 */
export default function MeasureEditor() {
  const { id } = useParams()
  return <Editor key={id ?? 'new'} routeId={id ? Number(id) : null} />
}

function Editor({ routeId }) {
  const { hasPermission } = usePermission()
  const canEdit = hasPermission('Profitability.Measure.Edit')
  const navigate = useNavigate()
  const isNew = routeId === null

  const [measures, setMeasures] = useState(null)
  const [loadError, setLoadError] = useState('')
  const [loaded, setLoaded] = useState(isNew)
  const [measureId, setMeasureId] = useState(routeId)
  const [hasDraft, setHasDraft] = useState(false)
  const [published, setPublished] = useState(null) // yayındaki sürüm (değişenler için)
  const [draftNote, setDraftNote] = useState('')

  const [kind, setKind] = useState('ratio')
  const [selection, setSelection] = useState(EMPTY_SELECTION)
  const [form, setForm] = useState(EMPTY_FORM)
  const [nameTouched, setNameTouched] = useState(!isNew)
  const [formatChosen, setFormatChosen] = useState(!isNew)
  const [addToReport, setAddToReport] = useState(true)
  const [initial, setInitial] = useState(null)

  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const location = useLocation()
  const [message, setMessage] = useState(location.state?.message ?? '')
  const [confirm, setConfirm] = useState(null) // 'publish' | 'discard'
  const leaving = useRef(false)

  // Önceki sayfadan gelen mesaj bir kez gösterilsin; yenilenince tekrar çıkmasın.
  useEffect(() => {
    if (location.state?.message) navigate(location.pathname, { replace: true, state: null })
  }, [location.state, location.pathname, navigate])

  // Ölçüler; düzenlemede ayrıca ölçünün taslağı (yoksa yayındaki sürümü).
  useEffect(() => {
    if (!canEdit) return
    const controller = new AbortController()
    const signal = controller.signal
    Promise.all([getMeasures(signal), isNew ? null : getMeasureHistory(routeId, signal)])
      .then(([list, history]) => {
        setMeasures(list.data.value)
        if (!history) { setInitial(snapshotOf('ratio', EMPTY_SELECTION, { ...EMPTY_FORM, name: '' })); return }

        const versions = history.data.value.versions
        const draft = versions.find(v => v.state === 'Draft')
        const current = versions.find(v => v.state === 'Current')
        const v = draft ?? current ?? versions[0]
        const nextForm = {
          name: v.name,
          description: v.description ?? '',
          format: v.format,
          decimals: v.decimals,
          threshold: thresholdText(v.colorRule?.dangerAbove, v.format),
        }
        const picked = v.kind === 'Temel'
          ? { kind: null, selection: EMPTY_SELECTION }
          : selectionFromTemplate(v.explanation?.template, v.displayExpression)

        setHasDraft(!!draft)
        setDraftNote(draft?.changeNote ?? '')
        setPublished(current ? {
          name: current.name,
          description: current.description ?? '',
          plain: current.explanation?.plain ?? null,
          format: current.format,
          decimals: current.decimals,
          dangerAbove: current.colorRule?.dangerAbove ?? null,
        } : null)
        setKind(picked.kind)
        setSelection(picked.selection)
        setForm(nextForm)
        setInitial(snapshotOf(picked.kind, picked.selection, nextForm))
        setLoaded(true)
      })
      .catch(err => { if (!signal.aborted) setLoadError(errorText(err, 'Ölçü yüklenemedi.')) })
    return () => controller.abort()
  }, [canEdit, isNew, routeId])

  const measure = measures?.find(m => m.measureId === measureId) ?? null
  const isBase = measure?.kind === 'Temel'
  const firstPublish = isNew || !measure?.publishedVersionNo

  const available = useMemo(
    () => (measures ?? []).filter(m => m.publishedVersionNo && m.measureId !== measureId),
    [measures, measureId],
  )

  // Hesap ve denetim
  const formula = isBase || !kind ? '' : buildFormula(kind, selection)
  const missing = isBase ? null : missingText(kind, selection)
  const check = useFormulaCheck(measureId, missing ? '' : formula)
  const valid = isBase || (check.status === 'valid' && check.formula === formula)
  const explanation = valid && !isBase ? check.explanation : null

  // Ad: yeni ölçüde kullanıcı yazana kadar seçimlerden önerilir.
  const name = nameTouched ? form.name : suggestName(kind, selection)
  // Biçim: yeni ölçüde kullanıcı seçene kadar formülün birimine göre.
  // Birimi belli olmayan hesapta (ör. adet ile tutar karışık) yüzde yanıltıcı olur; Sayı önerilir.
  const auto = !formatChosen && !!check.explanation
  const suggested = check.explanation?.suggestedFormat ?? 'Number'
  const format = auto ? suggested : form.format
  const decimals = auto ? (suggested === 'Percent' || !check.explanation.suggestedFormat ? 2 : 0) : form.decimals
  const threshold = parseThreshold(form.threshold, format)
  const nameError = loaded ? nameProblem(name, measures ?? [], measureId) : null
  const formOk = !nameError && !Number.isNaN(threshold)

  // Önizleme
  const { groups, group, setGroup } = useProductGroups()
  const [simOpen, setSimOpen] = useState(false)
  // Simülasyon yayındaki hesaplanan ölçü üzerinde çalışır; yeni ölçünün yayında karşılığı yok.
  const canSimulate = !isBase && !!measure?.publishedVersionNo && valid
  const preview = useLivePreview(
    measureId,
    { name: PREVIEW_NAME, formula, format: 'Percent', decimals: 2 },
    group,
    loaded && valid && !isBase,
  )
  const data = preview.data
  const edited = data?.measures.find(c => c.isEdited)
  const affected = data?.measures
    .filter(c => !c.isEdited && data.rows.some(r => r.current[c.code] !== r.draft[c.code]))
    .map(c => c.name) ?? []

  const summary = {
    name: name.trim(),
    description: form.description.trim(),
    plain: isBase ? null : explanation?.plain ?? null,
    format,
    decimals,
    dangerAbove: Number.isNaN(threshold) ? null : threshold,
  }
  const changes = firstPublish ? [] : describeChanges(published, summary)

  const snapshot = snapshotOf(kind, selection, { ...form, name, format, decimals })
  const dirty = loaded && initial !== null && snapshot !== initial
  const blocker = useBlocker(({ currentLocation, nextLocation }) =>
    !leaving.current && dirty && currentLocation.pathname !== nextLocation.pathname)

  if (!canEdit) return <AlertMessage type="warning" message="Ölçüleri düzenleme yetkiniz yok." />

  const chooseKind = (value) => {
    if (value === kind) return
    setSelection(s => convertSelection(kind, value, s, formula))
    setKind(value)
  }

  const setField = (patch) => {
    if ('format' in patch || 'decimals' in patch) {
      setFormatChosen(true)
      setForm(f => ({ ...f, format, decimals, ...patch }))
    } else {
      setForm(f => ({ ...f, ...patch }))
    }
  }

  const leave = (text) => {
    leaving.current = true
    navigate('/profitability/measures', { state: text ? { message: text } : undefined })
  }

  const payload = (changeNote) => ({
    name: name.trim(),
    description: form.description.trim() || null,
    formula: isBase ? null : formula,
    format,
    decimals,
    dangerAbove: Number.isNaN(threshold) ? null : threshold,
    changeNote: changeNote?.trim() || null,
  })

  // Taslağı yazar; yeni ölçüde önce ölçüyü oluşturur.
  const persist = async (changeNote) => {
    if (measureId) {
      await saveMeasureDraft(measureId, payload(changeNote))
      return measureId
    }
    const res = await createMeasure(payload(changeNote))
    const newId = res.data.value.measureId
    setMeasureId(newId)
    return newId
  }

  const saveDraft = async () => {
    setBusy(true); setError(''); setMessage('')
    try {
      const savedId = await persist(draftNote)
      if (!routeId) {
        leaving.current = true
        navigate(`/profitability/measures/${savedId}`, { replace: true, state: { message: 'Taslak kaydedildi. Yayınlayana kadar rapor değişmez.' } })
        return
      }
      setHasDraft(true)
      setNameTouched(true)
      setForm(f => ({ ...f, name }))
      setInitial(snapshot)
      setMessage('Taslak kaydedildi. Yayınlayana kadar rapor değişmez.')
    } catch (err) {
      setError(errorText(err, 'Taslak kaydedilemedi.'))
    } finally {
      setBusy(false)
    }
  }

  const publish = async (note) => {
    setBusy(true)
    try {
      const savedId = await persist(note)
      setHasDraft(true)
      await publishMeasure(savedId, note, firstPublish && addToReport)
      leave(`"${name.trim()}" yayınlandı.`)
      return { error: null }
    } catch (err) {
      return { error: errorText(err, 'Yayınlanamadı.') }
    } finally {
      setBusy(false)
    }
  }

  const discard = async () => {
    setBusy(true)
    try {
      await discardMeasureDraft(measureId)
      leave(firstPublish ? 'Yeni ölçü silindi.' : `"${published?.name ?? name}" taslağı silindi; yayındaki hâli geçerli.`)
    } catch (err) {
      setError(errorText(err, 'Taslak silinemedi.'))
      setConfirm(null)
    } finally {
      setBusy(false)
    }
  }

  const ready = measures && loaded && !loadError
  const canSave = !busy && valid && formOk
  const nothingChanged = !firstPublish && changes.length === 0
  const publishHint = !valid ? 'Önce hesabı tamamlayın.' : !formOk ? 'Adı ve eşiği düzeltin.' : nothingChanged ? 'Yayındaki hâlinden farkı yok.' : undefined

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center gap-3 pb-1 border-b border-slate-200 dark:border-white/8">
        <h1 className="text-xl font-bold text-slate-800 dark:text-white">{isNew && !measureId ? 'Yeni ölçü' : published?.name ?? measure?.name ?? name}</h1>
        {measureId && (measure?.publishedVersionNo
          ? <span className={`${pill} bg-emerald-100 text-emerald-700 dark:bg-emerald-500/20 dark:text-emerald-200`}>Yayında</span>
          : <span className={`${pill} bg-slate-100 text-slate-600 dark:bg-white/10 dark:text-slate-300`}>Yayınlanmadı</span>)}
        {hasDraft && <span className={`${pill} bg-amber-100 text-amber-800 dark:bg-amber-500/20 dark:text-amber-200`}>Kaydedilmiş taslak</span>}
        <span className="flex-1" />
        <Link to="/profitability/measures" className={`${btnGhost} inline-flex items-center gap-1.5`}>
          <HiArrowLeft className="w-4 h-4" /> Ölçülere dön
        </Link>
      </div>

      {loadError && <AlertMessage type="error" message={loadError} />}
      {message && <AlertMessage type="success" message={message} />}
      {!ready && !loadError && <p className="py-12 text-center text-sm text-slate-400">Yükleniyor…</p>}

      {ready && (
        <div className={`grid gap-5 items-start ${isBase ? 'max-w-4xl' : 'lg:grid-cols-[minmax(0,1fr)_24rem]'}`}>
          <div className="space-y-5 min-w-0">
            <Card title="Hesap" overflowVisible>
              {isBase ? (
                <p className="text-sm text-slate-700 dark:text-slate-200">
                  Kaynak verideki <b>{measure.sourceField ?? 'ilgili'}</b> sütununun toplamı.
                  <span className="block mt-1 text-slate-400">Bu temel bir ölçü; hesabı buradan değiştirilemez. Adını, biçimini ve kırmızı eşiğini değiştirebilirsiniz.</span>
                </p>
              ) : (
                <FormulaBuilder resultName={nameTouched ? name.trim() : ''} kind={kind} selection={selection} measures={available}
                  check={check} missing={missing} onKind={chooseKind} onChange={setSelection} />
              )}
            </Card>
  
            <Card title="Görünüm" overflowVisible>
              <div className="grid sm:grid-cols-2 2xl:grid-cols-[minmax(0,2fr)_auto_9rem_9rem] gap-4">
                <div>
                  <label htmlFor="m-name" className={label}>Ad</label>
                  <input id="m-name" value={name} maxLength={100} placeholder="Ölçünün raporda görünecek adı"
                    onChange={e => { setNameTouched(true); setField({ name: e.target.value }) }}
                    className={`${input} ${nameError && (nameTouched || name) ? 'border-red-400' : ''}`} />
                  {nameError && (nameTouched || name) && <p className="mt-1 text-xs text-red-600 dark:text-red-400">{nameError}</p>}
                </div>
                <div>
                  <span className={label}>Biçim</span>
                  <div className="inline-flex rounded-lg border border-slate-200 dark:border-white/10 overflow-hidden" role="radiogroup" aria-label="Biçim">
                    {FORMATS.map(f => (
                      <button key={f.value} type="button" role="radio" aria-checked={format === f.value}
                        onClick={() => setField({ format: f.value, decimals: f.value === 'Percent' ? 2 : 0 })}
                        className={`px-3 py-2.5 text-sm font-medium whitespace-nowrap border-r last:border-r-0 border-slate-200 dark:border-white/10 ${format === f.value
                          ? 'bg-emerald-50 text-emerald-800 dark:bg-emerald-500/20 dark:text-emerald-100'
                          : 'text-slate-600 dark:text-slate-300 hover:bg-slate-50 dark:hover:bg-white/5'}`}>
                        {f.label}
                      </button>
                    ))}
                  </div>
                </div>
                <SingleDropdown label="Ondalık" value={decimals} options={DECIMAL_OPTIONS} onChange={d => setField({ decimals: d })} />
                <div>
                  <label htmlFor="m-red" className={label}>Kırmızı, üstündeyse</label>
                  <div className="relative">
                    <input id="m-red" inputMode="decimal" value={form.threshold} placeholder="Yok"
                      onChange={e => setField({ threshold: e.target.value })}
                      className={`${input} ${format === 'Percent' ? 'pr-8' : ''} ${Number.isNaN(threshold) ? 'border-red-400' : ''}`} />
                    {format === 'Percent' && <span className="absolute right-3 top-1/2 -translate-y-1/2 text-sm text-slate-400">%</span>}
                  </div>
                  {Number.isNaN(threshold) && <p className="mt-1 text-xs text-red-600 dark:text-red-400">Sayı girin.</p>}
                </div>
              </div>
              <div className="mt-4">
                <label htmlFor="m-desc" className={label}>Açıklama <span className="normal-case font-normal">(isteğe bağlı)</span></label>
                <input id="m-desc" value={form.description} maxLength={500}
                  placeholder={explanation?.sentence ?? 'Ölçünün ne anlattığı'}
                  onChange={e => setField({ description: e.target.value })} className={input} />
              </div>
            </Card>
  
            {error && <AlertMessage type="error" message={error} />}
  
            <div className="flex flex-wrap items-center gap-2">
              {hasDraft && measureId && (
                <button type="button" onClick={() => setConfirm('discard')} disabled={busy} className={btnDanger}>Taslağı sil</button>
              )}
              <span className="flex-1" />
              <button type="button" onClick={() => navigate('/profitability/measures')} className={btnGhost}>Vazgeç</button>
              <button type="button" onClick={saveDraft} disabled={!canSave || (!dirty && hasDraft)} className={btnSecondary}
                title={!canSave ? publishHint : undefined}>
                Taslak kaydet
              </button>
              <button type="button" onClick={() => setConfirm('publish')} disabled={!canSave || nothingChanged} className={btnPrimary}
                title={publishHint}>
                Yayınla
              </button>
            </div>
            {publishHint && <p className="-mt-3 text-right text-xs text-slate-400">{publishHint}</p>}
          </div>

          {!isBase && (
            <div className="lg:sticky lg:top-4">
              <Card title="Önizleme" overflowVisible padded={false}
                actions={(
                  <div className="flex items-center gap-2">
                    {canSimulate && (
                      <button type="button" onClick={() => setSimOpen(true)} title="Formülü başka kırılımlarda dene; hiçbir şey kaydedilmez"
                        className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-semibold border border-slate-300 text-slate-700 hover:bg-slate-50 dark:border-white/25 dark:text-slate-100 dark:hover:bg-white/10">
                        <HiBeaker className="w-3.5 h-3.5" /> Simüle et
                      </button>
                    )}
                    <div className="w-36"><SingleDropdown value={group} options={groups.map(g => ({ value: g, label: g }))} onChange={setGroup} loading={groups.length === 0} /></div>
                  </div>
                )}>
                {!valid ? (
                  <p className="px-5 py-10 text-center text-sm text-slate-400">Hesabı tamamlayınca rakamlar burada görünür.</p>
                ) : preview.status === 'error' ? (
                  <p className="px-5 py-6 text-sm text-red-600 dark:text-red-400">{preview.error}</p>
                ) : !data || !edited ? (
                  <p className="px-5 py-10 text-center text-sm text-slate-400">Hesaplanıyor…</p>
                ) : (
                  <div className={`px-2 py-1 transition-opacity ${preview.status === 'loading' ? 'opacity-50' : ''}`}>
                    <PreviewTable rows={data.rows} code={edited.code} format={format} decimals={decimals}
                      isNew={firstPublish} dangerAbove={summary.dangerAbove} />
                    {affected.length > 0 && (
                      <p className="px-3 py-2.5 text-sm text-amber-700 dark:text-amber-300">
                        Bu değişiklik {affected.join(', ')} ölçüsünü de değiştirir.
                      </p>
                    )}
                  </div>
                )}
              </Card>
            </div>
          )}
        </div>
      )}

      {simOpen && (
        <EditorSimulation onClose={() => setSimOpen(false)} measureCode={measure.code} formula={formula}
          groups={groups} initialGroup={group} canExport={hasPermission('Profitability.Report.Export')} />
      )}

      {confirm === 'publish' && (
        <NoteConfirmModal
          title={`"${name.trim()}" yayınlansın mı?`}
          description="Herkesin raporu hemen değişir. Gerekirse Geçmiş'ten eski hâline dönebilirsiniz."
          warning={affected.length ? `${affected.join(', ')} ölçüsü de değişecek.` : null}
          noteLabel={firstPublish ? 'Neden ekleniyor?' : 'Neden değiştiriliyor?'}
          notePlaceholder={firstPublish ? 'Aktüerya hasar/prim takibini istedi' : "Muallak hasarın %90'ı alınacak (aktüer kararı)"}
          initialNote={draftNote}
          confirmText="Yayınla" busy={busy}
          onClose={() => setConfirm(null)} onConfirm={publish}>
          {changes.length > 0 && (
            <ul className="mt-4 space-y-1 text-xs text-slate-600 dark:text-slate-300">
              {changes.map(c => <li key={c}>{c}</li>)}
            </ul>
          )}
          {firstPublish && (
            <label className="mt-4 flex items-center gap-2 text-sm text-slate-700 dark:text-slate-200 cursor-pointer">
              <input type="checkbox" checked={addToReport} onChange={e => setAddToReport(e.target.checked)} className="accent-emerald-500" />
              Raporun sonuna sütun olarak ekle
            </label>
          )}
        </NoteConfirmModal>
      )}

      {confirm === 'discard' && (
        <ConfirmModal isOpen variant="danger" title="Taslağı sil"
          description={firstPublish
            ? `"${name.trim()}" hiç yayınlanmadı; taslak silinirse ölçü de silinir.`
            : 'Kaydedilmiş taslak silinir; yayındaki hâli aynen kalır.'}
          confirmText="Taslağı sil" cancelText="Vazgeç" loading={busy}
          onCancel={() => setConfirm(null)} onConfirm={discard} />
      )}

      {blocker.state === 'blocked' && (
        <ConfirmModal isOpen variant="warning" title="Kaydedilmemiş değişiklikler"
          description="Değişiklikleriniz kaybolacak. Saklamak için &quot;Taslak kaydet&quot;i kullanın."
          confirmText="Kaydetmeden çık" cancelText="Sayfada kal"
          onCancel={() => blocker.reset()} onConfirm={() => blocker.proceed()} />
      )}
    </div>
  )
}

function snapshotOf(kind, selection, form) {
  return JSON.stringify({ kind, formula: kind ? buildFormula(kind, selection) : '', form })
}
