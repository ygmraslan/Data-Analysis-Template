import { useState, useEffect, useRef } from 'react'
import { getConversionBreakdown } from '../../api/conversionApi'
import Card from '../ui/Card'
import PieChart from '../ui/PieChart'
import { SkeletonBlock, SkeletonCard } from '../ui/Skeleton'

// Sunucudaki ConversionDimension ile birebir; etiketler yalnızca görünüm.
const BOYUTLAR = [
  { key: 'Urun',          label: 'Ürün' },
  { key: 'Cinsiyet',      label: 'Cinsiyet' },
  { key: 'SigortaliYasi', label: 'Sigortalı Yaşı' },
  { key: 'AracYasi',      label: 'Araç Yaşı' },
  { key: 'Marka',         label: 'Marka' },
  { key: 'Il',            label: 'İl' },
]

/** Sunucudaki kırılım sorgusunun satır sınırı ile aynı olmalı. */
const BREAKDOWN_LIMIT = 15

const fmtAdet = (n) => Number(n ?? 0).toLocaleString('tr-TR')

const fmtOran = (n) =>
  n === null || n === undefined
    ? '—'
    : `%${Number(n).toLocaleString('tr-TR', { maximumFractionDigits: 2 })}`

const PieSkeleton = () => (
  <div className="grid grid-cols-1 lg:grid-cols-2 xl:grid-cols-3 gap-4">
    {BOYUTLAR.map(b => (
      <SkeletonCard key={b.key}>
        <SkeletonBlock width="w-28" height="h-3" />
        <div className="flex items-center gap-4 mt-4">
          <SkeletonBlock width="w-[130px]" height="h-[130px]" rounded="rounded-full" />
          <div className="flex-1 space-y-2">
            {[0, 1, 2, 3].map(i => <SkeletonBlock key={i} width="w-full" height="h-3" />)}
          </div>
        </div>
      </SkeletonCard>
    ))}
  </div>
)

/**
 * Bir boyutun poliçe dağılımı. Pasta payları poliçe adedinden hesaplanır;
 * teklif adedi ve poliçeleşme oranı pastanın altında ayrı durur çünkü oran
 * bir dağılım değildir — pastaya konursa paylar toplamı %100 olmaz.
 */
function BoyutKarti({ baslik, satirlar }) {
  const toplamPolice = satirlar.reduce((t, r) => t + (r.policeAdedi || 0), 0)

  // Sorgu en yüksek hacimli 15 değeri getiriyor. İl, marka gibi boyutlarda
  // bu bir alt küme demektir; paylar tüm poliçelerin değil, o 15'in içindeki
  // dağılımı gösterir. Söylenmezse yüzdeler yanlış okunur.
  const kirpilmis = satirlar.length >= BREAKDOWN_LIMIT

  if (toplamPolice === 0) {
    return (
      <Card title={baslik}>
        <p className="py-10 text-center text-sm text-slate-400 dark:text-slate-500">
          Bu kırılımda poliçe yok.
        </p>
      </Card>
    )
  }

  const items = satirlar
    .filter(r => r.policeAdedi > 0)
    .map(r => ({
      label: r.etiket,
      share: Math.round((r.policeAdedi / toplamPolice) * 1000) / 10,
      adet:  r.policeAdedi,
      oran:  r.policelesmeOrani,
    }))
    .sort((a, b) => b.share - a.share)

  // En yüksek ve en düşük poliçeleşme oranı; pastanın söylemediği şeyi söyler.
  const oranli = items.filter(i => i.oran !== null && i.oran !== undefined)
  const enIyi  = oranli.length ? oranli.reduce((a, b) => (b.oran > a.oran ? b : a)) : null
  const enKotu = oranli.length ? oranli.reduce((a, b) => (b.oran < a.oran ? b : a)) : null

  return (
    <Card
      title={baslik}
      subtitle={kirpilmis
        ? `En yüksek ${BREAKDOWN_LIMIT} değerde ${fmtAdet(toplamPolice)} poliçe`
        : `${fmtAdet(toplamPolice)} poliçe`}
    >
      <PieChart items={items} topN={5} />

      {kirpilmis && (
        <p className="mt-3 text-[11px] text-slate-400 dark:text-slate-500">
          Paylar, en yüksek hacimli {BREAKDOWN_LIMIT} değerin kendi içindeki dağılımıdır.
        </p>
      )}

      {enIyi && enKotu && enIyi.label !== enKotu.label && (
        <div className="mt-4 pt-3 border-t border-slate-100 dark:border-white/8 space-y-1">
          <div className="flex items-center justify-between gap-2 text-xs">
            <span className="text-slate-500 dark:text-slate-400 truncate">
              En yüksek poliçeleşme — {enIyi.label}
            </span>
            <span className="font-semibold text-emerald-600 dark:text-emerald-400 flex-shrink-0">
              {fmtOran(enIyi.oran)}
            </span>
          </div>
          <div className="flex items-center justify-between gap-2 text-xs">
            <span className="text-slate-500 dark:text-slate-400 truncate">
              En düşük poliçeleşme — {enKotu.label}
            </span>
            <span className="font-semibold text-red-500 dark:text-red-400 flex-shrink-0">
              {fmtOran(enKotu.oran)}
            </span>
          </div>
        </div>
      )}
    </Card>
  )
}

export default function ConversionPieSection({ startDate, endDate, mebdeDahil }) {
  const [sonuc, setSonuc] = useState({ anahtar: null, data: null, error: '' })
  const abort = useRef(null)

  const anahtar = startDate && endDate ? `${startDate}|${endDate}|${mebdeDahil}` : null

  useEffect(() => {
    if (!anahtar) return

    abort.current?.abort()
    const controller = new AbortController()
    abort.current = controller

    Promise
      .all(BOYUTLAR.map(b =>
        getConversionBreakdown(startDate, endDate, b.key, mebdeDahil, controller.signal)
          .then(res => ({ ...b, satirlar: res.data }))))
      .then(liste => {
        if (!controller.signal.aborted) setSonuc({ anahtar, data: liste, error: '' })
      })
      .catch(err => {
        if (controller.signal.aborted || err.code === 'ERR_CANCELED') return
        setSonuc({
          anahtar,
          data: null,
          error: err.response?.data?.message || 'Dağılım verileri yüklenemedi.',
        })
      })

    return () => controller.abort()
  }, [anahtar, startDate, endDate, mebdeDahil])

  if (!anahtar) return null
  if (sonuc.anahtar !== anahtar) return <PieSkeleton />

  if (sonuc.error) {
    return (
      <Card>
        <p className="py-10 text-center text-sm text-red-500">{sonuc.error}</p>
      </Card>
    )
  }

  if (!sonuc.data?.length) return null

  return (
    <div className="grid grid-cols-1 lg:grid-cols-2 xl:grid-cols-3 gap-4">
      {sonuc.data.map(b => (
        <BoyutKarti key={b.key} baslik={b.label} satirlar={b.satirlar ?? []} />
      ))}
    </div>
  )
}
