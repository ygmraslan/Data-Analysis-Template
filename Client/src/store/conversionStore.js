import { create } from 'zustand'

const SORT_TC   = 'CUSTOMER'
const SORT_SASI = 'VEHICLE'

// Tarihler başlangıçta boştur; kullanıcı kendi aralığını seçer.
// Hazır bir aralık yazmak, seçilmiş gibi görünüp farkında olunmadan
// o dönemin raporunun alınmasına yol açıyordu.

const useConversionStore = create((set) => ({
  startDate: null,
  endDate:   null,

  pendingStartDate: null,
  pendingEndDate:   null,

  sortBy: SORT_TC,
  page:   1,

  // Mebdeinden İptal poliçe adedine dahil edilsin mi?
  // false (varsayılan) = adetten düşülür. Diğer iptal türleri her hâlükârda düşülür.
  mebdeDahil: false,

  setMebdeDahil: (v) => set({ mebdeDahil: v, page: 1 }),

  setPendingRange: (startDate, endDate) =>
    set({ pendingStartDate: startDate, pendingEndDate: endDate }),

  apply: () => set((s) => ({
    startDate: s.pendingStartDate,
    endDate:   s.pendingEndDate,
    page:      1,
  })),

  setSortBy: (sortBy) => set({ sortBy, page: 1 }),

  setPage: (page) => set({ page }),

  reset: () => set({
    startDate: null,
    endDate:   null,
    pendingStartDate: null,
    pendingEndDate:   null,
    sortBy: SORT_TC,
    page:   1,
    mebdeDahil: false,
  }),
}))

export { SORT_TC, SORT_SASI }
export default useConversionStore
