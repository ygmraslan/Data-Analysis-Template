import { create } from 'zustand'
import { EMPTY_FILTER, OPTIONAL_PRODUCT_CODE } from '../utils/detailFilter'

// OPTIONAL kapsamı sayfalar arası korunur; "Temizle" ve ürün grubu değişimi onu sıfırlamaz.
const useDetailFilterStore = create((set) => ({
  productGroup: 'KASKO',
  filter: EMPTY_FILTER,

  setProductGroup: (pg) => set((state) => ({
    productGroup: pg,
    filter: { ...state.filter, productCodes: [] },
  })),

  setFilter: (next) => set((state) => {
    const value = typeof next === 'function' ? next(state.filter) : next
    return { filter: { ...value, includeOptionalProduct: state.filter.includeOptionalProduct } }
  }),

  resetFilter: () => set((state) => ({
    filter: { ...EMPTY_FILTER, includeOptionalProduct: state.filter.includeOptionalProduct },
  })),

  // Kapatıldığında OPTIONAL ürün seçimi de düşer; aksi halde "hariç tut" ile çelişirdi.
  setIncludeOptionalProduct: (include) => set((state) => ({
    filter: {
      ...state.filter,
      includeOptionalProduct: include,
      productCodes: include
        ? state.filter.productCodes
        : (state.filter.productCodes || []).filter(c => c !== OPTIONAL_PRODUCT_CODE),
    },
  })),
}))

export default useDetailFilterStore
