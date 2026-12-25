import { useEffect, useState } from 'react'
import { checkMeasureFormula, getProfitabilityValues, previewMeasure } from '../../../../api/profitabilityApi'
import { errorText } from '../measureUi'

/**
 * Formülü yazarken/seçerken sunucuda denetler (kısa gecikmeyle). Geçerliyse
 * sunucunun anlatımı da gelir: cümle, simgeli formül, birim, uyarılar, içerik ağacı.
 */
export function useFormulaCheck(measureId, formula) {
  const [check, setCheck] = useState({ status: 'idle' })

  useEffect(() => {
    const controller = new AbortController()
    const timer = setTimeout(() => {
      if (!formula) { setCheck({ status: 'idle' }); return }
      setCheck(c => ({ ...c, status: 'checking' }))
      checkMeasureFormula(measureId, formula, controller.signal)
        .then(res => {
          const r = res.data.value
          setCheck(r.valid ? { status: 'valid', formula, ...r } : { status: 'invalid', formula, error: r.error })
        })
        .catch(err => {
          if (!controller.signal.aborted) setCheck({ status: 'invalid', formula, error: errorText(err, 'Formül denetlenemedi.') })
        })
    }, 450)
    return () => { clearTimeout(timer); controller.abort() }
  }, [measureId, formula])

  return check
}

/** Önizleme filtresi için ürün grupları; varsayılan KASKO. */
export function useProductGroups() {
  const [groups, setGroups] = useState([])
  const [group, setGroup] = useState('')

  useEffect(() => {
    const controller = new AbortController()
    getProfitabilityValues('PRODUCT_GROUP', [], controller.signal)
      .then(res => {
        const values = (res.data.value.values ?? []).filter(v => v !== null)
        setGroups(values)
        setGroup(g => g || (values.includes('KASKO') ? 'KASKO' : values[0] ?? ''))
      })
      .catch(() => {})
    return () => controller.abort()
  }, [])

  return { groups, group, setGroup }
}

/**
 * Geçerli formülün gerçek rakamlarla sonucu (yıllara göre). Rapor değişmez;
 * rakamlar ekrandaki raporla aynı yoldan, çoğunlukla önbellekten gelir.
 * draft: { name, formula, format, decimals }; formül geçerli değilse çalışmaz.
 */
export function useLivePreview(measureId, draft, group, enabled) {
  const [state, setState] = useState({ status: 'idle' })
  const key = JSON.stringify([measureId, draft, group])

  useEffect(() => {
    if (!enabled || !group) return
    const controller = new AbortController()
    const timer = setTimeout(() => {
      setState(s => ({ ...s, status: 'loading' }))
      const payload = {
        name: draft.name,
        formula: draft.formula,
        format: draft.format,
        decimals: draft.decimals,
        description: null,
        dangerAbove: null,
        changeNote: null,
      }
      previewMeasure(measureId, payload, [{ column: 'PRODUCT_GROUP', values: [group], exclude: false }], controller.signal)
        .then(res => setState({ status: 'ready', data: res.data.value, key }))
        .catch(err => {
          if (!controller.signal.aborted) setState({ status: 'error', error: errorText(err, 'Örnek hesap yapılamadı.') })
        })
    }, 600)
    return () => { clearTimeout(timer); controller.abort() }
    // key, draft/group/measureId'nin içeriğini taşır; nesne kimliği her çizimde değişir.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [key, enabled])

  return enabled ? state : { status: 'idle' }
}
