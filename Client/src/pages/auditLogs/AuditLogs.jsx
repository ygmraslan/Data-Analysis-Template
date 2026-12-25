import { useCallback, useEffect, useMemo, useState } from 'react'
import { HiOutlineDocumentText } from 'react-icons/hi'
import auditLogsApi from '../../api/auditLogsApi'
import { usePermission } from '../../hooks/usePermission'
import { useExport } from '../../hooks/useExport'
import PageTitle from '../../components/ui/PageTitle'
import AlertMessage from '../../components/ui/AlertMessage'
import Card from '../../components/ui/Card'
import ExportButton from '../../components/ui/ExportButton'
import Pagination from '../../components/ui/Pagination'
import Toggle from '../../components/ui/Toggle'
import LogCards from '../../components/auditLogs/LogCards'
import LogFilters from '../../components/auditLogs/LogFilters'
import LogTable from '../../components/auditLogs/LogTable'
import LogDetail from '../../components/auditLogs/LogDetail'
import { DEFAULTS, EMPTY, PAGE_SIZES, TABS, toParams } from '../../components/auditLogs/logDefs'

const Icon = <HiOutlineDocumentText className="w-4 h-4" />

export default function AuditLogs() {
  const { hasPermission } = usePermission()
  const allowed = Object.keys(TABS).filter(k => hasPermission(TABS[k].permission))
  if (allowed.length === 0) {
    return (
      <div className="space-y-6">
        <PageTitle icon={Icon} title="Denetim Kayıtları" />
        <AlertMessage type="warning" message="Bu sayfayı görüntüleme yetkiniz yok." />
      </div>
    )
  }
  return <Logs allowed={allowed} />
}

function Logs({ allowed }) {
  const [view, setView] = useState({ tab: allowed[0], filter: DEFAULTS, page: 1, pageSize: PAGE_SIZES[0] })
  const [result, setResult] = useState(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [open, setOpen] = useState(null)

  const { tab: tabKey, filter, page, pageSize } = view
  const tab = TABS[tabKey]
  const isAudit = tabKey === 'audit'
  const params = useMemo(() => toParams(filter, page, pageSize), [filter, page, pageSize])

  useEffect(() => {
    const ctrl = new AbortController()
    Promise.resolve().then(() => { if (!ctrl.signal.aborted) { setLoading(true); setError('') } })
    auditLogsApi.getPage(tabKey, params, ctrl.signal)
      .then(res => {
        const v = res.data.value
        setResult(tabKey === 'audit' ? { tab: tabKey, ...v.page, modules: v.modules } : { tab: tabKey, ...v })
      })
      .catch(err => { if (!ctrl.signal.aborted) setError(err?.response?.data?.message || 'Kayıtlar okunamadı.') })
      .finally(() => { if (!ctrl.signal.aborted) setLoading(false) })
    return () => ctrl.abort()
  }, [tabKey, params])

  // Süzgeç değişince ilk sayfaya dönülür.
  const change = useCallback((next) => setView(v => ({ ...v, page: 1, filter: { ...v.filter, ...next } })), [])
  const setSearch = useCallback((search) => change({ search }), [change])
  const setIp = useCallback((ip) => change({ ip }), [change])
  // Kişi, IP ve tarih iki sekmede de geçerlidir; tür, ekran ve sonuç sekmeye özeldir.
  const switchTab = (next) => setView(v => ({ ...v, tab: next, page: 1, filter: { ...v.filter, card: 0, module: '', result: '' } }))
  const jump = (next, nextTab = tabKey) => {
    setOpen(null)
    setView(v => ({ ...v, tab: nextTab, page: 1, filter: { ...v.filter, ...EMPTY, ...next } }))
  }

  const { trigger: download, loading: downloading, error: downloadError } = useExport(() => auditLogsApi.exportExcel(tabKey, params))

  // Sekme değişince eski sekmenin satırları yeni başlıklarla görünmesin.
  const ready = result?.tab === tabKey ? result : null
  const dirty = Object.keys(DEFAULTS).some(k => filter[k] !== DEFAULTS[k])
  const other = isAudit ? 'auth' : 'audit'

  return (
    <div className="space-y-4">
      <PageTitle icon={Icon} title="Denetim Kayıtları"
        action={
          <div className="flex flex-wrap items-center gap-2 sm:justify-end">
            {allowed.length > 1 && (
              <Toggle value={tabKey} options={allowed.map(k => ({ key: k, label: TABS[k].label }))} onChange={switchTab} />
            )}
            <ExportButton onClick={download} loading={downloading} />
          </div>
        } />

      {(error || downloadError) && <AlertMessage type="error" message={error || downloadError} />}

      <LogCards tab={tab} cards={ready?.cards} value={filter.card} onChange={card => change({ card })} />

      <Card padded={false} overflowVisible>
        <LogFilters key={tabKey} tab={tab} isAudit={isAudit} filter={filter} modules={ready?.modules ?? []} dirty={dirty}
          setSearch={setSearch} setIp={setIp} onChange={change} onClear={() => change(DEFAULTS)} />
        <div className={`border-t border-slate-200 dark:border-white/10 transition-opacity ${loading && ready ? 'opacity-50' : ''}`}>
          {!ready
            ? <p className="py-12 text-center text-[13px] text-slate-500 dark:text-slate-400">{loading ? 'Yükleniyor…' : ''}</p>
            : ready.rows.length === 0
              ? <p className="py-12 text-center text-[13px] text-slate-500 dark:text-slate-400">Bu seçime uyan kayıt yok.</p>
              : <LogTable tab={tab} isAudit={isAudit} rows={ready.rows} onOpen={setOpen} />}
        </div>
        {ready && ready.totalCount > 0 && (
          <Pagination page={ready.page} totalPages={ready.totalPages} totalCount={ready.totalCount.toLocaleString('tr-TR')}
            onPageChange={p => setView(v => ({ ...v, page: p }))}
            pageSize={pageSize} pageSizes={PAGE_SIZES} onPageSizeChange={size => setView(v => ({ ...v, page: 1, pageSize: size }))} />
        )}
      </Card>

      {open && (
        <LogDetail tab={tab} isAudit={isAudit} row={open} canSwitch={allowed.includes(other)} onClose={() => setOpen(null)}
          onPerson={() => jump({ search: open.email })}
          onSwitch={() => jump({ search: open.email }, other)}
          onIp={() => jump({ ip: open.ipAddress })} />
      )}
    </div>
  )
}
