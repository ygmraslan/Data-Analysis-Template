import { useState, useRef, useEffect } from 'react'
import { HiCalendar, HiChevronLeft, HiChevronRight, HiX } from 'react-icons/hi'

const AYLAR      = ['Ocak', 'Şubat', 'Mart', 'Nisan', 'Mayıs', 'Haziran',
                    'Temmuz', 'Ağustos', 'Eylül', 'Ekim', 'Kasım', 'Aralık']
const AYLAR_KISA = ['Oca', 'Şub', 'Mar', 'Nis', 'May', 'Haz',
                    'Tem', 'Ağu', 'Eyl', 'Eki', 'Kas', 'Ara']

/** Hafta Pazartesi başlar — raporların tamamı bu varsayıma dayanıyor. */
const GUNLER = ['Pt', 'Sa', 'Ça', 'Pe', 'Cu', 'Ct', 'Pa']

// Yerel saatle kur; "2026-09-01" UTC olarak okunursa gün kayabilir.
function fromIso(s) {
  if (!s) return null
  const [y, m, d] = s.split('-').map(Number)
  return y && m && d ? new Date(y, m - 1, d) : null
}

const pad   = (n) => String(n).padStart(2, '0')
const toIso = (d) => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
const fmtTr = (d) => `${pad(d.getDate())}.${pad(d.getMonth() + 1)}.${d.getFullYear()}`

const ayniGun = (a, b) =>
  a && b && a.getFullYear() === b.getFullYear() &&
  a.getMonth() === b.getMonth() && a.getDate() === b.getDate()

const gunBasi = (d) => new Date(d.getFullYear(), d.getMonth(), d.getDate())

/**
 * Tek tarih seçici. Her alan kendi takvimini açar.
 * <p>
 * Başlık tıklanınca gün → ay → yıl ızgarasına çıkar; uzak bir tarihe giderken
 * ay ay ilerlemek gerekmez. <c>min</c>/<c>max</c> dışındaki günler seçilemez.
 * </p>
 */
export default function DateField({
  value,
  onChange,
  placeholder = 'Tarih seçiniz',
  min,
  max,
  disabled = false,
  clearable = true,
  className = '',
}) {
  const [open, setOpen] = useState(false)
  const [mod, setMod]   = useState('gun')
  const ref = useRef(null)

  const secili = fromIso(value)
  const altSinir = fromIso(min)
  const ustSinir = fromIso(max)

  const [gorunen, setGorunen] = useState(() => secili ?? new Date())

  useEffect(() => {
    const disariTik = (e) => { if (ref.current && !ref.current.contains(e.target)) setOpen(false) }
    document.addEventListener('mousedown', disariTik)
    return () => document.removeEventListener('mousedown', disariTik)
  }, [])

  const yil = gorunen.getFullYear()
  const ay  = gorunen.getMonth()

  const ilkGun      = new Date(yil, ay, 1)
  const basBosluk   = (ilkGun.getDay() + 6) % 7
  const aydakiGun   = new Date(yil, ay + 1, 0).getDate()

  const hucreler = [
    ...Array.from({ length: basBosluk }, () => null),
    ...Array.from({ length: aydakiGun }, (_, i) => new Date(yil, ay, i + 1)),
  ]

  const yilBlogu = yil - (yil % 12)
  const yillar   = Array.from({ length: 12 }, (_, i) => yilBlogu + i)

  const kapali = (d) =>
    (ustSinir && gunBasi(d) > gunBasi(ustSinir)) ||
    (altSinir && gunBasi(d) < gunBasi(altSinir))

  const gunSec = (d) => {
    if (kapali(d)) return
    onChange(toIso(d))
    setOpen(false)
  }

  const bugune = () => {
    const bugun = new Date()
    if (kapali(bugun)) { setGorunen(bugun); setMod('gun'); return }
    onChange(toIso(bugun))
    setOpen(false)
  }

  const geri = () => setGorunen(
    mod === 'gun' ? new Date(yil, ay - 1, 1)
      : mod === 'ay' ? new Date(yil - 1, ay, 1)
        : new Date(yil - 12, ay, 1))

  const ileri = () => setGorunen(
    mod === 'gun' ? new Date(yil, ay + 1, 1)
      : mod === 'ay' ? new Date(yil + 1, ay, 1)
        : new Date(yil + 12, ay, 1))

  const baslik =
    mod === 'gun' ? `${AYLAR[ay]} ${yil}`
      : mod === 'ay' ? `${yil}`
        : `${yilBlogu} – ${yilBlogu + 11}`

  const oklu = 'w-7 h-7 flex items-center justify-center rounded-md text-slate-400 hover:text-slate-700 dark:hover:text-white hover:bg-slate-100 dark:hover:bg-white/8 transition-colors'

  const izgaraDugmesi = (aktif) =>
    `h-9 rounded-lg text-xs font-medium transition-colors ${
      aktif
        ? 'bg-emerald-500 text-white font-semibold'
        : 'text-slate-600 dark:text-slate-300 hover:bg-slate-100 dark:hover:bg-white/8'
    }`

  return (
    <div className={`relative ${className}`} ref={ref}>
      <button
        type="button"
        disabled={disabled}
        onClick={() => {
          if (open) { setOpen(false); return }
          // Panel her açılışta seçili tarihe döner; önceki gezinme hatırlanmaz.
          setGorunen(secili ?? new Date())
          setMod('gun')
          setOpen(true)
        }}
        className={`h-9 w-full flex items-center gap-2 px-3 rounded-lg border text-sm font-medium transition-colors disabled:opacity-50
          ${open
            ? 'bg-emerald-50 dark:bg-emerald-500/15 border-emerald-300 dark:border-emerald-500/40'
            : 'bg-slate-50 dark:bg-white/6 border-slate-200 dark:border-white/10 hover:border-slate-300 dark:hover:border-white/20'}`}
      >
        <HiCalendar className="w-4 h-4 text-slate-400 shrink-0" />
        <span className={`tabular-nums whitespace-nowrap ${
          secili ? 'text-slate-800 dark:text-white' : 'text-slate-400 dark:text-slate-500'
        }`}>
          {secili ? fmtTr(secili) : placeholder}
        </span>
      </button>

      {open && (
        <div className="absolute left-0 top-full mt-2 z-50 w-72 p-3 rounded-xl shadow-lg
          border border-slate-200 dark:border-white/7 bg-white dark:bg-[#0d1f3c]">

          <div className="flex items-center justify-between mb-3">
            <button
              type="button"
              onClick={() => setMod(mod === 'gun' ? 'ay' : mod === 'ay' ? 'yil' : 'yil')}
              disabled={mod === 'yil'}
              className="px-2 py-1 rounded-lg text-sm font-semibold text-slate-800 dark:text-white
                hover:bg-slate-100 dark:hover:bg-white/8 transition-colors
                disabled:hover:bg-transparent disabled:cursor-default"
            >
              {baslik}
            </button>
            <div className="flex items-center gap-1">
              <button type="button" onClick={geri} className={oklu} aria-label="Önceki">
                <HiChevronLeft className="w-4 h-4" />
              </button>
              <button type="button" onClick={ileri} className={oklu} aria-label="Sonraki">
                <HiChevronRight className="w-4 h-4" />
              </button>
            </div>
          </div>

          {mod === 'gun' && (
            <>
              <div className="grid grid-cols-7 gap-1 mb-1">
                {GUNLER.map(g => (
                  <div key={g} className="h-7 flex items-center justify-center text-[10px] font-semibold text-slate-400 dark:text-slate-500">
                    {g}
                  </div>
                ))}
              </div>
              <div className="grid grid-cols-7 gap-1">
                {hucreler.map((d, i) => {
                  if (!d) return <div key={`bos-${i}`} className="h-9" />

                  const pasif  = kapali(d)
                  const sec    = ayniGun(d, secili)
                  const bugun  = ayniGun(d, new Date())

                  return (
                    <button
                      key={toIso(d)}
                      type="button"
                      onClick={() => gunSec(d)}
                      disabled={pasif}
                      className={`h-9 rounded-lg text-xs tabular-nums transition-colors ${
                        sec
                          ? 'bg-emerald-500 text-white font-semibold'
                          : pasif
                            ? 'text-slate-300 dark:text-slate-600 cursor-not-allowed'
                            : bugun
                              ? 'text-emerald-600 dark:text-emerald-400 font-semibold hover:bg-slate-100 dark:hover:bg-white/8'
                              : 'text-slate-600 dark:text-slate-300 hover:bg-slate-100 dark:hover:bg-white/8'
                      }`}
                    >
                      {d.getDate()}
                    </button>
                  )
                })}
              </div>
            </>
          )}

          {mod === 'ay' && (
            <div className="grid grid-cols-3 gap-2">
              {AYLAR_KISA.map((a, i) => (
                <button
                  key={a}
                  type="button"
                  onClick={() => { setGorunen(new Date(yil, i, 1)); setMod('gun') }}
                  className={izgaraDugmesi(secili?.getFullYear() === yil && secili?.getMonth() === i)}
                >
                  {a}
                </button>
              ))}
            </div>
          )}

          {mod === 'yil' && (
            <div className="grid grid-cols-3 gap-2">
              {yillar.map(y => (
                <button
                  key={y}
                  type="button"
                  onClick={() => { setGorunen(new Date(y, ay, 1)); setMod('ay') }}
                  className={izgaraDugmesi(secili?.getFullYear() === y)}
                >
                  {y}
                </button>
              ))}
            </div>
          )}

          <div className="flex items-center justify-between mt-3 pt-3 border-t border-slate-100 dark:border-white/8">
            {clearable ? (
              <button
                type="button"
                onClick={() => { onChange(null); setOpen(false) }}
                className="flex items-center gap-1 text-xs font-medium text-slate-500 dark:text-slate-400
                  hover:text-red-500 dark:hover:text-red-400 transition-colors"
              >
                <HiX className="w-3.5 h-3.5" />
                Temizle
              </button>
            ) : <span />}

            <button
              type="button"
              onClick={bugune}
              className="text-xs font-medium text-emerald-600 dark:text-emerald-400 hover:underline"
            >
              Bugün
            </button>
          </div>
        </div>
      )}
    </div>
  )
}
