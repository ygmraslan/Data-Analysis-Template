// İki sekmenin tanımı: kartlar, sonuçlar, tarih aralıkları. Numaralar sunucudaki
// enum'larla aynıdır (AuditLogCard, AuditResult, AuditCategory, AuthLogCard, AuthResult).

const count = (n, unit) => `${n.toLocaleString('tr-TR')} ${unit}`

export const CATEGORIES = {
  1: { label: 'Yönetim', color: 'text-violet-700 dark:text-violet-300' },
  2: { label: 'İndirme', color: 'text-teal-700 dark:text-teal-300' },
  3: { label: 'Görüntüleme', color: 'text-slate-500 dark:text-slate-400' },
}

const OK = 'bg-emerald-50 text-emerald-700 dark:bg-emerald-500/15 dark:text-emerald-300'
const BAD = 'bg-red-50 text-red-700 dark:bg-red-500/15 dark:text-red-300'
const WAIT = 'bg-amber-50 text-amber-700 dark:bg-amber-500/15 dark:text-amber-300'

export const TABS = {
  audit: {
    label: 'İşlem Kayıtları',
    permission: 'AuditLogs.View',
    results: { 1: { label: 'Başarılı', tag: OK }, 2: { label: 'Yetkisiz', tag: BAD }, 3: { label: 'Hata', tag: BAD } },
    cards: [
      { key: 0, label: 'Tüm işlemler', value: c => c.all, note: c => count(c.people, 'kişi') },
      { key: 1, label: 'Yönetim', value: c => c.admin, note: () => 'Kullanıcı, yetki, formül' },
      { key: 2, label: 'İndirme', value: c => c.downloads, note: c => count(c.downloadPeople, 'kişi') },
      { key: 3, label: 'Rapor görüntüleme', value: c => c.views, note: c => count(c.viewModules, 'ekran') },
      {
        key: 4, label: 'Yetkisiz ve hata', alarm: true,
        value: c => c.forbidden + c.errors, note: c => `${count(c.forbidden, 'yetkisiz')}, ${count(c.errors, 'hata')}`,
      },
    ],
  },
  auth: {
    label: 'Giriş Hareketleri',
    permission: 'AuthLogs.View',
    results: { 1: { label: 'Başarılı', tag: OK }, 2: { label: 'Başarısız', tag: BAD }, 3: { label: 'Tamamlanmadı', tag: WAIT } },
    cards: [
      { key: 0, label: 'Tüm hareketler', value: c => c.all, note: c => count(c.people, 'kişi') },
      { key: 1, label: 'Giriş ve çıkış', value: c => c.sessions, note: c => count(c.sessionPeople, 'kişi') },
      { key: 2, label: 'Başarısız deneme', alarm: true, value: c => c.failed, note: c => count(c.failedIps, 'farklı IP') },
      { key: 3, label: 'Kilitlenen hesap', alarm: true, value: c => c.lockouts, note: c => count(c.lockoutPeople, 'kişi') },
      { key: 4, label: 'Şifre işlemleri', value: c => c.passwords, note: () => 'Değiştirme, sıfırlama' },
    ],
  },
}

// Sunucudaki LogFilter.PageSizes ile aynı; başka değer kabul edilmez.
export const PAGE_SIZES = [10, 20, 50, 100]

export const RANGES = [
  { key: '1', label: 'Bugün' },
  { key: '7', label: '7 gün' },
  { key: '30', label: '30 gün' },
  { key: 'custom', label: 'Tarih seç' },
]

const pad = (n) => String(n).padStart(2, '0')
export const isoDay = (d) => `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
export const daysAgo = (n) => { const d = new Date(); d.setHours(0, 0, 0, 0); d.setDate(d.getDate() - n); return d }
const midnight = (iso, plusDays = 0) => { const [y, m, d] = iso.split('-').map(Number); return new Date(y, m - 1, d + plusDays) }

export const EMPTY = { card: 0, search: '', module: '', result: '', ip: '' }
export const DEFAULTS = { ...EMPTY, range: '7', from: null, to: null }

/** Ekrandaki seçim → sunucunun beklediği süzgeç; bitiş günü dahildir. */
export function toParams(f, page, pageSize) {
  const custom = f.range === 'custom'
  const start = custom ? (f.from ? midnight(f.from) : null) : daysAgo(Number(f.range) - 1)
  const end = custom ? (f.to ? midnight(f.to, 1) : null) : daysAgo(-1)
  return {
    card: f.card,
    start: start?.toISOString(),
    end: end?.toISOString(),
    search: f.search.trim() || undefined,
    module: f.module || undefined,
    result: f.result || undefined,
    ip: f.ip.trim() || undefined,
    page,
    pageSize,
  }
}

export const personOf = (row) => row.fullName || 'Bilinmiyor'
export const browserOf = (row) => [row.browser === 'Unknown' ? 'Bilinmiyor' : row.browser, row.system].filter(Boolean).join(', ')
