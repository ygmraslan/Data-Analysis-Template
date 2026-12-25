import useAuthStore from '../store/authStore'

// Yetki listesi backend'den etkin hâliyle gelir (/auth/me): her yetkiye sahip rol
// için tüm aktif yetkiler, diğerleri için rol varsayılanları + kişisel atamalar.
// Menü ve düğme kontrolleri bu yüzden yalnızca listeye bakar. Rol (Roles tablosu)
// rol yönetimi ekranları içindir: { id, code, name, level, hasAllPermissions }.
export function usePermission() {
  const { user } = useAuthStore()
  const permissions = user?.permissions || []
  const role = user?.role ?? null

  const hasPermission = (permission) => permissions.includes(permission)
  const hasAnyPermission = (perms) => perms.some(p => permissions.includes(p))
  const hasRoleLevel = (minimumLevel) => (role?.level ?? 0) >= minimumLevel

  return {
    hasPermission,
    hasAnyPermission,
    role,
    hasRoleLevel,
    hasAllPermissions: !!role?.hasAllPermissions,
  }
}
