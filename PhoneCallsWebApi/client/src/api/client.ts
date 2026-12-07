import type {
  Call, CallFilter, CallInput, CallList, City, CityInput, FieldErrors,
  Subscriber, SubscriberInput, SubscriberListItem, Summary,
} from './types'

/** Відповідь сервера у форматі RFC 9457 (application/problem+json). */
interface ProblemDetails {
  title?: string
  detail?: string
  status?: number
  errors?: Record<string, string[]>
}

/** Помилка звернення до API: статус, зрозуміле повідомлення та помилки окремих полів (для 400). */
export class ApiError extends Error {
  readonly status: number
  readonly fieldErrors: FieldErrors

  constructor(status: number, message: string, fieldErrors: FieldErrors = {}) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.fieldErrors = fieldErrors
  }

  get isValidation() {
    return this.status === 400 && Object.keys(this.fieldErrors).length > 0
  }
}

/** "$.durationMin" / "DurationMin" → "durationMin" — однакові ключі для будь-якого джерела помилки. */
function normalizeKey(key: string): string {
  const k = key.startsWith('$.') ? key.slice(2) : key
  return k.charAt(0).toLowerCase() + k.slice(1)
}

async function request<T>(method: string, url: string, body?: unknown): Promise<T> {
  let response: Response
  try {
    response = await fetch(url, {
      method,
      headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
      body: body === undefined ? undefined : JSON.stringify(body),
    })
  } catch {
    throw new ApiError(0, 'Сервер недоступний. Перевірте, що запущено PhoneCallsApi.')
  }

  if (response.ok) {
    // 204 No Content (PUT, DELETE) — тіла немає
    return (response.status === 204 ? undefined : await response.json()) as T
  }

  let problem: ProblemDetails = {}
  try {
    problem = await response.json()
  } catch {
    /* відповідь без тіла */
  }

  const fieldErrors: FieldErrors = {}
  for (const [key, messages] of Object.entries(problem.errors ?? {})) {
    if (key === 'input') continue   // службова помилка ASP.NET «тіло не прочитано» — є точніша для поля
    fieldErrors[normalizeKey(key)] = messages
  }

  const message =
    response.status === 400 ? 'Виправте помилки у формі.'
    : problem.detail ?? problem.title ?? `Помилка ${response.status}`
  throw new ApiError(response.status, message, fieldErrors)
}

function query(params: Record<string, string | number | undefined>): string {
  const q = new URLSearchParams()
  for (const [k, v] of Object.entries(params))
    if (v !== undefined && v !== '') q.set(k, String(v))
  const s = q.toString()
  return s ? `?${s}` : ''
}

/** Типізований клієнт Web API: по одному об'єкту на ресурс. */
export const api = {
  subscribers: {
    list: (search?: string) => request<SubscriberListItem[]>('GET', `/api/subscribers${query({ search })}`),
    get: (id: number) => request<Subscriber>('GET', `/api/subscribers/${id}`),
    create: (input: SubscriberInput) => request<Subscriber>('POST', '/api/subscribers', input),
    update: (id: number, input: SubscriberInput) => request<void>('PUT', `/api/subscribers/${id}`, input),
    remove: (id: number) => request<void>('DELETE', `/api/subscribers/${id}`),
  },
  cities: {
    list: () => request<City[]>('GET', '/api/cities'),
    get: (id: number) => request<City>('GET', `/api/cities/${id}`),
    create: (input: CityInput) => request<City>('POST', '/api/cities', input),
    update: (id: number, input: CityInput) => request<void>('PUT', `/api/cities/${id}`, input),
    remove: (id: number) => request<void>('DELETE', `/api/cities/${id}`),
  },
  calls: {
    list: (filter: CallFilter = {}) => request<CallList>('GET', `/api/calls${query({ ...filter })}`),
    get: (id: number) => request<Call>('GET', `/api/calls/${id}`),
    create: (input: CallInput) => request<Call>('POST', '/api/calls', input),
    update: (id: number, input: CallInput) => request<void>('PUT', `/api/calls/${id}`, input),
    remove: (id: number) => request<void>('DELETE', `/api/calls/${id}`),
  },
  report: {
    summary: () => request<Summary>('GET', '/api/report/summary'),
  },
}
