import { useNavigate } from 'react-router'

/**
 * Повернення на попередню сторінку застосунку (зберігає фільтр списку, напр. /calls?cityId=2).
 * Якщо форму відкрили напряму за посиланням — перехід на fallback.
 */
export function useGoBack(fallback: string) {
  const navigate = useNavigate()
  return () => {
    const idx = (window.history.state as { idx?: number } | null)?.idx ?? 0
    if (idx > 0) navigate(-1)
    else navigate(fallback, { replace: true })
  }
}
