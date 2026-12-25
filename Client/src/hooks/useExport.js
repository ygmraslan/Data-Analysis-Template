import { useState } from 'react'

/** Yanıt gövdesinin türünden uzantı; yalnızca sunucu adı vermediğinde kullanılır. */
const UZANTI = {
  'application/pdf': 'pdf',
  'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet': 'xlsx',
}

/**
 * Dosya adını Content-Disposition'dan okur. Ad tek bir yerde — sunucudaki
 * ExportFileName — üretilir; burada ikinci bir ad kurmak iki tarafın sessizce
 * ayrışmasına yol açıyordu (poliçeleştirme Excel'i bir gün ileri çıkıyordu).
 */
function sunucuAdi(response) {
  const header = response?.headers?.['content-disposition'] ?? ''

  // ASP.NET Core ASCII olmayan adlarda ayrıca filename* yazar; RFC 5987 olanı önceliklidir.
  const utf8 = /filename\*=UTF-8''([^;]+)/i.exec(header)
  if (utf8) {
    try { return decodeURIComponent(utf8[1].trim()) } catch { /* bozuksa düz ada düş */ }
  }

  const duz = /filename="([^"]+)"|filename=([^;]+)/i.exec(header)
  return duz ? (duz[1] ?? duz[2]).trim() : ''
}

export function useExport(exportFn) {
  const [loading, setLoading] = useState(false)
  const [error, setError]     = useState('')

  const trigger = async (...args) => {
    setLoading(true)
    setError('')
    try {
      const response = await exportFn(...args)

      let fileName = sunucuAdi(response)
      if (!fileName) {
        // CORS'ta Content-Disposition açığa çıkarılmamışsa buraya düşer.
        console.warn('Export: Content-Disposition okunamadı, dosya adı genel olacak.')
        fileName = `rapor.${UZANTI[response.data?.type] ?? 'bin'}`
      }

      const url = URL.createObjectURL(response.data)
      const a   = document.createElement('a')
      a.href     = url
      a.download = fileName
      a.click()
      URL.revokeObjectURL(url)
    } catch {
      setError('Dosya indirilemedi.')
    } finally {
      setLoading(false)
    }
  }

  return { trigger, loading, error }
}
