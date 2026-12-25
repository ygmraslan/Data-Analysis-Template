import axiosInstance from './axiosInstance'

const permissionsApi = {
  getPermissions: (userId) => axiosInstance.get(`/permissions/${userId}`),
  assignPermissions: (data) => axiosInstance.post('/permissions/assign', data),
  getRoles: () => axiosInstance.get('/permissions/roles'),
  setUserRole: (data) => axiosInstance.post('/permissions/role', data),
  getRolePermissions: (roleId) => axiosInstance.get(`/permissions/roles/${roleId}`),
  updateRolePermissions: (roleId, permissionIds) => axiosInstance.put(`/permissions/roles/${roleId}`, { permissionIds }),
}

export default permissionsApi
