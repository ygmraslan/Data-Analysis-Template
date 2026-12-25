// Roller (ad, seviye, açıklama) backend'deki Roles tablosundan gelir.
// Burada yalnızca görünüm (rozet renkleri) tutulur; bilinmeyen bir rol nötr renkle gösterilir.
export const ROLE_TONES = {
  SuperAdmin: 'bg-violet-50 dark:bg-violet-500/10 text-violet-700 dark:text-violet-300 border-violet-200 dark:border-violet-500/25',
  Admin: 'bg-sky-50 dark:bg-sky-500/10 text-sky-700 dark:text-sky-300 border-sky-200 dark:border-sky-500/25',
  default: 'bg-slate-100 dark:bg-white/8 text-slate-600 dark:text-slate-300 border-slate-200 dark:border-white/10',
}

export const roleTone = (code) => ROLE_TONES[code] ?? ROLE_TONES.default
