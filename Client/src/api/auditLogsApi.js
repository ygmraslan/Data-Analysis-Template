import axiosInstance from './axiosInstance'

// Denetim Kayıtları: işlem kayıtları (audit) ve giriş hareketleri (auth). Süzme ve sayfalama sunucuda.
const PATHS = { audit: '/audit-logs', auth: '/auth-logs' }

const auditLogsApi = {
  getPage: (tab, params, signal) => axiosInstance.get(PATHS[tab], { params, signal }),
  exportExcel: (tab, params) => axiosInstance.get(`${PATHS[tab]}/export`, { params, responseType: 'blob' }),
}

export default auditLogsApi
