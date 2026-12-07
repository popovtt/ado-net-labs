import { useCallback, useEffect, useRef, useState } from 'react'

export interface LoadState<T> {
  data: T | undefined
  error: string | undefined
  loading: boolean
  /** Повторно виконати запит (напр., після видалення). */
  reload: () => void
}

interface Result<T> { request: string; data?: T; error?: string }

/**
 * Завантажує дані з API при монтуванні та при зміні deps (прості значення: рядок пошуку, id фільтра).
 * Відповіді застарілих запитів ігноруються, а поки йде новий запит, показуються попередні дані.
 */
export function useLoad<T>(loader: () => Promise<T>, deps: readonly unknown[]): LoadState<T> {
  // loader — нова функція на кожному рендері; беремо останню, а перезапуск визначають deps
  const loaderRef = useRef(loader)
  useEffect(() => {
    loaderRef.current = loader
  })

  const [version, setVersion] = useState(0)
  const request = `${JSON.stringify(deps)}#${version}`
  const [result, setResult] = useState<Result<T>>({ request: '' })

  useEffect(() => {
    let current = true
    loaderRef.current()
      .then(data => current && setResult({ request, data }))
      .catch((e: unknown) => current && setResult(r => ({
        request,
        data: r.data,
        error: e instanceof Error ? e.message : String(e),
      })))
    return () => {
      current = false
    }
  }, [request])

  const reload = useCallback(() => setVersion(v => v + 1), [])
  return { data: result.data, error: result.error, loading: result.request !== request, reload }
}
