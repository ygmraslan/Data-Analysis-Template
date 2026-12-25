import { HiCog, HiPlus, HiReply, HiSave } from 'react-icons/hi'
import { btnSmallPrimary, btnSmallSecondary } from './ViewModal'

const btnSmallAccent = 'inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-xs font-semibold border transition-colors disabled:opacity-40 disabled:cursor-not-allowed border-emerald-300 text-emerald-700 hover:bg-emerald-50 dark:border-emerald-400/40 dark:text-emerald-300 dark:hover:bg-emerald-500/10'

/**
 * Görünüm şeridi: "Yeni görünüm kaydet" ve "Yönet". Görünümler Yönet
 * penceresinden açılır. Açık bir görünümden sonra seçim değişirse şeritte
 * "… değişti · Görünümü güncelle · Değişiklikleri geri al" çıkar; ikisi de
 * sayfada onay penceresiyle sorulur.
 */
export default function ViewsBar({
  views, activeId, dirty, canSave, busy,
  onSaveNew, onOverwrite, onRevert, onManage,
}) {
  const active = views.find(v => v.id === activeId) ?? null

  return (
    <div className="flex flex-wrap items-center gap-x-2 gap-y-2">
      <span className="text-[10px] font-semibold uppercase tracking-wider text-slate-400 mr-1">Görünümler</span>

      {active && dirty && (
        <div className="flex flex-wrap items-center gap-1.5 text-xs min-w-0">
          <span className="flex items-center gap-1.5 text-amber-700 dark:text-amber-300 mr-1 min-w-0">
            <span className="w-1.5 h-1.5 rounded-full bg-amber-500 flex-shrink-0" />
            <span className="truncate max-w-[18rem]">"{active.name}" görünümünde kaydedilmemiş değişiklik var</span>
          </span>
          <button type="button" onClick={() => onOverwrite(active)} disabled={busy || !canSave} className={btnSmallPrimary}>
            <HiSave className="w-3.5 h-3.5" /> Görünümü güncelle
          </button>
          <button type="button" onClick={() => onRevert(active)} disabled={busy} className={btnSmallSecondary}>
            <HiReply className="w-3.5 h-3.5" /> Değişiklikleri geri al
          </button>
        </div>
      )}

      <div className="flex items-center gap-1.5 ml-auto">
        <button type="button" onClick={onSaveNew} disabled={!canSave || busy}
          title={canSave ? 'Şimdiki seçimi yeni bir görünüm olarak kaydet' : 'Kaydetmek için önce bir seçim yapıp Uygula\'ya basın.'}
          className={btnSmallAccent}>
          <HiPlus className="w-3.5 h-3.5" /> Yeni görünüm kaydet
        </button>
        {views.length > 0 && (
          <button type="button" onClick={onManage} className={btnSmallSecondary}>
            <HiCog className="w-3.5 h-3.5" /> Yönet ({views.length})
          </button>
        )}
      </div>
    </div>
  )
}
