import { useEffect, useRef, useState } from 'react'
import { createPortal } from 'react-dom'
import { HiBan, HiChevronDown, HiChevronLeft, HiChevronRight, HiDotsVertical, HiFilter, HiPlus, HiViewBoards, HiX } from 'react-icons/hi'
import Card from '../ui/Card'
import DropdownSearch, { NoMatch } from '../ui/DropdownSearch'
import { SEARCH_MIN_OPTIONS, matchesSearch } from '../../utils/textSearch'
import { formatMeasure, isImmatureYear, labelOf, yearNote } from './format'
import { YEAR_COLUMN } from './useProfitabilityReport'

function useOutsideClose(open, close) {
  const ref = useRef(null)
  useEffect(() => {
    if (!open) return
    const handler = (e) => { if (ref.current && !ref.current.contains(e.target)) close() }
    document.addEventListener('mousedown', handler)
    return () => document.removeEventListener('mousedown', handler)
  }, [open, close])
  return ref
}

/**
 * Satırın ⋮ menüsü. Menü sayfanın en üstüne (portal) sabit konumla çizilir: tablo
 * yatay kaydırıldığı ve yıl hücresi yapışkan olduğu için tablonun içinde çizilince
 * alttaki satırların altında kalıp görünmüyordu.
 */
function RowMenu({ label, onOnly, onExclude }) {
  const [pos, setPos] = useState(null)
  const button = useRef(null)
  const menu = useRef(null)
  const open = pos !== null

  useEffect(() => {
    if (!open) return
    const close = () => setPos(null)
    const outside = (e) => {
      if (!menu.current?.contains(e.target) && !button.current?.contains(e.target)) close()
    }
    const esc = (e) => e.key === 'Escape' && close()
    document.addEventListener('mousedown', outside)
    window.addEventListener('keydown', esc)
    window.addEventListener('scroll', close, true)
    window.addEventListener('resize', close)
    return () => {
      document.removeEventListener('mousedown', outside)
      window.removeEventListener('keydown', esc)
      window.removeEventListener('scroll', close, true)
      window.removeEventListener('resize', close)
    }
  }, [open])

  const toggle = (e) => {
    e.stopPropagation()
    if (open) { setPos(null); return }
    const r = button.current.getBoundingClientRect()
    const below = window.innerHeight - r.bottom > 110
    setPos({ left: r.left, top: below ? r.bottom + 4 : r.top - 4, below })
  }

  const item = 'w-full flex items-center gap-2 text-left px-3 py-2 hover:bg-slate-50 dark:hover:bg-white/10 text-slate-700 dark:text-slate-200'
  const run = (fn) => (e) => { e.stopPropagation(); setPos(null); fn() }

  return (
    <>
      <button ref={button} type="button" aria-label={`${label} satırı işlemleri`} aria-haspopup="menu" aria-expanded={open}
        onClick={toggle}
        className={`p-1 rounded text-slate-400 hover:bg-slate-100 dark:hover:bg-white/10 focus:opacity-100 ${open ? 'opacity-100 bg-slate-100 dark:bg-white/10' : 'opacity-0 group-hover:opacity-100'}`}>
        <HiDotsVertical className="w-3.5 h-3.5" />
      </button>
      {open && createPortal(
        <div ref={menu} role="menu" onClick={e => e.stopPropagation()}
          style={{ left: pos.left, top: pos.top, transform: pos.below ? undefined : 'translateY(-100%)' }}
          className="fixed z-[60] w-52 bg-white dark:bg-[#1a3a5c] border border-slate-200 dark:border-white/15 rounded-lg shadow-xl py-1 text-xs">
          <p className="px-3 pt-1 pb-1.5 text-[11px] font-semibold text-slate-400">{label}</p>
          <button type="button" role="menuitem" onClick={run(onOnly)} className={item}>
            <HiFilter className="w-3.5 h-3.5 text-emerald-600" /> Yalnız bunu göster
          </button>
          <button type="button" role="menuitem" onClick={run(onExclude)} className={item}>
            <HiBan className="w-3.5 h-3.5 text-red-500" /> Bunu hariç tut
          </button>
        </div>,
        document.body,
      )}
    </>
  )
}

function ColumnsMenu({ measures, visible, onToggle }) {
  const [open, setOpen] = useState(false)
  const [search, setSearch] = useState('')
  const hide = () => { setOpen(false); setSearch('') }
  const ref = useOutsideClose(open, hide)
  const shown = measures.filter(m => matchesSearch(search, m.name))
  return (
    <div ref={ref} className="relative">
      <button type="button" onClick={() => (open ? hide() : setOpen(true))}
        className="flex items-center gap-1.5 px-2.5 py-1.5 rounded-lg text-xs font-semibold border border-slate-200 dark:border-white/10 text-slate-600 dark:text-slate-300 hover:border-slate-300">
        <HiViewBoards className="w-3.5 h-3.5" /> Sütunlar
      </button>
      {open && (
        <div className="absolute right-0 top-full mt-1 w-64 z-30 bg-white dark:bg-[#1a3a5c] border border-slate-200 dark:border-white/15 rounded-lg shadow-xl text-xs overflow-hidden">
          {measures.length >= SEARCH_MIN_OPTIONS && <DropdownSearch value={search} onChange={setSearch} placeholder="Sütun ara..." />}
          <div className="py-1 max-h-72 overflow-y-auto">
          {shown.length === 0 && <NoMatch />}
          {shown.map(m => (
            <label key={m.code} title={m.displayExpression}
              className="flex items-center gap-2 px-3 py-1.5 hover:bg-slate-50 dark:hover:bg-white/10 cursor-pointer text-slate-700 dark:text-slate-200">
              <input type="checkbox" checked={visible.includes(m.code)} onChange={() => onToggle(m.code)} className="accent-emerald-500" />
              {m.name}
            </label>
          ))}
          </div>
        </div>
      )}
    </div>
  )
}

function Cells({ values, columns }) {
  return columns.map(m => {
    const v = values[m.code]
    const danger = m.colorRule?.dangerAbove !== undefined && v !== null && v > m.colorRule.dangerAbove
    return (
      <td key={m.code} className={`px-3 py-2 text-right tabular-nums whitespace-nowrap ${danger ? 'text-red-500 font-semibold' : ''}`}>
        {formatMeasure(v, m)}
      </td>
    )
  })
}

function AddFieldMenu({ fields, onAdd }) {
  const [open, setOpen] = useState(false)
  const [search, setSearch] = useState('')
  const hide = () => { setOpen(false); setSearch('') }
  const ref = useOutsideClose(open, hide)
  const shown = fields.filter(f => matchesSearch(search, f.displayName, f.filterGroup))
  return (
    <div ref={ref} className="relative">
      <button type="button" onClick={() => (open ? hide() : setOpen(true))}
        className="flex items-center gap-1 px-2.5 py-1 rounded-lg text-xs font-semibold border border-dashed border-slate-300 dark:border-white/20 text-slate-600 dark:text-slate-300 hover:border-emerald-400 hover:text-emerald-700 dark:hover:text-emerald-300">
        <HiPlus className="w-3.5 h-3.5" /> Alan ekle
      </button>
      {open && (
        <div className="absolute left-0 top-full mt-1 w-56 z-30 bg-white dark:bg-[#1a3a5c] border border-slate-200 dark:border-white/15 rounded-lg shadow-xl text-xs overflow-hidden">
          {fields.length >= SEARCH_MIN_OPTIONS && <DropdownSearch value={search} onChange={setSearch} placeholder="Alan ara..." />}
          <div className="py-1 max-h-72 overflow-y-auto">
          {shown.length === 0 && <NoMatch />}
          {shown.map(f => (
            <button key={f.column} type="button"
              onClick={() => { hide(); onAdd(f.column) }}
              className="w-full text-left px-3 py-1.5 hover:bg-slate-50 dark:hover:bg-white/10 text-slate-700 dark:text-slate-200">
              {f.displayName}
              {f.filterGroup && <span className="ml-1 text-[11px] text-slate-400">· {f.filterGroup}</span>}
            </button>
          ))}
          </div>
        </div>
      )}
    </div>
  )
}

/**
 * Satır alanları: matrisin kırılımları, dıştan içe. Sırası oklarla değişir;
 * en az bir alan kalır. Değişiklik raporu hemen yeniden çalıştırır.
 */
// Alan eklenince yıl ikinci sıraya geçer: [Yıl] + Marka → [Marka, Yıl];
// [Marka, Yıl] + Kanal → [Marka, Yıl, Kanal]. Sonradan oklarla değiştirilebilir.
function withField(rowFields, column) {
  const rest = [...rowFields.filter(c => c !== YEAR_COLUMN), column]
  if (!rowFields.includes(YEAR_COLUMN)) return rest
  return [rest[0], YEAR_COLUMN, ...rest.slice(1)]
}

function RowFieldsBar({ rowFields, groupableFields, maxRowFields, onChange }) {
  const byColumn = Object.fromEntries(groupableFields.map(f => [f.column, f]))
  const available = groupableFields.filter(f => !rowFields.includes(f.column))
  const move = (i, d) => {
    const next = [...rowFields]
    ;[next[i], next[i + d]] = [next[i + d], next[i]]
    onChange(next)
  }
  const iconButton = 'p-0.5 rounded text-slate-400 hover:text-slate-700 hover:bg-slate-100 dark:hover:text-white dark:hover:bg-white/10'

  return (
    <div className="flex flex-wrap items-center gap-2">
      <span className="w-24 text-xs text-slate-500 dark:text-slate-400">Satır alanları</span>
      {rowFields.map((column, i) => (
        <span key={column}
          className="inline-flex items-center gap-1 pl-1.5 pr-1 py-1 rounded-lg text-xs border border-slate-200 dark:border-white/15 bg-white dark:bg-white/5 text-slate-700 dark:text-slate-200">
          <span className="w-4 h-4 inline-flex items-center justify-center rounded bg-emerald-50 dark:bg-emerald-500/15 text-[11px] font-semibold text-emerald-700 dark:text-emerald-300">{i + 1}</span>
          <span className="font-medium px-0.5">{byColumn[column]?.displayName ?? column}</span>
          {i > 0 && (
            <button type="button" onClick={() => move(i, -1)} className={iconButton} aria-label="Bir üst seviyeye al" title="Bir üst seviyeye al">
              <HiChevronLeft className="w-3.5 h-3.5" />
            </button>
          )}
          {i < rowFields.length - 1 && (
            <button type="button" onClick={() => move(i, 1)} className={iconButton} aria-label="Bir alt seviyeye al" title="Bir alt seviyeye al">
              <HiChevronRight className="w-3.5 h-3.5" />
            </button>
          )}
          {rowFields.length > 1 && (
            <button type="button" onClick={() => onChange(rowFields.filter(c => c !== column))} className={iconButton}
              aria-label={`${byColumn[column]?.displayName ?? column} alanını kaldır`} title="Kaldır">
              <HiX className="w-3.5 h-3.5" />
            </button>
          )}
        </span>
      ))}
      {rowFields.length < maxRowFields
        ? <AddFieldMenu fields={available} onAdd={column => onChange(withField(rowFields, column))} />
        : <span className="text-[11px] text-slate-400">En fazla {maxRowFields} alan</span>}
    </div>
  )
}

/**
 * Yıl seçimi: onay kutulu açılır liste. İşaretler önce menüde toplanır, menü
 * kapanınca (ya da Uygula ile) rapor bir kez çalışır; bütün sayılar (grafik ve
 * kartlar dahil) seçili yıllarla hesaplanır. En az bir yıl seçili kalır.
 */
export function YearMenu({ label, options, selected, onChange }) {
  const [draft, setDraft] = useState(null)
  const [search, setSearch] = useState('')
  const open = draft !== null
  const changed = open && (draft.length !== selected.length || draft.some(y => !selected.includes(y)))
  const close = () => {
    if (changed && draft.length > 0) onChange(options.filter(y => draft.includes(y)))
    setDraft(null)
    setSearch('')
  }
  const ref = useOutsideClose(open, close)
  if (options.length === 0) return null

  const all = selected.length === options.length
  const summary = all ? 'Tümü' : selected.length === 1 ? selected[0] : `${selected.length} yıl`
  const draftAll = open && draft.length === options.length
  const toggle = (y) => setDraft(d => d.includes(y) ? d.filter(x => x !== y) : [...d, y])

  return (
    <div ref={ref} className="relative">
      <button type="button" onClick={() => (open ? close() : setDraft(selected))} aria-expanded={open}
        title={all ? undefined : selected.join(', ')}
        className={`flex items-center gap-1.5 px-2.5 py-1.5 rounded-lg text-xs font-semibold border transition-colors ${
          all
            ? 'border-slate-200 dark:border-white/10 text-slate-600 dark:text-slate-300 hover:border-slate-300'
            : 'bg-emerald-50 dark:bg-emerald-500/15 border-emerald-300 dark:border-emerald-500/40 text-emerald-700 dark:text-emerald-300'
        }`}>
        {label}: {summary}
        <HiChevronDown className={`w-3.5 h-3.5 opacity-60 transition-transform ${open ? 'rotate-180' : ''}`} />
      </button>
      {open && (
        <div className="absolute right-0 top-full mt-1 w-56 z-30 bg-white dark:bg-[#1a3a5c] border border-slate-200 dark:border-white/15 rounded-lg shadow-xl text-xs">
          <label className="flex items-center gap-2 px-3 py-2 border-b border-slate-100 dark:border-white/10 font-semibold cursor-pointer text-slate-700 dark:text-slate-200 hover:bg-slate-50 dark:hover:bg-white/10">
            <input type="checkbox" checked={draftAll} className="accent-emerald-500"
              ref={el => { if (el) el.indeterminate = !draftAll && draft.length > 0 }}
              onChange={() => setDraft(draftAll ? [] : [...options])} />
            Tümünü seç
          </label>
          {options.length >= SEARCH_MIN_OPTIONS && <DropdownSearch value={search} onChange={setSearch} placeholder="Yıl ara..." />}
          <div className="max-h-64 overflow-y-auto py-1">
            {options.filter(y => matchesSearch(search, y)).length === 0 && <NoMatch />}
            {options.filter(y => matchesSearch(search, y)).map(y => (
              <label key={y}
                className="flex items-center gap-2 px-3 py-1.5 cursor-pointer text-slate-700 dark:text-slate-200 hover:bg-slate-50 dark:hover:bg-white/10">
                <input type="checkbox" checked={draft.includes(y)} onChange={() => toggle(y)} className="accent-emerald-500" />
                {y}
                {yearNote(y) && <span className="text-[11px] text-slate-400">{yearNote(y)}</span>}
              </label>
            ))}
          </div>
          <div className="flex items-center justify-between gap-2 px-3 py-2 border-t border-slate-100 dark:border-white/10">
            <span className={`text-[11px] ${draft.length === 0 ? 'text-red-500' : 'text-slate-400'}`}>
              {draft.length === 0 ? 'En az bir yıl seçin' : `${draft.length} / ${options.length} seçili`}
            </span>
            <button type="button" onClick={close} disabled={draft.length === 0}
              className="px-2.5 py-1 rounded-md text-[11px] font-semibold bg-slate-900 text-white dark:bg-emerald-500 disabled:opacity-40">
              Uygula
            </button>
          </div>
        </div>
      )}
    </div>
  )
}

const pathId = (parent, key) => `${parent}\u001f${key ?? '\u0000'}`

/**
 * Matris: satırlar kullanıcının seçtiği satır alanlarına göre iç içe kırılır
 * (ör. marka › yıl), her grupta ara toplam vardır; sütunlar Excel'deki sırayla
 * ölçüler, altta Toplam. Gruplar kapalı açılır, ⊞ ile açılır. Yıl satırına
 * tıklamak kartları o yıla çevirir; ⋮ menüsü satırı filtreye çevirir.
 */
export default function ReportMatrix({
  report, visibleCodes, onToggleColumn,
  rowFields, groupableFields, maxRowFields, onChangeRowFields,
  years,
  selectedYear, onSelectYear, onRowFilter,
  title = 'Matris',
}) {
  const [expanded, setExpanded] = useState(() => new Set())

  const reportMeasures = report.measures.filter(m => m.inReport).sort((a, b) => a.sortOrder - b.sortOrder)
  const columns = reportMeasures.filter(m => visibleCodes.includes(m.code))
  const fields = report.groupFields
  const seriesColumn = report.seriesField?.column
  const names = fields.map(f => f.displayName)

  // Alt satırı olan bütün grupların kimliği (Tümünü aç için).
  const groupIds = []
  const collect = (nodes, level, parent) => nodes.forEach(n => {
    if (level < fields.length - 1 && n.children?.length) {
      const id = pathId(parent, n.key)
      groupIds.push(id)
      collect(n.children, level + 1, id)
    }
  })
  collect(report.rows, 0, '')
  const allOpen = groupIds.length > 0 && groupIds.every(id => expanded.has(id))

  const toggle = (id) => setExpanded(s => {
    const next = new Set(s)
    next.has(id) ? next.delete(id) : next.add(id)
    return next
  })

  const renderRows = (nodes, level, parent, labels) => nodes.flatMap(node => {
    const field = fields[level]
    const id = pathId(parent, node.key)
    const isSeries = field.column === seriesColumn
    const hasChildren = level < fields.length - 1 && node.children?.length > 0
    const isOpen = expanded.has(id)
    const immature = isSeries && isImmatureYear(node.key)
    const selected = isSeries && level === 0 && node.key === selectedYear
    const label = [...labels, labelOf(node.key)]
    const strong = level === 0 || hasChildren

    const onClick = () => {
      if (isSeries && node.key !== null && onSelectYear) onSelectYear(node.key)
      else if (hasChildren) toggle(id)
    }

    const row = (
      <tr key={id} onClick={onClick}
        className={`group border-b border-slate-100 dark:border-white/5 transition-colors ${
          (isSeries && onSelectYear) || hasChildren ? 'cursor-pointer' : ''
        } ${selected ? 'bg-emerald-50/70 dark:bg-emerald-500/10' : 'hover:bg-slate-50 dark:hover:bg-white/5'
        } ${strong ? 'font-semibold' : 'text-slate-600 dark:text-slate-300'} ${immature ? 'text-slate-400 dark:text-slate-500' : ''}`}>
        <td style={{ paddingLeft: 16 + level * 20 }}
          className={`sticky left-0 z-10 pr-4 py-2 whitespace-nowrap ${
            selected ? 'bg-emerald-50 dark:bg-[#0f2b3d]' : 'bg-white dark:bg-[#0d1f3c] group-hover:bg-slate-50 dark:group-hover:bg-[#13284a]'}`}>
          <div className="flex items-center gap-1">
            {hasChildren ? (
              <button type="button" aria-label={isOpen ? 'Kapat' : 'Aç'} aria-expanded={isOpen}
                onClick={e => { e.stopPropagation(); toggle(id) }}
                className="p-0.5 rounded hover:bg-slate-200 dark:hover:bg-white/10">
                <HiChevronRight className={`w-3.5 h-3.5 transition-transform ${isOpen ? 'rotate-90' : ''}`} />
              </button>
            ) : <span className="w-4" />}
            <span className={node.key === null ? 'italic text-slate-400' : ''}>{labelOf(node.key)}</span>
            {immature && <span title="Olgunlaşmamış: hasarlar henüz gelişiyor">⏳</span>}
            {onRowFilter && (
              <RowMenu label={label.join(' › ')}
                onOnly={() => onRowFilter(field.column, node.key, false)}
                onExclude={() => onRowFilter(field.column, node.key, true)} />
            )}
          </div>
        </td>
        <Cells values={node.values} columns={columns} />
      </tr>
    )

    return hasChildren && isOpen ? [row, ...renderRows(node.children, level + 1, id, label)] : [row]
  })

  const actions = (
    <>
      {groupIds.length > 0 && (
        <button type="button"
          onClick={() => setExpanded(allOpen ? new Set() : new Set(groupIds))}
          className="text-xs font-semibold text-emerald-600 dark:text-emerald-400 hover:underline">
          {allOpen ? 'Tümünü kapat' : 'Tümünü aç'}
        </button>
      )}
      {years && <YearMenu {...years} />}
      <ColumnsMenu measures={reportMeasures} visible={visibleCodes} onToggle={onToggleColumn} />
    </>
  )

  return (
    <Card title={title} subtitle={names.join(' › ')} actions={actions} padded={false} overflowVisible>
      <div className="px-5 py-3 border-b border-slate-100 dark:border-white/8">
        <RowFieldsBar rowFields={rowFields} groupableFields={groupableFields}
          maxRowFields={maxRowFields} onChange={onChangeRowFields} />
      </div>
      <div className="overflow-x-auto">
        <table className="w-full text-xs text-slate-700 dark:text-slate-200">
          <thead>
            <tr className="border-b border-slate-200 dark:border-white/10 text-slate-500 dark:text-slate-400">
              <th className="sticky left-0 z-10 bg-white dark:bg-[#0d1f3c] text-left font-semibold px-4 py-2.5 min-w-[200px]">
                {names.join(' / ')}
              </th>
              {columns.map(m => (
                <th key={m.code} title={`${m.displayExpression} · sürüm ${m.versionNo}`}
                  className="px-3 py-2.5 text-right font-semibold whitespace-nowrap cursor-help">
                  {m.name}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {renderRows(report.rows, 0, '', [])}
            <tr className="border-t-2 border-slate-200 dark:border-white/15 font-bold text-slate-900 dark:text-white">
              <td className="sticky left-0 z-10 bg-white dark:bg-[#0d1f3c] px-4 py-2.5">Toplam</td>
              <Cells values={report.total.values} columns={columns} />
            </tr>
          </tbody>
        </table>
      </div>
    </Card>
  )
}
