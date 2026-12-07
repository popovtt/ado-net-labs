// Типи, що відповідають контракту Web API (PhoneCallsApi/Dtos/Dtos.cs). JSON — camelCase.

// ---------- Абоненти ----------
export interface SubscriberListItem {
  id: number
  fullName: string
  phoneNumber: string
  address: string
  callsCount: number
}

export interface SubscriberInput {
  lastName: string
  firstName: string
  middleName: string | null
  phoneNumber: string
  street: string
  house: string
  apartment: string | null
}

export interface Subscriber extends SubscriberInput {
  id: number
}

// ---------- Міста ----------
export interface CityInput {
  cityName: string
  phoneCode: string
  tariffPerMinute: number | null
}

export interface City {
  id: number
  cityName: string
  phoneCode: string
  tariffPerMinute: number
  callsCount: number
  minutes: number
  total: number
}

// ---------- Розмови ----------
export interface CallInput {
  subscriberId: number | null
  cityId: number | null
  /** Місцевий час без часового поясу: "2026-11-14T14:50" */
  callDate: string | null
  durationMin: number | null
}

export interface Call {
  id: number
  subscriberId: number
  subscriber: string
  cityId: number
  city: string
  phoneCode: string
  callDate: string
  durationMin: number
  tariff: number
  cost: number
}

export interface CallList {
  items: Call[]
  totalMinutes: number
  totalCost: number
}

export interface CallFilter {
  subscriberId?: number
  cityId?: number
}

// ---------- Звіт ----------
export interface ReportRow {
  subscriberId: number
  subscriber: string
  phone: string
  calls: number
  cities: number
  minutes: number
  total: number
}

export interface Summary {
  subscribersCount: number
  citiesCount: number
  callsCount: number
  totalCost: number
  rows: ReportRow[]
}

/** Помилки полів: "phoneNumber" → ["Абонент з таким номером уже існує"] */
export type FieldErrors = Partial<Record<string, string[]>>
