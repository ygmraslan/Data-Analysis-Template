/** pageSizes ve onPageSizeChange verilirse sayfa başına kayıt sayısı da seçilir; o zaman tek sayfada da görünür. */
export default function Pagination({ page, totalPages, totalCount, onPageChange, pageSize, pageSizes, onPageSizeChange }) {
  if (totalPages <= 1 && !onPageSizeChange) return null

  const pages = Array.from({ length: totalPages }, (_, i) => i + 1)
    .filter(p => p === 1 || p === totalPages || Math.abs(p - page) <= 1)
    .reduce((acc, p, idx, arr) => {
      if (idx > 0 && p - arr[idx - 1] > 1) acc.push('...')
      acc.push(p)
      return acc
    }, [])

  return (
    <div className="flex flex-wrap items-center justify-between gap-3 px-6 py-4 border-t border-slate-100 dark:border-white/8">
      <p className="text-xs text-slate-400 dark:text-slate-500">
        Toplam {totalCount} kayıt
      </p>
      {onPageSizeChange && (
        <div role="group" aria-label="Sayfa başına kayıt" className="flex items-center gap-2 text-xs text-slate-400 dark:text-slate-400">
          Sayfa başına
          <span className="inline-flex rounded-lg border border-slate-200 dark:border-white/10 overflow-hidden divide-x divide-slate-200 dark:divide-white/10">
            {pageSizes.map(size => (
              <button key={size} type="button" onClick={() => onPageSizeChange(size)} aria-pressed={size === pageSize}
                className={`px-2.5 py-1.5 font-semibold tabular-nums transition-colors ${size === pageSize
                  ? 'bg-emerald-50 dark:bg-emerald-500/20 text-emerald-700 dark:text-emerald-300'
                  : 'text-slate-500 dark:text-slate-400 hover:bg-slate-100 dark:hover:bg-white/8'}`}>
                {size}
              </button>
            ))}
          </span>
        </div>
      )}
      <div className="flex items-center gap-1">
        <button
          onClick={() => onPageChange(Math.max(1, page - 1))}
          disabled={page === 1}
          className="w-8 h-8 rounded-lg flex items-center justify-center text-slate-500 dark:text-slate-400 hover:bg-slate-100 dark:hover:bg-white/8 disabled:opacity-40 disabled:cursor-not-allowed transition-colors"
        >
          <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
            <polyline points="15 18 9 12 15 6" />
          </svg>
        </button>

        {pages.map((p, idx) => p === '...' ? (
          <span key={`ellipsis-${idx}`} className="w-8 h-8 flex items-center justify-center text-xs text-slate-400">...</span>
        ) : (
          <button
            key={p}
            onClick={() => onPageChange(p)}
            className={`w-8 h-8 rounded-lg flex items-center justify-center text-xs font-semibold transition-colors
              ${page === p
                ? 'bg-slate-900 dark:bg-emerald-500 text-white'
                : 'text-slate-500 dark:text-slate-400 hover:bg-slate-100 dark:hover:bg-white/8'
              }`}
          >
            {p}
          </button>
        ))}

        <button
          onClick={() => onPageChange(Math.min(totalPages, page + 1))}
          disabled={page === totalPages}
          className="w-8 h-8 rounded-lg flex items-center justify-center text-slate-500 dark:text-slate-400 hover:bg-slate-100 dark:hover:bg-white/8 disabled:opacity-40 disabled:cursor-not-allowed transition-colors"
        >
          <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
            <polyline points="9 18 15 12 9 6" />
          </svg>
        </button>
      </div>
    </div>
  )
}
