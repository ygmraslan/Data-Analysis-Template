import { useEffect } from 'react'
import { HiX } from 'react-icons/hi'

/** Görünüm pencerelerinin ortak kabuğu (Filtreler penceresiyle aynı görünüm). */
export default function ViewModal({ open, title, subtitle, onClose, footer, children, width = 'max-w-lg' }) {
  useEffect(() => {
    if (!open) return
    document.body.style.overflow = 'hidden'
    const esc = (e) => e.key === 'Escape' && onClose()
    window.addEventListener('keydown', esc)
    return () => { document.body.style.overflow = ''; window.removeEventListener('keydown', esc) }
  }, [open, onClose])

  if (!open) return null

  return (
    <div className="fixed inset-0 z-50 flex items-start justify-center p-4 pt-20">
      <div className="absolute inset-0 bg-black/40 dark:bg-black/60 backdrop-blur-sm" onClick={onClose} />
      <div role="dialog" aria-modal="true" aria-label={title}
        className={`relative w-full ${width} max-h-[80vh] flex flex-col bg-white dark:bg-[#002147] rounded-2xl shadow-2xl border border-slate-200 dark:border-white/8`}>
        <div className="flex items-start justify-between gap-4 px-5 py-4 border-b border-slate-100 dark:border-white/10">
          <div>
            <h3 className="text-base font-bold text-slate-800 dark:text-white">{title}</h3>
            {subtitle && <p className="mt-0.5 text-xs text-slate-400">{subtitle}</p>}
          </div>
          <button type="button" onClick={onClose} aria-label="Kapat"
            className="p-1 rounded-md text-slate-400 hover:text-slate-600 dark:hover:text-slate-200">
            <HiX className="w-5 h-5" />
          </button>
        </div>
        <div className="flex-1 overflow-y-auto px-5 py-4">{children}</div>
        {footer && (
          <div className="flex items-center justify-end gap-2 px-5 py-4 border-t border-slate-100 dark:border-white/10">{footer}</div>
        )}
      </div>
    </div>
  )
}

/** Pencere alt düğmeleri (Kapat, Vazgeç): çerçeveli nötr; yazı gibi değil düğme gibi görünür. */
export const btnGhost = 'px-4 py-2 rounded-lg text-sm font-semibold border border-slate-300 text-slate-700 hover:bg-slate-50 dark:border-white/25 dark:text-slate-100 dark:hover:bg-white/10 transition-colors'
export const btnPrimary = 'px-4 py-2 rounded-lg text-sm font-semibold bg-slate-900 dark:bg-emerald-500 hover:bg-slate-700 dark:hover:bg-emerald-400 text-white disabled:opacity-40 disabled:cursor-not-allowed'

// Küçük, yazılı düğmeler: her eylem rengiyle ve adıyla ayırt edilir (yalnız ikon yok).
const btnSmall = 'inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-xs font-semibold border transition-colors disabled:opacity-40 disabled:cursor-not-allowed'
/** Ana eylem (Aç, Kaydet): dolu, sayfanın "Uygula" düğmesiyle aynı renk. */
export const btnSmallPrimary = `${btnSmall} border-transparent bg-slate-900 hover:bg-slate-700 text-white dark:bg-emerald-500 dark:hover:bg-emerald-400`
/** İkincil eylem (Adını değiştir, Vazgeç, Geri al): çerçeveli, nötr. */
export const btnSmallSecondary = `${btnSmall} border-slate-300 text-slate-700 hover:bg-slate-50 dark:border-white/25 dark:text-slate-100 dark:hover:bg-white/10`
/** Yıkıcı eylem (Sil): çerçeveli, kırmızı. */
export const btnSmallDanger = `${btnSmall} border-red-200 text-red-600 hover:bg-red-50 dark:border-red-400/40 dark:text-red-300 dark:hover:bg-red-500/15`
