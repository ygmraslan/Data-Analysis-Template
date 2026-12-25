export default function ChartTooltip({ label, children, className = '' }) {
  return (
    <div className={`bg-white dark:bg-[#0d1f3c] border border-slate-200 dark:border-white/10 rounded-lg px-3 py-2 shadow-lg ${className}`}>
      {label && (
        <p className="text-xs font-semibold text-slate-500 dark:text-slate-400 mb-1">{label}</p>
      )}
      {children}
    </div>
  )
}

export function TooltipValue({ children, className = '' }) {
  return (
    <p className={`text-sm font-bold text-slate-900 dark:text-white ${className}`}>
      {children}
    </p>
  )
}
