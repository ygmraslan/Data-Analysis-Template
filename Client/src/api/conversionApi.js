import axiosInstance from './axiosInstance'

export const getConversionSummary = (startDate, endDate, mebdeDahil, signal) =>
  axiosInstance.get('/conversion/summary', {
    params: { startDate, endDate, mebdeDahil },
    signal,
  })

export const getConversionDetail = (startDate, endDate, sortBy, page, mebdeDahil, signal) =>
  axiosInstance.get('/conversion/detail', {
    params: { startDate, endDate, sortBy, page, mebdeDahil },
    signal,
  })

export const getConversionTrend = (startDate, endDate, mebdeDahil, signal) =>
  axiosInstance.get('/conversion/trend', {
    params: { startDate, endDate, mebdeDahil },
    signal,
  })

export const getConversionBreakdown = (startDate, endDate, dimension, mebdeDahil, signal) =>
  axiosInstance.get('/conversion/breakdown', {
    params: { startDate, endDate, dimension, mebdeDahil },
    signal,
  })

export const getCustomerRecords = (tcKimlik, signal) =>
  axiosInstance.get(`/conversion/customer/${encodeURIComponent(tcKimlik)}`, {
    signal,
  })

export const getConversionComparison = (yil, mebdeDahil, signal) =>
  axiosInstance.get('/conversion/comparison', {
    params: { yil, mebdeDahil },
    signal,
  })

export const getConversionBreakdownComparison = (yil, mebdeDahil, signal) =>
  axiosInstance.get('/conversion/breakdown-comparison', {
    params: { yil, mebdeDahil },
    signal,
  })
