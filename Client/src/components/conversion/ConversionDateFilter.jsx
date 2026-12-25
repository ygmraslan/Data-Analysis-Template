import Card from '../ui/Card'
import DateField from '../ui/DateField'
import useConversionStore, { SORT_TC, SORT_SASI } from '../../store/conversionStore'

const MAX_DAYS = 92

const pad   = (n) => String(n).padStart(2, '0')
const toIso = (d) => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
const fromIso = (s) => { const [y, m, d] = s.split('-').map(Number); return new Date(y, m - 1, d) }
const addDays = (s, n) => { const d = fromIso(s); d.setDate(d.getDate() + n); return toIso(d) }

// Store ve API bitişi HARİÇ tutar (tarih < endDate); kullanıcı ise son günü seçer.
// Tarih seçilmemişken null taşınır, dönüşümler de null döner.
const toInclusive = (isoExclusive) => (isoExclusive ? addDays(isoExclusive, -1) : null)
const toExclusive = (isoInclusive) => (isoInclusive ? addDays(isoInclusive, 1) : null)

const ETIKET = 'block text-xs font-semibold text-slate-400 dark:text-slate-500 uppercase tracking-wide mb-2'

const SECENEK = (secili) =>
  `px-3 py-1.5 rounded-md text-xs font-semibold transition-all ${
    secili
      ? 'bg-white dark:bg-white/15 text-slate-800 dark:text-white shadow-sm'
      : 'text-slate-500 dark:text-slate-400 hover:text-slate-700 dark:hover:text-slate-200'
  }`

export default function ConversionDateFilter({ busy = false }) {
  const pendingStartDate = useConversionStore(s => s.pendingStartDate)
  const pendingEndDate   = useConversionStore(s => s.pendingEndDate)
  const sortBy           = useConversionStore(s => s.sortBy)
  const mebdeDahil       = useConversionStore(s => s.mebdeDahil)
  const setMebdeDahil    = useConversionStore(s => s.setMebdeDahil)
  const setPendingRange  = useConversionStore(s => s.setPendingRange)
  const setSortBy        = useConversionStore(s => s.setSortBy)
  const apply            = useConversionStore(s => s.apply)

  const startDate = useConversionStore(s => s.startDate)
  const endDate   = useConversionStore(s => s.endDate)

  // Kullanıcı son günü seçer; store hariç sınır tutar.
  const bitisDahil = toInclusive(pendingEndDate)

  const tamSecim = Boolean(pendingStartDate && pendingEndDate)

  const hasChanges =
    tamSecim && (startDate === null ||
                 pendingStartDate !== startDate ||
                 pendingEndDate !== endDate)

  const gunSayisi = tamSecim
    ? Math.round((fromIso(bitisDahil) - fromIso(pendingStartDate)) / 86_400_000) + 1
    : 0

  const cokGenis = gunSayisi > MAX_DAYS

  return (
    // Takvim panelleri karttan taşar; overflow-hidden onları keser.
    <Card overflowVisible>
      <div className="flex flex-wrap items-end gap-x-6 gap-y-4">

        <div className="w-40">
          <p className={ETIKET}>Başlangıç</p>
          <DateField
            value={pendingStartDate}
            max={bitisDahil}
            placeholder="Seçiniz"
            disabled={busy}
            clearable={false}
            onChange={iso => iso && setPendingRange(iso, pendingEndDate)}
          />
        </div>

        <div className="w-40">
          <p className={ETIKET}>Bitiş</p>
          <DateField
            value={bitisDahil}
            min={pendingStartDate}
            placeholder="Seçiniz"
            disabled={busy}
            clearable={false}
            onChange={iso => iso && setPendingRange(pendingStartDate, toExclusive(iso))}
          />
        </div>

        <div>
          <p className={ETIKET}>Mebdeinden İptal</p>
          <div className="flex items-center gap-1 bg-slate-100 dark:bg-white/8 rounded-lg p-1 h-9">
            {[
              { value: false, label: 'Hariç', title: 'Mebdeinden iptaller poliçe adedinden düşülür' },
              { value: true,  label: 'Dahil', title: 'Mebdeinden iptaller poliçe olarak sayılır' },
            ].map(opt => (
              <button
                key={opt.label}
                type="button"
                title={opt.title}
                onClick={() => setMebdeDahil(opt.value)}
                className={SECENEK(mebdeDahil === opt.value)}
              >
                {opt.label}
              </button>
            ))}
          </div>
        </div>

        <div>
          <p className={ETIKET}>Sıralama</p>
          <div className="flex items-center gap-1 bg-slate-100 dark:bg-white/8 rounded-lg p-1 h-9">
            {[
              { key: SORT_TC,   label: 'TC Kimlik' },
              { key: SORT_SASI, label: 'Şasi No' },
            ].map(opt => (
              <button
                key={opt.key}
                type="button"
                onClick={() => setSortBy(opt.key)}
                className={SECENEK(sortBy === opt.key)}
              >
                {opt.label}
              </button>
            ))}
          </div>
        </div>

        <button
          type="button"
          onClick={apply}
          disabled={busy || !hasChanges || cokGenis}
          className={`h-9 px-6 rounded-lg text-sm font-semibold text-white transition-colors disabled:opacity-50 ${
            hasChanges && !cokGenis
              ? 'bg-emerald-500 hover:bg-emerald-600'
              : 'bg-slate-300 dark:bg-white/10'
          }`}
        >
          {busy ? 'Yükleniyor...' : 'Uygula'}
        </button>

        <p className="w-full text-xs">
          {!tamSecim ? (
            <span className="text-slate-400 dark:text-slate-500">
              Raporu görmek için başlangıç ve bitiş tarihlerini seçip Uygula'ya basın.
            </span>
          ) : cokGenis ? (
            <span className="text-red-500">
              Tarih aralığı en fazla {MAX_DAYS} gün olabilir ({gunSayisi} gün seçildi).
            </span>
          ) : (
            <span className="text-slate-400 dark:text-slate-500">
              Seçilen aralık {gunSayisi} gün. Başlangıç ve bitiş günleri dahildir.
            </span>
          )}
        </p>
      </div>
    </Card>
  )
}
