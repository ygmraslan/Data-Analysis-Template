import { useState, useEffect } from 'react'
import { getCustomerRecords } from '../../api/conversionApi'
import { SkeletonBlock } from '../ui/Skeleton'

const fmtDate = (s) => {
  if (!s) return '—'
  const d = new Date(s)
  return isNaN(d) ? '—' : d.toLocaleDateString('tr-TR')
}

const fmtMoney = (n) =>
  n === null || n === undefined ? '—' : Number(n).toLocaleString('tr-TR', { maximumFractionDigits: 0 })

const TUR = {
  T: { label: 'Teklif', cls: 'bg-slate-100 dark:bg-white/8 text-slate-500 dark:text-slate-400' },
  K: { label: 'Poliçe', cls: 'bg-emerald-500 text-white' },
  I: { label: 'İptal',  cls: 'bg-red-100 dark:bg-red-500/20 text-red-600 dark:text-red-400' },
}

export default function CustomerDetailModal({ customer, startDate, endDate, onClose }) {
  const [records, setRecords] = useState(null)
  const [loading, setLoading] = useState(true)
  const [error, setError]     = useState('')

  useEffect(() => {
    if (!customer?.tcKimlik) return

    const controller = new AbortController()
    setLoading(true)
    setError('')

    getCustomerRecords(customer.tcKimlik, controller.signal)
      .then(res => {
        if (controller.signal.aborted) return
        setRecords(res.data)
        setLoading(false)
      })
      .catch(err => {
        if (controller.signal.aborted || err.code === 'ERR_CANCELED') return
        setError('Müşteri kayıtları yüklenemedi.')
        setLoading(false)
      })

    document.body.style.overflow = 'hidden'
    return () => {
      controller.abort()
      document.body.style.overflow = ''
    }
  }, [customer?.tcKimlik])

  useEffect(() => {
    const onEsc = (e) => { if (e.key === 'Escape') onClose?.() }
    document.addEventListener('keydown', onEsc)
    return () => document.removeEventListener('keydown', onEsc)
  }, [onClose])

  if (!customer) return null

  const teklifler = records?.filter(r => r.iptKayit === 'T' && r.netPrim > 0) ?? []
  const enDusuk   = teklifler.length ? Math.min(...teklifler.map(r => r.netPrim)) : null
  const satilan   = records?.find(r => r.iptKayit === 'K' && r.policeAdedi === 1)?.netPrim ?? null
  const fark      = enDusuk && satilan ? ((satilan - enDusuk) / enDusuk) * 100 : null

  const donemDisi = (tarih) => {
    if (!tarih || !startDate || !endDate) return false
    const d = tarih.slice(0, 10)
    return d < startDate || d >= endDate
  }

  const TH = 'px-3 py-2.5 text-xs font-semibold uppercase tracking-wide whitespace-nowrap text-slate-400 dark:text-slate-500'
  const TD = 'px-3 py-2.5 text-xs whitespace-nowrap'

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4">
      <div
        className="absolute inset-0 bg-black/40 dark:bg-black/60 backdrop-blur-sm"
        onClick={onClose}
      />

      <div className="relative w-full max-w-5xl max-h-[85vh] flex flex-col overflow-hidden bg-white dark:bg-[#002147] rounded-2xl shadow-2xl border border-slate-200 dark:border-white/8">

        {/* Başlık */}
        <div className="flex-shrink-0 flex items-start justify-between px-5 py-4 border-b border-slate-100 dark:border-white/10">
          <div>
            <h3 className="text-base font-bold text-slate-800 dark:text-white">
              {customer.sigortali || 'Sigortalı'}
            </h3>
            <p className="text-xs text-slate-400 dark:text-slate-500 mt-0.5 tabular-nums">
              {customer.tcKimlik}
              {customer.aracSayisi > 1 && ` · ${customer.aracSayisi} araç`}
            </p>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="text-slate-400 hover:text-slate-600 dark:hover:text-slate-200 flex-shrink-0"
          >
            <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
              <line x1="18" y1="6" x2="6" y2="18" /><line x1="6" y1="6" x2="18" y2="18" />
            </svg>
          </button>
        </div>

        {/* Gövde */}
        <div className="flex-1 min-h-0 overflow-auto">
          {loading && (
            <div className="p-5 space-y-2">
              {Array.from({ length: 5 }).map((_, i) => (
                <SkeletonBlock key={i} width="w-full" height="h-9" rounded="rounded-lg" />
              ))}
            </div>
          )}

          {!loading && error && (
            <p className="px-5 py-12 text-center text-sm text-red-400">{error}</p>
          )}

          {!loading && !error && !records?.length && (
            <p className="px-5 py-12 text-center text-sm text-slate-400">Kayıt bulunamadı.</p>
          )}

          {!loading && !error && records?.length > 0 && (
            <table className="w-full min-w-[900px] border-collapse text-xs">
              <thead className="sticky top-0 z-10 bg-white dark:bg-[#002147]">
                <tr className="border-b border-slate-100 dark:border-white/8">
                  <th className={`${TH} text-left pl-5`}>Tarih</th>
                  <th className={`${TH} text-left`}>Ürün</th>
                  <th className={`${TH} text-left`}>Tür</th>
                  <th className={`${TH} text-left`}>Araç</th>
                  <th className={`${TH} text-left`}>Plaka</th>
                  <th className={`${TH} text-right`}>Net Prim</th>
                  <th className={`${TH} text-right`}>Sigorta Bedeli</th>
                  <th className={`${TH} text-left`}>Acente</th>
                  <th className={`${TH} text-right pr-5`}>Basamak</th>
                </tr>
              </thead>
              <tbody>
                {records.map((r, i) => {
                  const tur    = TUR[r.iptKayit] ?? TUR.T
                  const disi   = donemDisi(r.tanzimTar)
                  const police = r.iptKayit === 'K' && r.policeAdedi === 1

                  return (
                    <tr
                      key={i}
                      className={`border-b border-slate-50 dark:border-white/4
                        ${police ? 'bg-emerald-50 dark:bg-emerald-500/10' : i % 2 === 1 ? 'bg-slate-50 dark:bg-white/2' : ''}
                        ${disi ? 'opacity-50' : ''}`}
                    >
                      <td className={`${TD} pl-5 text-left tabular-nums text-slate-600 dark:text-slate-300`}>
                        {fmtDate(r.tanzimTar)}
                        {disi && <span className="ml-2 text-[10px] text-slate-400">dönem dışı</span>}
                      </td>
                      <td className={`${TD} text-left font-semibold text-slate-700 dark:text-slate-200`}>
                        {r.brans}
                      </td>
                      <td className={`${TD} text-left`}>
                        <span className={`px-1.5 py-0.5 rounded text-[10px] font-semibold ${tur.cls}`}>
                          {tur.label}
                        </span>
                        {r.zeyilAdi && (
                          <span className="ml-2 text-[10px] text-slate-400">{r.zeyilAdi}</span>
                        )}
                      </td>
                      <td className={`${TD} text-left text-slate-600 dark:text-slate-300 max-w-[160px] truncate`}
                          title={`${r.marka || ''} ${r.model || ''}`.trim()}>
                        {`${r.marka || ''} ${r.model || ''}`.trim() || '—'}
                      </td>
                      <td className={`${TD} text-left text-slate-500 dark:text-slate-400`}>
                        {r.plaka || '—'}
                      </td>
                      <td className={`${TD} text-right tabular-nums ${
                        police ? 'font-bold text-emerald-700 dark:text-emerald-400' : 'text-slate-600 dark:text-slate-300'
                      }`}>
                        {fmtMoney(r.netPrim)}
                      </td>
                      <td className={`${TD} text-right tabular-nums text-slate-600 dark:text-slate-300`}>
                        {fmtMoney(r.sigortaBedeli)}
                      </td>
                      <td className={`${TD} text-left text-slate-500 dark:text-slate-400`}>
                        {r.acenteKodu || '—'}
                      </td>
                      <td className={`${TD} pr-5 text-right tabular-nums text-slate-500 dark:text-slate-400`}>
                        {r.basamak ?? '—'}
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          )}
        </div>

        {/* Alt şerit */}
        {!loading && !error && fark !== null && (
          <div className="flex-shrink-0 px-5 py-3 border-t border-slate-100 dark:border-white/10 bg-slate-50 dark:bg-white/4">
            <p className="text-xs text-slate-600 dark:text-slate-400">
              En düşük teklif{' '}
              <strong className="text-slate-800 dark:text-white tabular-nums">{fmtMoney(enDusuk)}</strong>
              {' · '}Satılan{' '}
              <strong className="text-emerald-600 dark:text-emerald-400 tabular-nums">{fmtMoney(satilan)}</strong>
              {' · '}Fark{' '}
              <strong className={fark < 0 ? 'text-emerald-600 dark:text-emerald-400' : 'text-red-500'}>
                {fark > 0 ? '+' : ''}%{Math.abs(fark).toFixed(1)}
              </strong>
            </p>
          </div>
        )}

      </div>
    </div>
  )
}
