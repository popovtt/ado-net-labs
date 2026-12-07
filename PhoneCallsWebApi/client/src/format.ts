// Форматування в українській локалі.

const moneyFormat = new Intl.NumberFormat('uk-UA', { minimumFractionDigits: 2, maximumFractionDigits: 2 })

/** 1234.5 → "1 234,50" */
export const money = (value: number) => moneyFormat.format(value)

/**
 * "2026-11-14T14:50:00" → "14.11.2026 14:50".
 * Сервер зберігає місцевий час без часового поясу, тому рядок розбирається вручну,
 * без new Date(), щоб браузер не зсунув час.
 */
export function dateTime(value: string): string {
  const [date, time = ''] = value.split('T')
  const [y, m, d] = date.split('-')
  return `${d}.${m}.${y} ${time.slice(0, 5)}`
}

/** Поточний місцевий час у форматі поля datetime-local: "2026-12-03T19:57" */
export function nowForInput(): string {
  const now = new Date()
  const pad = (n: number) => String(n).padStart(2, '0')
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}T${pad(now.getHours())}:${pad(now.getMinutes())}`
}

/** Розбирає число з комою або крапкою: "1,25" → 1.25; порожній рядок → null; некоректне → NaN. */
export function parseNumber(text: string): number | null {
  const s = text.trim().replace(/\s/g, '').replace(',', '.')
  if (s === '') return null
  return /^-?\d+(\.\d+)?$/.test(s) ? Number(s) : Number.NaN
}

/** Порожній рядок → null (необов'язкові поля). */
export const emptyToNull = (s: string) => (s.trim() === '' ? null : s.trim())
