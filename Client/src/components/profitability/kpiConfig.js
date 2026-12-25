// Özet kartlarının sırası ve "artış kötü mü" bilgisi. Ort. kazanılmış prim, H/P ayrıştırmasının
// paydasıdır: H/P = Risk primi ÷ Ort. kazanılmış prim. Veri Akışları şeması da bu listeden çizilir.
export const KPI_CARDS = [
  { code: 'LOSS_RATIO', upIsBad: true },
  { code: 'FREQUENCY', upIsBad: true },
  { code: 'SEVERITY', upIsBad: true },
  { code: 'AVG_EARNED_PREMIUM', upIsBad: false },
]
