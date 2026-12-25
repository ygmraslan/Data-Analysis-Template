import KpiCard from '../ui/KpiCard'
import { SkeletonBlock, SkeletonCard, SkeletonRow } from '../ui/Skeleton'

const KpiSkeleton = () => (
  <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
    {[1, 2, 3, 4].map(i => (
      <SkeletonCard key={i}>
        <SkeletonBlock width="w-24" height="h-3" />
        <SkeletonBlock width="w-16" height="h-2.5" className="mt-1" />
        <SkeletonBlock width="w-32" height="h-8" className="mt-3 mb-2" />
        <SkeletonRow className="mt-1">
          <SkeletonBlock width="w-4" height="h-3" rounded="rounded-sm" />
          <SkeletonBlock width="w-12" height="h-3" />
          <SkeletonBlock width="w-24" height="h-3" />
        </SkeletonRow>
      </SkeletonCard>
    ))}
  </div>
)

const TeklifIcon = (
  <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
    <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
    <polyline points="14 2 14 8 20 8" />
  </svg>
)

const PoliceIcon = (
  <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
    <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z" />
    <polyline points="14 2 14 8 20 8" />
    <path d="M9 15l2 2 4-4" />
  </svg>
)

const OranIcon = (
  <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
    <line x1="19" y1="5" x2="5" y2="19" />
    <circle cx="6.5" cy="6.5" r="2.5" />
    <circle cx="17.5" cy="17.5" r="2.5" />
  </svg>
)

const PrimIcon = (
  <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
    <line x1="12" y1="1" x2="12" y2="23" />
    <path d="M17 5H9.5a3.5 3.5 0 0 0 0 7h5a3.5 3.5 0 0 1 0 7H6" />
  </svg>
)

const fmtAdet = (n) => Number(n ?? 0).toLocaleString('tr-TR')

const fmtOran = (n) =>
  n === null || n === undefined
    ? '—'
    : `%${Number(n).toLocaleString('tr-TR', { maximumFractionDigits: 2 })}`

const fmtPara = (n) => {
  if (n === null || n === undefined) return '—'
  const v = Number(n)
  if (v >= 1_000_000_000) return `${(v / 1_000_000_000).toLocaleString('tr-TR', { maximumFractionDigits: 2 })} Mr ₺`
  if (v >= 1_000_000)     return `${(v / 1_000_000).toLocaleString('tr-TR', { maximumFractionDigits: 1 })} M ₺`
  return `${v.toLocaleString('tr-TR', { maximumFractionDigits: 0 })} ₺`
}

/** KpiCard tam sayı bekliyor; ondalık değişimler okunabilir olsun diye yuvarlanır. */
const yuvarla = (n, basamak = 1) =>
  n === null || n === undefined ? undefined : Number(Number(n).toFixed(basamak))

export default function YearlyKpiSection({ data, loading }) {
  if (loading) return <KpiSkeleton />
  if (!data?.yontemler?.length) return null

  // KPI'da tek bir yöntem gösterilir; kart başına iki sayı koymak göstergeyi okunmaz yapar.
  const seri   = data.yontemler[0]
  const onceki = seri.toplam.onceki
  const simdi  = seri.toplam.simdi

  const donem = `${data.oncekiYil} / ${data.yil} · ilk ${data.kapsananAy} ay`
  const oncekiDonem = `${data.oncekiYil} aynı dönem`

  // Geçmiş yıl boşsa kıyas rozeti gösterilmez; "%100 artış" demek yanıltıcı olur.
  const kiyasVar = onceki.teklifAdedi > 0 || onceki.policeAdedi > 0

  const rozet = (deger) => (kiyasVar ? yuvarla(deger) : undefined)

  return (
    <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
      <KpiCard
        label="Teklif Adedi"
        value={fmtAdet(simdi.teklifAdedi)}
        weekRange={donem}
        change={rozet(seri.toplam.teklifDegisim)}
        changeSuffix="%"
        changeLabel={`${data.oncekiYil} aynı döneme göre`}
        iconColor="blue"
        icon={TeklifIcon}
        prevValue={kiyasVar ? fmtAdet(onceki.teklifAdedi) : 'Veri yok'}
        prevWeekRange={oncekiDonem}
      />

      <KpiCard
        label="Poliçe Adedi"
        value={fmtAdet(simdi.policeAdedi)}
        weekRange={donem}
        change={rozet(seri.toplam.policeDegisim)}
        changeSuffix="%"
        changeLabel={`${data.oncekiYil} aynı döneme göre`}
        iconColor="emerald"
        icon={PoliceIcon}
        prevValue={kiyasVar ? fmtAdet(onceki.policeAdedi) : 'Veri yok'}
        prevWeekRange={oncekiDonem}
      />

      <KpiCard
        label="Poliçeleşme Oranı"
        value={fmtOran(simdi.policelesmeOrani)}
        weekRange={donem}
        change={rozet(seri.toplam.oranFarkiPuan)}
        changeSuffix=" puan"
        changeLabel={`${data.oncekiYil} aynı döneme göre`}
        iconColor="amber"
        icon={OranIcon}
        prevValue={kiyasVar ? fmtOran(onceki.policelesmeOrani) : 'Veri yok'}
        prevWeekRange={oncekiDonem}
      />

      <KpiCard
        label="Yazılan Prim"
        value={fmtPara(simdi.yazilanPrim)}
        weekRange={donem}
        change={rozet(seri.toplam.primDegisim)}
        changeSuffix="%"
        changeLabel={`${data.oncekiYil} aynı döneme göre`}
        iconColor="purple"
        icon={PrimIcon}
        prevValue={kiyasVar ? fmtPara(onceki.yazilanPrim) : 'Veri yok'}
        prevWeekRange={oncekiDonem}
      />
    </div>
  )
}
