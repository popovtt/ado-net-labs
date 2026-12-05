import { useEffect, useState, type FormEvent } from 'react'
import { useParams, useSearchParams } from 'react-router'
import { api } from '../api/client'
import type { CallInput, City, FieldErrors, SubscriberListItem } from '../api/types'
import { FormButtons } from '../components/FormButtons'
import { useNotify } from '../components/notify'
import { inputClass } from '../components/inputClass'
import { ErrorAlert, Field, Loading, PageHeader } from '../components/Ui'
import { money, nowForInput } from '../format'
import { useForm } from '../hooks/useForm'
import { useGoBack } from '../hooks/useGoBack'

/**
 * Створення й редагування розмови. Абонент і місто — зі списків, дата й час — одним полем datetime-local,
 * вартість перераховується під час введення. Для нової розмови абонент і місто можуть прийти з фільтра (?subscriberId=).
 */
export function CallFormPage() {
  const { id } = useParams()
  const isNew = id === undefined
  const [query] = useSearchParams()
  const goBack = useGoBack('/calls')
  const notify = useNotify()
  const form = useForm({
    subscriberId: query.get('subscriberId') ?? '',
    cityId: query.get('cityId') ?? '',
    callDate: nowForInput(),
    durationMin: '',
  })
  const { errors, bind, values, setValues } = form

  const [subscribers, setSubscribers] = useState<SubscriberListItem[]>([])
  const [cities, setCities] = useState<City[]>([])
  const [loading, setLoading] = useState(true)
  const [loadError, setLoadError] = useState<string>()

  useEffect(() => {
    Promise.all([api.subscribers.list(), api.cities.list(), isNew ? null : api.calls.get(Number(id))])
      .then(([s, c, call]) => {
        setSubscribers(s)
        setCities(c)
        if (call) setValues({
          subscriberId: String(call.subscriberId),
          cityId: String(call.cityId),
          callDate: call.callDate.slice(0, 16),   // "2026-11-14T14:50:00" → формат datetime-local
          durationMin: String(call.durationMin),
        })
      })
      .catch((e: Error) => setLoadError(e.message))
      .finally(() => setLoading(false))
  }, [id, isNew, setValues])

  const city = cities.find(c => String(c.id) === values.cityId)
  const minutes = Number(values.durationMin)
  const costPreview = city && Number.isInteger(minutes) && minutes > 0
    ? `${minutes} хв × ${money(city.tariffPerMinute)} грн = ${money(minutes * city.tariffPerMinute)} грн`
    : '—'

  function onSubmit(e: FormEvent) {
    e.preventDefault()
    const clientErrors: FieldErrors = {}
    const duration = values.durationMin.trim()
    if (duration !== '' && !/^\d+$/.test(duration))
      clientErrors.durationMin = ['Тривалість — ціле число хвилин']

    const input: CallInput = {
      subscriberId: values.subscriberId ? Number(values.subscriberId) : null,
      cityId: values.cityId ? Number(values.cityId) : null,
      callDate: values.callDate || null,
      durationMin: duration === '' ? null : Number(duration),
    }
    return form.submit(async () => {
      if (isNew) await api.calls.create(input)
      else await api.calls.update(Number(id), input)
      notify(isNew ? 'Розмову додано' : 'Зміни збережено')
      goBack()   // назад до списку з тим самим фільтром
    }, clientErrors)
  }

  return (
    <div className="form-narrow" style={{ maxWidth: 520 }}>
      <PageHeader title={isNew ? 'Нова розмова' : 'Редагування розмови'} />
      <ErrorAlert message={loadError} />
      {loading && <Loading />}

      {!loading && !loadError && (
        <form onSubmit={onSubmit} noValidate>
          {form.message && <div className="alert alert-danger">{form.message}</div>}

          <Field label="Абонент" required error={errors.subscriberId}>
            <select className={inputClass(errors.subscriberId, 'form-select')} {...bind('subscriberId')}>
              <option value="">— оберіть абонента —</option>
              {subscribers.map(s => <option key={s.id} value={s.id}>{s.fullName} ({s.phoneNumber})</option>)}
            </select>
          </Field>

          <Field label="Місто" required error={errors.cityId}>
            <select className={inputClass(errors.cityId, 'form-select')} {...bind('cityId')}>
              <option value="">— оберіть місто —</option>
              {cities.map(c => (
                <option key={c.id} value={c.id}>{c.cityName} ({c.phoneCode}), {money(c.tariffPerMinute)} грн/хв</option>
              ))}
            </select>
          </Field>

          <div className="row">
            <div className="col-sm-7">
              <Field label="Дата й час розмови" required error={errors.callDate}>
                <input type="datetime-local" className={inputClass(errors.callDate)} max={nowForInput()} {...bind('callDate')} />
              </Field>
            </div>
            <div className="col-sm-5">
              <Field label="Тривалість, хв" required error={errors.durationMin}>
                <input className={inputClass(errors.durationMin)} inputMode="numeric" placeholder="1–1440" {...bind('durationMin')} />
              </Field>
            </div>
          </div>

          <div className="card bg-light">
            <div className="card-body py-2">
              <div className="text-muted small">Вартість розмови</div>
              <div className="fs-5 fw-semibold">{costPreview}</div>
            </div>
          </div>

          <FormButtons saving={form.saving} onCancel={goBack} />
        </form>
      )}
    </div>
  )
}
