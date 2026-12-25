import { useState } from 'react'

/**
 * Sol: modül listesi, sağ: seçili modülün izinleri.
 *
 * getState(permission) → { checked, disabled, badge?: { text, tone }, hint? }
 * onToggle(permission), onToggleModule(module, changeablePermissions, allChecked)
 */
export default function PermissionMatrix({ modules, getState, onToggle, onToggleModule }) {
  const [selectedModuleId, setSelectedModuleId] = useState(null)

  // Seçim yoksa ya da liste değiştiyse ilk modül gösterilir.
  const selectedModule = modules.find(m => m.id === selectedModuleId) || modules[0] || null

  const changeable = (module) => module.permissions.filter(p => !getState(p).disabled)
  const allChangeableChecked = (module) => {
    const list = changeable(module)
    return list.length > 0 && list.every(p => getState(p).checked)
  }

  return (
    <div className="flex flex-col md:flex-row" style={{ minHeight: 420 }}>

      {/* Sol — Modül Listesi (Mobilde yatay kaydırılabilir çipler, masaüstünde dikey liste) */}
      <div className="w-full md:w-64 flex-shrink-0 border-b md:border-b-0 md:border-r border-slate-100 dark:border-white/8">
        <p className="hidden md:block px-4 pt-4 pb-2 text-xs font-semibold text-slate-400 dark:text-slate-500 uppercase tracking-wider">
          Modüller
        </p>
        <div className="flex md:flex-col overflow-x-auto scrollbar-hide px-3 py-3 md:p-0 md:py-2 gap-2 md:gap-0">
          {modules.map((module) => {
            const activeCount = module.permissions.filter(p => getState(p).checked).length
            const totalCount = module.permissions.length
            const isSelected = selectedModule?.id === module.id

            return (
              <button
                key={module.id}
                onClick={() => setSelectedModuleId(module.id)}
                className={`flex-shrink-0 md:w-full flex items-center justify-between gap-3 px-4 py-2.5 md:py-3 text-left transition-all relative rounded-xl md:rounded-none whitespace-nowrap
                  ${isSelected
                    ? 'bg-emerald-50 dark:bg-emerald-500/10 text-emerald-700 dark:text-emerald-400'
                    : 'bg-slate-50 md:bg-transparent text-slate-600 dark:text-slate-300 hover:bg-slate-100 md:hover:bg-slate-50 dark:hover:bg-white/4 hover:text-slate-800 dark:hover:text-white'
                  }`}
              >
                {isSelected && (
                  <span className="hidden md:block absolute left-0 top-1 bottom-1 w-0.5 bg-emerald-500 rounded-full" />
                )}
                <span className="text-sm font-semibold truncate">{module.name}</span>
                <span className={`text-xs font-semibold px-2 py-0.5 rounded-full flex-shrink-0 transition-colors
                  ${activeCount > 0
                    ? isSelected
                      ? 'bg-emerald-100 dark:bg-emerald-500/20 text-emerald-700 dark:text-emerald-400'
                      : 'bg-emerald-100/50 md:bg-emerald-50 dark:bg-emerald-500/10 text-emerald-600 dark:text-emerald-400'
                    : 'bg-slate-200/50 md:bg-slate-100 dark:bg-white/8 text-slate-400 dark:text-slate-500'
                  }`}>
                  {activeCount}/{totalCount}
                </span>
              </button>
            )
          })}
        </div>
      </div>

      {/* Sağ — Seçili Modülün İzinleri */}
      <div className="flex-1 flex flex-col min-w-0">
        {selectedModule ? (
          <>
            <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3 px-4 md:px-6 py-4 border-b border-slate-100 dark:border-white/8">
              <div>
                <h2 className="text-base font-bold text-slate-800 dark:text-white">
                  {selectedModule.name}
                </h2>
                <p className="text-xs text-slate-400 dark:text-slate-500 mt-0.5">
                  {selectedModule.permissions.filter(p => getState(p).checked).length} aktif · {selectedModule.permissions.length} toplam izin
                </p>
              </div>
              <button
                onClick={() => onToggleModule(selectedModule, changeable(selectedModule), allChangeableChecked(selectedModule))}
                disabled={changeable(selectedModule).length === 0}
                className="w-full sm:w-auto flex justify-center items-center gap-2 px-4 py-2 sm:py-1.5 rounded-lg text-sm sm:text-xs font-semibold transition-all
                  border border-slate-200 dark:border-white/10 text-slate-600 dark:text-slate-300
                  hover:border-emerald-400 hover:text-emerald-600 dark:hover:text-emerald-400 hover:bg-emerald-50 dark:hover:bg-emerald-500/8
                  disabled:opacity-40 disabled:cursor-not-allowed disabled:hover:border-slate-200 disabled:hover:text-slate-600 disabled:hover:bg-transparent"
              >
                {allChangeableChecked(selectedModule) ? (
                  <>
                    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" className="sm:w-3 sm:h-3">
                      <line x1="18" y1="6" x2="6" y2="18" /><line x1="6" y1="6" x2="18" y2="18" />
                    </svg>
                    Tümünü Kaldır
                  </>
                ) : (
                  <>
                    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" className="sm:w-3 sm:h-3">
                      <polyline points="20 6 9 17 4 12" />
                    </svg>
                    Tümünü Seç
                  </>
                )}
              </button>
            </div>

            <div className="flex-1 divide-y divide-slate-50 dark:divide-white/4 overflow-y-auto">
              {selectedModule.permissions.map((permission) => {
                const { checked, disabled, badge, hint } = getState(permission)
                return (
                  <label
                    key={permission.id}
                    title={hint}
                    className={`flex items-center gap-4 px-4 md:px-6 py-4 transition-colors
                      ${disabled ? 'cursor-not-allowed' : 'cursor-pointer'}
                      ${checked
                        ? 'bg-emerald-50/50 dark:bg-emerald-500/5 hover:bg-emerald-50 dark:hover:bg-emerald-500/8'
                        : 'hover:bg-slate-50 dark:hover:bg-white/3'
                      }`}
                  >
                    <input
                      type="checkbox"
                      checked={checked}
                      disabled={disabled}
                      onChange={() => onToggle(permission)}
                      className="w-5 h-5 md:w-4 md:h-4 rounded accent-emerald-500 flex-shrink-0
                        disabled:cursor-not-allowed disabled:opacity-60 enabled:cursor-pointer"
                    />
                    <div className="flex-1 min-w-0">
                      <p className={`text-base md:text-sm font-medium transition-colors
                        ${checked ? 'text-slate-800 dark:text-white' : 'text-slate-600 dark:text-slate-400'}`}>
                        {permission.description || permission.name}
                      </p>
                      {hint && (
                        <p className="text-xs text-slate-400 dark:text-slate-500 mt-0.5">{hint}</p>
                      )}
                    </div>
                    {badge && (
                      <span className={`text-[10px] md:text-xs font-semibold px-2 py-0.5 rounded-full flex-shrink-0 border ${badgeTones[badge.tone] ?? badgeTones.emerald}`}>
                        {badge.text}
                      </span>
                    )}
                  </label>
                )
              })}
            </div>
          </>
        ) : (
          <div className="flex-1 flex items-center justify-center py-20 text-slate-300 dark:text-slate-600 px-4 text-center">
            <p className="text-sm">Bir modül seçin.</p>
          </div>
        )}
      </div>
    </div>
  )
}

const badgeTones = {
  emerald: 'bg-emerald-100 dark:bg-emerald-500/20 text-emerald-700 dark:text-emerald-400 border-emerald-200 dark:border-emerald-500/30',
  sky: 'bg-sky-50 dark:bg-sky-500/10 text-sky-700 dark:text-sky-300 border-sky-200 dark:border-sky-500/25',
  violet: 'bg-violet-50 dark:bg-violet-500/10 text-violet-700 dark:text-violet-300 border-violet-200 dark:border-violet-500/25',
  slate: 'bg-slate-100 dark:bg-white/8 text-slate-500 dark:text-slate-400 border-slate-200 dark:border-white/10',
}
