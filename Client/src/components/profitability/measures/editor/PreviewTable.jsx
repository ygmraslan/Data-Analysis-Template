import { EMPTY, change, formatChange, formatMeasure, isImmatureYear, labelOf } from '../../format'

const compact = new Map()
function compactFormat(style, value) {
  if (!compact.has(style)) {
    compact.set(style, new Intl.NumberFormat('tr-TR', {
      style: style === 'Percent' ? 'percent' : 'decimal', notation: 'compact', maximumFractionDigits: 1,
    }))
  }
  return compact.get(style).format(value)
}

/**
 * Önizleme değeri: tutarda ₺, büyük değerler kısaltılmış (1,5 Mr ₺, 250 Mn ₺).
 * Dar sütunda uzun rakam okunmaz; tam değer üzerine gelince görünür.
 */
function show(value, format, decimals) {
  if (value === null || value === undefined) return EMPTY
  const abs = Math.abs(value)
  const big = format === 'Percent' ? abs >= 100 : abs >= 1e6
  const text = big ? compactFormat(format, value) : formatMeasure(value, { format, decimals })
  return format === 'Currency' ? `${text} ₺` : text
}

/**
 * Ölçünün yıllara göre rakamları. Düzenlemede raporda şu an görünen ile yeni hesap
 * yan yana ve farkı; yeni ölçüde yalnız değer. Eşiği aşan yeni değer kırmızı.
 */
export default function PreviewTable({ rows, code, format, decimals, isNew, dangerAbove }) {
  const isPercent = format === 'Percent'
  const num = 'px-3 py-2 text-right'
  const huge = isPercent && rows.some(r => Math.abs(r.draft[code] ?? 0) >= 10)

  return (
    <>
      <table className="w-full text-sm tabular-nums">
        <thead>
          <tr className="border-b border-slate-200 dark:border-white/10 text-xs text-slate-500 dark:text-slate-400">
            <th className="px-3 py-2 text-left font-medium">Yıl</th>
            {!isNew && <th className={`${num} font-medium`}>Şu an</th>}
            <th className={`${num} font-medium`}>{isNew ? 'Değer' : 'Yeni'}</th>
            {!isNew && <th className={`${num} font-medium`}>Fark</th>}
          </tr>
        </thead>
        <tbody>
          {rows.map(r => {
            const cur = r.current[code]
            const next = r.draft[code]
            const delta = isNew ? null : change(next, cur, isPercent)
            const differs = delta !== null && Math.abs(delta) >= 0.005
            const red = dangerAbove != null && next != null && next > dangerAbove
            const immature = !r.isTotal && isImmatureYear(r.key)
            return (
              <tr key={r.isTotal ? 'total' : r.key ?? 'blank'}
                className={`border-b last:border-b-0 border-slate-100 dark:border-white/5 ${r.isTotal ? 'font-semibold text-slate-900 dark:text-white' : 'text-slate-700 dark:text-slate-200'}`}>
                <td className={`px-3 py-2 ${immature ? 'text-slate-400' : ''}`}
                  title={immature ? 'Bu yılın hasarları henüz tamamlanmadı; rakam değişebilir.' : undefined}>
                  {r.isTotal ? 'Toplam' : labelOf(r.key)}
                </td>
                {!isNew && <td className={`${num} text-slate-500 dark:text-slate-400`} title={formatMeasure(cur, { format, decimals })}>{show(cur, format, decimals)}</td>}
                <td className={`${num} ${red ? 'text-red-600 dark:text-red-400 font-semibold' : ''}`} title={formatMeasure(next, { format, decimals })}>
                  {show(next, format, decimals)}
                </td>
                {!isNew && (
                  <td className={`${num} whitespace-nowrap ${differs ? 'text-slate-800 dark:text-slate-100' : 'text-slate-300 dark:text-slate-600'}`}>
                    {differs ? formatChange(delta, isPercent) : '—'}
                  </td>
                )}
              </tr>
            )
          })}
        </tbody>
      </table>
      {huge && (
        <p className="px-3 py-2.5 text-xs text-amber-700 dark:text-amber-300">
          Yüzdeler çok büyük çıkıyor; bu hesap bir oran değil gibi. Biçimi Sayı ya da Tutar yapmayı deneyin.
        </p>
      )}
    </>
  )
}
