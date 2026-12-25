import { roleTone } from '../../utils/roles'

// Rol adı ve kodu Roles tablosundan gelir (ör. code="SuperAdmin", name="Süper Admin").
export default function RoleBadge({ code, name }) {
  if (!name) return null
  return (
    <span className={`inline-flex items-center px-2.5 py-1 rounded-full text-xs font-semibold border whitespace-nowrap ${roleTone(code)}`}>
      {name}
    </span>
  )
}
