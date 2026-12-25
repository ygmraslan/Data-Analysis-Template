import { useEffect, useRef, useState } from 'react'
import { HiExclamation, HiX } from 'react-icons/hi'
import { SingleDropdown } from '../../../customSegment/Dropdown'
import { KINDS, OPS, OP_SYMBOL, term } from './model'

function Chip({ name, onRemove }) {
  return (
    <span className="inline-flex items-center gap-1.5 pl-3 pr-1.5 py-1.5 rounded-lg border border-slate-300 dark:border-white/20 bg-white dark:bg-white/5 text-sm font-medium text-slate-800 dark:text-slate-100">
      {name}
      <button type="button" onClick={onRemove} aria-label={`${name} kaldır`}
        className="p-0.5 rounded text-slate-400 hover:text-red-600 hover:bg-red-50 dark:hover:bg-red-500/15">
        <HiX className="w-3.5 h-3.5" />
      </button>
    </span>
  )
}

/** Ölçü ekleme kutusu; seçilince boşalır. */
function AddPicker({ measures, exclude = [], placeholder = '+ Ölçü ekle', onPick }) {
  const options = measures.filter(m => !exclude.includes(m.name)).map(m => ({ value: m.name, label: m.name }))
  return (
    <div className="w-48">
      <SingleDropdown value="" options={options} placeholder={placeholder} onChange={onPick} />
    </div>
  )
}

/** İki ölçü arasındaki işlem; tıklanınca +, −, × arasından seçilir. */
function OpMenu({ op, onChange }) {
  const [open, setOpen] = useState(false)
  const ref = useRef(null)

  useEffect(() => {
    if (!open) return
    const close = (e) => { if (!ref.current?.contains(e.target)) setOpen(false) }
    document.addEventListener('mousedown', close)
    return () => document.removeEventListener('mousedown', close)
  }, [open])

  return (
    <span ref={ref} className="relative">
      <button type="button" onClick={() => setOpen(o => !o)} aria-label="İşlemi değiştir" title="İşlemi değiştir"
        className={`w-8 h-8 rounded-full border text-base font-bold leading-none transition-colors ${open
          ? 'border-emerald-400 bg-emerald-50 text-emerald-700 dark:bg-emerald-500/20 dark:text-emerald-200'
          : 'border-slate-300 dark:border-white/20 text-slate-600 dark:text-slate-200 hover:border-emerald-400 hover:text-emerald-700'}`}>
        {OP_SYMBOL[op]}
      </button>
      {open && (
        <span className="absolute left-1/2 -translate-x-1/2 top-full mt-1 z-50 flex flex-col w-28 py-1 rounded-lg border border-slate-200 dark:border-white/15 bg-white dark:bg-[#1a3a5c] shadow-xl">
          {OPS.map(o => (
            <button key={o.value} type="button" onClick={() => { onChange(o.value); setOpen(false) }}
              className={`flex items-center gap-2 px-3 py-1.5 text-sm text-left ${o.value === op
                ? 'bg-emerald-50 text-emerald-700 dark:bg-emerald-500/20 dark:text-emerald-200 font-semibold'
                : 'text-slate-700 dark:text-slate-200 hover:bg-slate-50 dark:hover:bg-white/10'}`}>
              <span className="w-4 text-center font-bold">{o.symbol}</span>{o.label}
            </button>
          ))}
        </span>
      )}
    </span>
  )
}

/** Birden fazla ölçü: aralarında değiştirilebilir işlem, sonunda ekleme kutusu. */
function TermList({ terms, measures, onChange, center }) {
  const names = terms.map(t => t.name)
  const mixed = terms.slice(1).some(t => t.op === '*') && terms.slice(1).some(t => t.op !== '*')
  return (
    <div>
      <div className={`flex flex-wrap items-center gap-2 ${center ? 'justify-center' : ''}`}>
        {terms.map((t, i) => (
          <span key={t.name} className="inline-flex items-center gap-2">
            {i > 0 && <OpMenu op={t.op} onChange={op => onChange(terms.map(x => (x === t ? { ...x, op } : x)))} />}
            <Chip name={t.name} onRemove={() => onChange(terms.filter(x => x !== t))} />
          </span>
        ))}
        <AddPicker measures={measures} exclude={names} onPick={n => onChange([...terms, term(n)])} />
      </div>
      {mixed && <p className={`mt-1.5 text-xs text-slate-400 ${center ? 'text-center' : ''}`}>Çarpma önce yapılır.</p>}
    </div>
  )
}

/** Tek ölçülük yer: seçiliyse kutucuk, değilse seçim kutusu. */
function One({ value, measures, onChange }) {
  return value
    ? <Chip name={value} onRemove={() => onChange('')} />
    : <AddPicker measures={measures} placeholder="Ölçü seçin" onPick={onChange} />
}

const OPERATORS = [
  { label: '+', text: ' + ' },
  { label: '−', text: ' - ' },
  { label: '×', text: ' * ' },
  { label: '÷', text: ' / ' },
  { label: '( )', text: '()', caret: 1 },
]

function CustomFormula({ formula, measures, onChange }) {
  const area = useRef(null)

  const insert = (text, caret = text.length) => {
    const el = area.current
    const start = el?.selectionStart ?? formula.length
    const end = el?.selectionEnd ?? formula.length
    onChange(formula.slice(0, start) + text + formula.slice(end))
    requestAnimationFrame(() => {
      if (!el) return
      el.focus()
      el.setSelectionRange(start + caret, start + caret)
    })
  }

  return (
    <div className="space-y-2">
      <textarea ref={area} rows={3} value={formula} spellCheck={false} aria-label="Formül"
        onChange={e => onChange(e.target.value)}
        placeholder="([Ödenen hasar] + [Muallak hasar] * 0,9) / [Net prim]"
        className="w-full px-3 py-2 font-mono text-sm rounded-lg border border-slate-300 dark:border-white/15 bg-white dark:bg-white/5 text-slate-800 dark:text-slate-100 outline-none focus:border-emerald-400 resize-y" />
      <div className="flex flex-wrap items-center gap-2">
        <AddPicker measures={measures} onPick={n => insert(`[${n}]`)} />
        {OPERATORS.map(op => (
          <button key={op.label} type="button" onClick={() => insert(op.text, op.caret)}
            className="w-10 py-2 rounded-lg text-sm font-semibold border border-slate-300 dark:border-white/20 text-slate-700 dark:text-slate-100 hover:bg-slate-50 dark:hover:bg-white/10">
            {op.label}
          </button>
        ))}
        <span className="text-xs text-slate-400">Ondalık için virgül: 0,9</span>
      </div>
    </div>
  )
}

/**
 * Hesabın kurulduğu bölüm: üstte işlem türü, altında formül eşitlik olarak
 * (bölmede kesir gibi), en altta tek cümlelik Türkçe karşılığı ya da ne eksik olduğu.
 */
export default function FormulaBuilder({ resultName, kind, selection, measures, check, missing, onKind, onChange }) {
  const set = (patch) => onChange({ ...selection, ...patch })
  const lhs = <span className="max-w-[11rem] flex-shrink-0 break-words text-base font-semibold text-slate-800 dark:text-white">{resultName || 'Sonuç'} =</span>

  return (
    <div className="space-y-6">
      <div className="inline-flex flex-wrap rounded-lg border border-slate-300 dark:border-white/20 overflow-hidden" role="radiogroup" aria-label="Hesap türü">
        {KINDS.map(k => (
          <button key={k.value} type="button" role="radio" aria-checked={kind === k.value} onClick={() => onKind(k.value)}
            className={`px-3.5 py-2 text-sm font-medium border-r last:border-r-0 border-slate-200 dark:border-white/10 ${kind === k.value
              ? 'bg-emerald-50 text-emerald-800 dark:bg-emerald-500/20 dark:text-emerald-100'
              : 'text-slate-600 dark:text-slate-300 hover:bg-slate-50 dark:hover:bg-white/5'}`}>
            {k.label}{k.symbol && <span className="ml-1.5 font-bold">{k.symbol}</span>}
          </button>
        ))}
      </div>

      {kind === 'ratio' && (
        <div className="flex items-center gap-4">
          {lhs}
          <div className="min-w-[18rem] max-w-full space-y-3">
            <TermList center terms={selection.num} measures={measures} onChange={num => set({ num })} />
            <div className="border-t-2 border-slate-400 dark:border-white/40" />
            <TermList center terms={selection.den} measures={measures} onChange={den => set({ den })} />
          </div>
        </div>
      )}

      {(kind === 'difference' || kind === 'product') && (
        <div className="flex flex-wrap items-center gap-3">
          {lhs}
          <One value={selection.a} measures={measures} onChange={a => set({ a })} />
          <span className="text-lg font-bold text-slate-500">{kind === 'difference' ? '−' : '×'}</span>
          <One value={selection.b} measures={measures} onChange={b => set({ b })} />
        </div>
      )}

      {kind === 'sum' && (
        <div className="flex flex-wrap items-center gap-3">
          {lhs}
          <TermList terms={selection.items} measures={measures} onChange={items => set({ items })} />
        </div>
      )}

      {kind === 'custom' && (
        <CustomFormula formula={selection.formula} measures={measures} onChange={formula => set({ formula })} />
      )}

      <Status check={check} missing={missing} />
    </div>
  )
}

function Status({ check, missing }) {
  if (missing) return <p className="text-sm text-slate-400">{missing}</p>
  if (check.status === 'invalid') return <p className="text-sm text-red-600 dark:text-red-400">{check.error}</p>
  if (!check.explanation) return <p className="text-sm text-slate-400">Kontrol ediliyor…</p>
  const e = check.explanation
  return (
    <div className={`space-y-1.5 ${check.status === 'checking' ? 'opacity-60' : ''}`}>
      <p className="text-sm text-slate-600 dark:text-slate-300">{e.sentence}</p>
      {e.warnings.map(w => (
        <p key={w} className="flex gap-1.5 text-sm text-amber-700 dark:text-amber-300">
          <HiExclamation className="w-4 h-4 flex-shrink-0 mt-0.5" />{w}
        </p>
      ))}
    </div>
  )
}
