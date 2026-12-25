export default function Card({
  title,
  subtitle,
  actions,
  hover = false,
  padded = true,
  footer,
  className = '',
  // Kart içinden açılan popover/dropdown varsa true: overflow-hidden onu kırpar.
  overflowVisible = false,
  children,
}) {
  const hasHeader = title || actions

  return (
    <div
      className={`relative bg-white dark:bg-[#0d1f3c] border border-slate-200 dark:border-white/7 rounded-xl
        ${overflowVisible ? '' : 'overflow-hidden'}
        ${hover ? 'group transition-all hover:-translate-y-0.5 hover:shadow-lg' : ''}
        ${className}`}
    >
      {hover && (
        <div className="absolute top-0 left-0 right-0 h-0.5 bg-gradient-to-r from-transparent via-emerald-500 to-transparent opacity-0 group-hover:opacity-100 transition-opacity" />
      )}

      {hasHeader && (
        <div className="flex items-center justify-between gap-3 px-5 py-4 border-b border-slate-100 dark:border-white/8">
          {title && (
            <div className="min-w-0">
              <p className="text-xs font-semibold text-slate-500 dark:text-slate-400 uppercase tracking-wider truncate">
                {title}
              </p>
              {subtitle && (
                <p className="text-xs font-normal text-slate-400 dark:text-slate-500 mt-0.5 truncate">
                  {subtitle}
                </p>
              )}
            </div>
          )}
          {actions && <div className="flex items-center gap-2 flex-shrink-0">{actions}</div>}
        </div>
      )}

      <div className={padded ? 'p-5' : ''}>{children}</div>

      {footer && (
        <div className="px-5 py-4 border-t border-slate-100 dark:border-white/8">
          {footer}
        </div>
      )}
    </div>
  )
}
