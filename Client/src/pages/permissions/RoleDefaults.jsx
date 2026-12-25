import { useState, useEffect } from 'react'
import permissionsApi from '../../api/permissionsApi'
import AlertMessage from '../../components/ui/AlertMessage'
import FormButton from '../../components/ui/FormButton'
import ConfirmModal from '../../components/ui/ConfirmModal'
import RoleBadge from '../../components/ui/RoleBadge'
import PermissionMatrix from './PermissionMatrix'

/** Bir rolün (Roles tablosu, bugün Admin) varsayılan yetkileri — yalnızca Süper Admin. */
export default function RoleDefaults({ role, onDirtyChange }) {
  const [modules, setModules] = useState([])
  const [checkedIds, setCheckedIds] = useState([])
  const [originalIds, setOriginalIds] = useState([])
  const [loading, setLoading] = useState(true)
  const [loadError, setLoadError] = useState('')
  const [saveLoading, setSaveLoading] = useState(false)
  const [saveError, setSaveError] = useState('')
  const [saveSuccess, setSaveSuccess] = useState('')
  const [confirmOpen, setConfirmOpen] = useState(false)

  const isDirty = JSON.stringify([...checkedIds].sort()) !== JSON.stringify([...originalIds].sort())

  useEffect(() => { onDirtyChange?.(isDirty) }, [isDirty, onDirtyChange])

  useEffect(() => {
    const load = async () => {
      setLoading(true)
      setLoadError('')
      try {
        const response = await permissionsApi.getRolePermissions(role.id)
        const data = response.data.value
        setModules(data.modules)
        const assigned = data.modules.flatMap(m => m.permissions.filter(p => p.isAssigned).map(p => p.id))
        setCheckedIds(assigned)
        setOriginalIds(assigned)
      } catch (err) {
        setLoadError(err.friendlyMessage || 'Bir hata oluştu. Lütfen tekrar deneyiniz.')
      } finally {
        setLoading(false)
      }
    }
    load()
  }, [role.id])

  const getState = (p) => {
    const checked = checkedIds.includes(p.id)
    const superOnly = p.minimumRoleLevel > role.level
    return {
      checked,
      disabled: !p.canChange,
      badge: superOnly
        ? { text: `Yalnızca ${p.minimumRoleName}`, tone: 'violet' }
        : checked ? { text: 'Aktif', tone: 'emerald' } : null,
    }
  }

  const toggle = (p) =>
    setCheckedIds(prev => prev.includes(p.id) ? prev.filter(x => x !== p.id) : [...prev, p.id])

  const toggleModule = (_module, changeable, allChecked) => {
    const ids = changeable.map(p => p.id)
    setCheckedIds(prev => allChecked ? prev.filter(id => !ids.includes(id)) : [...new Set([...prev, ...ids])])
  }

  const handleSave = async () => {
    setConfirmOpen(false)
    setSaveLoading(true)
    setSaveError('')
    setSaveSuccess('')
    try {
      await permissionsApi.updateRolePermissions(role.id, checkedIds)
      setOriginalIds([...checkedIds])
      setSaveSuccess(`${role.name} rolünün varsayılan yetkileri güncellendi.`)
    } catch (err) {
      setSaveError(err.friendlyMessage || 'Bir hata oluştu. Lütfen tekrar deneyiniz.')
    } finally {
      setSaveLoading(false)
    }
  }

  return (
    <>
      <ConfirmModal
        isOpen={confirmOpen}
        onConfirm={handleSave}
        onCancel={() => setConfirmOpen(false)}
        title={`${role.name} Varsayılanlarını Güncelle`}
        description={`Değişiklik ${role.name} rolündeki tüm kullanıcıları hemen etkiler. Onaylıyor musunuz?`}
        confirmText="Güncelle"
        cancelText="İptal"
        variant="warning"
        loading={saveLoading}
      />

      <div className="px-4 md:px-6 py-4 md:py-5 border-b border-slate-100 dark:border-white/8 flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div className="flex items-start gap-3">
          <RoleBadge code={role.code} name={role.name} />
          <div>
            <p className="text-sm font-bold text-slate-800 dark:text-white">{role.name} rolünün varsayılan yetkileri</p>
            <p className="text-xs text-slate-400 dark:text-slate-500 mt-0.5">
              {role.name} rolündeki herkes bu yetkilere sahip olur; kişiye özel ek yetkiler kullanıcı sekmesinden verilir.
            </p>
          </div>
        </div>
        <FormButton
          loading={saveLoading}
          loadingText="Kaydediliyor..."
          disabled={!isDirty}
          className="w-full sm:w-auto flex justify-center items-center gap-2 px-5 md:px-4 py-2.5 md:py-2 rounded-lg text-sm font-semibold transition-all
            bg-slate-900 dark:bg-emerald-500 text-white hover:bg-slate-700 dark:hover:bg-emerald-400
            disabled:opacity-40 disabled:cursor-not-allowed"
          onClick={() => setConfirmOpen(true)}
        >
          Kaydet
        </FormButton>
      </div>

      {(saveError || saveSuccess) && (
        <div className="px-4 md:px-6 pt-4 md:pt-5">
          <AlertMessage type={saveError ? 'error' : 'success'} message={saveError || saveSuccess} />
        </div>
      )}

      {loading ? (
        <div className="flex items-center justify-center py-20">
          <svg className="animate-spin text-emerald-500" width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2">
            <path d="M21 12a9 9 0 1 1-6.219-8.56" />
          </svg>
        </div>
      ) : loadError ? (
        <div className="px-4 md:px-6 py-4 md:py-5">
          <AlertMessage type="error" message={loadError} />
        </div>
      ) : (
        <PermissionMatrix modules={modules} getState={getState} onToggle={toggle} onToggleModule={toggleModule} />
      )}
    </>
  )
}
