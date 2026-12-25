import { useEffect, useRef } from 'react'
import { HiX } from 'react-icons/hi'
import errorMessages from '../../utils/errorMessages'
import { formatDate } from '../../utils/formatDate'
import { browserOf, personOf } from './logDefs'
import { ResultTag } from './LogTable'

const time = (d) => new Date(d).toLocaleTimeString('tr-TR', { hour: '2-digit', minute: '2-digit', second: '2-digit' })

function facts(row, isAudit) {
  const d = row.details ?? {}
  const unknown = !row.fullName
  return [
    ['Tarih', formatDate(row.createdDate)],
    ['Kullanıcı', unknown ? personOf(row) : `${row.fullName} (${row.roleName})`],
    ['E-posta', row.email],
    ...(isAudit ? [
      ['İşlem yapılan', row.target],
      ['Ekran', row.module],
      ['Filtreler', d.filters],
      ['İndirilen', d.rowCount != null && `${d.rowCount.toLocaleString('tr-TR')} kayıt`],
      ['Dosya', d.fileName],
      ['Eksik yetki', d.missingPermission],
      ['Neden', errorMessages[d.reasonCode] ?? d.reason],
      ['Hata kodu', row.result === 3 && row.statusCode],
      ['Veri yükleme', row.category === 3 && row.viewCount > 1 && `${row.viewCount.toLocaleString('tr-TR')} kez`],
      ['Son görüntüleme', row.lastSeenDate && formatDate(row.lastSeenDate)],
    ] : []),
    ['IP adresi', row.ipAddress],
    ['Tarayıcı', browserOf(row)],
  ].filter(([, v]) => v || v === 0)
}

function MiniTable({ title, heads, rows }) {
  return (
    <section className="px-5 pb-4">
      <h3 className="mb-2 text-[13px] font-semibold text-slate-800 dark:text-white">{title}</h3>
      <table className="w-full text-[13px] border border-slate-200 dark:border-white/10">
        <thead>
          <tr className="text-left text-xs text-slate-500 dark:text-slate-400 bg-slate-50 dark:bg-white/5">
            {heads.map(h => <th key={h} className="px-3 py-2 font-semibold">{h}</th>)}
          </tr>
        </thead>
        <tbody>
          {rows.map((cells, i) => (
            <tr key={i} className="align-top border-t border-slate-100 dark:border-white/8">
              {cells.map((c, j) => <td key={j} className="px-3 py-2 tabular-nums break-words">{c || 'Yok'}</td>)}
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  )
}

/** Bir kaydın ayrıntısı; alttaki düğmeler listeyi o kişiye ya da IP'ye süzer. */
export default function LogDetail({ tab, isAudit, row, canSwitch, onPerson, onSwitch, onIp, onClose }) {
  const ref = useRef(null)
  useEffect(() => {
    const dialog = ref.current
    dialog.showModal()
    return () => dialog.close()
  }, [])

  const changes = row.details?.changes
  const button = 'px-3 py-2 rounded-lg border border-slate-200 dark:border-white/15 text-xs font-semibold text-slate-700 dark:text-slate-200 hover:bg-slate-50 dark:hover:bg-white/10'

  return (
    <dialog ref={ref} aria-labelledby="log-detail-title" onCancel={e => { e.preventDefault(); onClose() }}
      onClick={e => { if (e.target === ref.current) onClose() }}
      className="m-auto p-0 w-[min(640px,calc(100vw-2rem))] max-h-[calc(100vh-3rem)] overflow-auto rounded-2xl border border-slate-200 dark:border-white/10 bg-white dark:bg-[#0d1f3c] text-slate-600 dark:text-slate-300 dark:[color-scheme:dark] backdrop:bg-black/50">
      <header className="flex items-start justify-between gap-4 px-5 pt-4 pb-3 border-b border-slate-200 dark:border-white/10">
        <div className="space-y-1.5">
          <h2 id="log-detail-title" className="text-[15px] font-semibold text-slate-800 dark:text-white">{row.sentence}</h2>
          <ResultTag tab={tab} result={row.result} />
        </div>
        <button type="button" onClick={onClose} aria-label="Kapat" className="w-8 h-8 flex-shrink-0 grid place-content-center rounded-lg hover:bg-slate-100 dark:hover:bg-white/10">
          <HiX className="w-4 h-4" />
        </button>
      </header>

      <dl className="grid grid-cols-[105px_minmax(0,1fr)] sm:grid-cols-[130px_minmax(0,1fr)] gap-x-3 gap-y-2 px-5 py-4 text-[13px]">
        {facts(row, isAudit).map(([name, value]) => (
          <div key={name} className="contents">
            <dt className="font-semibold text-slate-500 dark:text-slate-400">{name}</dt>
            <dd className="text-slate-800 dark:text-slate-100 break-words tabular-nums">{value}</dd>
          </div>
        ))}
      </dl>

      {changes?.length > 0 && (
        <MiniTable title="Ne değişti" heads={['Alan', 'Önce', 'Sonra']} rows={changes.map(c => [c.field, c.before, c.after])} />
      )}
      {row.steps?.length > 0 && (
        <MiniTable title="Adımlar" heads={['Saat', 'Adım']} rows={row.steps.map(s => [time(s.at), s.text])} />
      )}

      <footer className="flex flex-wrap gap-2 px-5 py-3.5 border-t border-slate-200 dark:border-white/10">
        {row.email && (
          <button type="button" onClick={onPerson} className={button}>
            {isAudit ? 'Bu kişinin işlemleri' : row.fullName ? 'Bu kişinin girişleri' : 'Bu e-postanın denemeleri'}
          </button>
        )}
        {canSwitch && row.fullName && (
          <button type="button" onClick={onSwitch} className={button}>{isAudit ? 'Giriş hareketlerine geç' : 'Yaptığı işlemlere geç'}</button>
        )}
        {row.ipAddress && <button type="button" onClick={onIp} className={button}>{"Bu IP'nin kayıtları"}</button>}
      </footer>
    </dialog>
  )
}
