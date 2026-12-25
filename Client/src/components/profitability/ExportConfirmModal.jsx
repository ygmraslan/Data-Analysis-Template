import ViewModal, { btnGhost, btnPrimary } from './ViewModal'
import { summarizeView } from './viewSummary'

// summarizeView'in filtre dışı satırları; kapsamda gösterilmez, kendi satırlarında anlatılır.
const NOT_FILTERS = new Set(['Satır alanları', 'Sütunlar', 'Grafik'])

// Ardışık uzun yıl listesi aralık olarak: "2018–2027 (10 yıl)".
function yearsText(years) {
  const numeric = years.map(Number)
  const contiguous = numeric.every((y, i) => i === 0 || y === numeric[i - 1] + 1)
  return years.length > 4 && contiguous ? `${years[0]}–${years.at(-1)} (${years.length} yıl)` : years.join(' / ')
}

/**
 * "Excel İndir" onayı: indirilecek dosyada ne olacağının özeti (kapsam, yıllar ve
 * özetin kıyası, tablo, grafik, sayfalar). Excel ekranda uygulanmış hâli alır;
 * üstte uygulanmamış filtre varsa söylenir.
 */
export default function ExportConfirmModal({
  state, definition, report, seriesColumn, selectedYear, visibleCount, pendingChanges, loading, onConfirm, onClose,
}) {
  const nameOf = (column) => definition?.groupableFields.find(f => f.column === column)?.displayName ?? column

  // Kapsam: yıl filtresi dışındaki filtreler (yıllar Kıyas satırında).
  const { [seriesColumn]: _years, ...otherFilters } = state.filters ?? {}
  const scope = summarizeView({ ...state, filters: otherFilters }, definition).lines
    .filter(l => !NOT_FILTERS.has(l.label))
  const chartLine = summarizeView(state, definition).lines.find(l => l.label === 'Grafik')

  // Özet yılı Excel'deki kuralla: seçili yıl, yoksa en son yıl; kıyası bir önceki yıl (seçiliyse).
  const years = report.series.map(n => n.key).filter(k => k !== null)
  const summaryYear = years.includes(selectedYear) ? selectedYear : years[years.length - 1]
  const previous = summaryYear && years.includes(String(Number(summaryYear) - 1)) ? String(Number(summaryYear) - 1) : null
  const compare = years.length === 0
    ? 'Veri yok'
    : `${yearsText(years)} ${years.length > 1 ? 'kıyaslanıyor' : 'yalnız'} · özet ${summaryYear}${previous ? ` (${previous} ile)` : ' (önceki yıl seçili değil)'}`

  const total = (definition?.measures ?? []).filter(m => m.inReport).length
  const table = `${state.rowFields.map(nameOf).join(' › ')} · ${total} sütun${
    visibleCount < total ? ` (ekranda ${visibleCount} görünür; Excel'de hepsi)` : ''}`


  const lines = [
    { label: 'Kapsam', value: scope.length ? scope.map(l => `${l.label}: ${l.value}`).join(' · ') : 'Filtre yok', exclude: false },
    { label: 'Kıyas', value: compare },
    { label: 'Tablo', value: table },
    { label: 'Grafik', value: chartLine?.value ?? '—' },
    { label: 'Sayfalar', value: 'Rapor · Grafik · Kırılım · Veri · Tanımlar' },
  ]

  return (
    <ViewModal open onClose={loading ? () => {} : onClose}
      title="Excel indirilsin mi?"
      subtitle="Dosya ekranda uygulanmış seçimle hazırlanır."
      footer={<>
        <button type="button" onClick={onClose} disabled={loading} className={btnGhost}>Vazgeç</button>
        <button type="button" onClick={onConfirm} disabled={loading} className={btnPrimary}>
          {loading ? 'Hazırlanıyor…' : 'Onayla ve indir'}
        </button>
      </>}>
      <dl className="rounded-lg border border-slate-200 dark:border-white/10 divide-y divide-slate-100 dark:divide-white/5 text-xs">
        {lines.map(l => (
          <div key={l.label} className="flex gap-3 px-3 py-2">
            <dt className="w-20 flex-shrink-0 font-medium text-slate-500 dark:text-slate-400">{l.label}</dt>
            <dd className="text-slate-700 dark:text-slate-200 break-words min-w-0">{l.value}</dd>
          </div>
        ))}
      </dl>
      {pendingChanges && (
        <p className="mt-3 text-xs text-amber-600 dark:text-amber-400">
          Üstteki filtrelerde henüz uygulanmamış değişiklikler var; Excel'e girmez. Dahil etmek için önce Uygula'ya basın.
        </p>
      )}
    </ViewModal>
  )
}
