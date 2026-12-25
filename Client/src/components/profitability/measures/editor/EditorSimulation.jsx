import { useEffect, useMemo, useState } from 'react'
import { getProfitabilityDefinition } from '../../../../api/profitabilityApi'
import { SingleDropdown } from '../../../customSegment/Dropdown'
import SimulationModal from '../../SimulationModal'

const YEAR_ROWS = ['YEAR']

/**
 * Ölçü editöründen açılan simülasyon: rapor ekranındaki filtreler burada olmadığı için
 * ürün grubu pencerenin içinde seçilir; satır alanları sonuç matrisinden eklenir. Ölçü
 * ve rapor tanımı (yayındaki formüller, gruplanabilir alanlar) pencere açılınca bir kez alınır.
 */
export default function EditorSimulation({ onClose, measureCode, formula, groups, initialGroup, canExport }) {
  const [definition, setDefinition] = useState(null)
  const [error, setError] = useState('')
  const [group, setGroup] = useState(initialGroup)

  useEffect(() => {
    const controller = new AbortController()
    getProfitabilityDefinition(controller.signal)
      .then(res => setDefinition(res.data.value))
      .catch(() => { if (!controller.signal.aborted) setError('Rapor tanımı alınamadı.') })
    return () => controller.abort()
  }, [])

  const filters = useMemo(() => (group ? [{ column: 'PRODUCT_GROUP', values: [group], exclude: false }] : null), [group])

  if (!definition) {
    return error ? <p className="text-xs text-red-600">{error}</p> : null
  }

  const controls = (
    <div className="w-64">
      <SingleDropdown label="Ürün grubu" value={group} options={groups.map(g => ({ value: g, label: g }))} onChange={setGroup}
        loading={groups.length === 0} />
    </div>
  )

  return (
    <SimulationModal open onClose={onClose}
      measures={definition.measures}
      initialCode={measureCode}
      initialFormula={formula}
      filters={filters}
      groupBy={YEAR_ROWS}
      groupableFields={definition.groupableFields}
      maxRowFields={definition.maxRowFields || 3}
      contextControls={controls}
      canExport={canExport} />
  )
}
