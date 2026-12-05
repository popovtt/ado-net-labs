import { useEffect, useState, type FormEvent } from 'react'
import { useParams } from 'react-router'
import { api } from '../api/client'
import type { FieldErrors } from '../api/types'
import { FormButtons } from '../components/FormButtons'
import { useNotify } from '../components/notify'
import { inputClass } from '../components/inputClass'
import { ErrorAlert, Field, Loading, PageHeader } from '../components/Ui'
import { parseNumber } from '../format'
import { useForm } from '../hooks/useForm'
import { useGoBack } from '../hooks/useGoBack'

/** Створення й редагування міста. Тариф приймається і з комою, і з крапкою. */
export function CityFormPage() {
  const { id } = useParams()
  const isNew = id === undefined
  const goBack = useGoBack('/cities')
  const notify = useNotify()
  const form = useForm({ cityName: '', phoneCode: '', tariffPerMinute: '' })
  const { errors, bind, setValues } = form
  const [loadError, setLoadError] = useState<string>()
  const [loading, setLoading] = useState(!isNew)

  useEffect(() => {
    if (isNew) return
    api.cities.get(Number(id))
      .then(c => setValues({
        cityName: c.cityName,
        phoneCode: c.phoneCode,
        tariffPerMinute: c.tariffPerMinute.toFixed(2).replace('.', ','),
      }))
      .catch((e: Error) => setLoadError(e.message))
      .finally(() => setLoading(false))
  }, [id, isNew, setValues])

  function onSubmit(e: FormEvent) {
    e.preventDefault()
    const tariff = parseNumber(form.values.tariffPerMinute)
    const clientErrors: FieldErrors = Number.isNaN(tariff)
      ? { tariffPerMinute: ['Тариф має бути числом, напр. 1,25'] }
      : {}

    const input = { cityName: form.values.cityName, phoneCode: form.values.phoneCode, tariffPerMinute: tariff }
    return form.submit(async () => {
      if (isNew) await api.cities.create(input)
      else await api.cities.update(Number(id), input)
      notify(isNew ? 'Місто додано' : 'Зміни збережено')
      goBack()
    }, clientErrors)
  }

  return (
    <div className="form-narrow" style={{ maxWidth: 420 }}>
      <PageHeader title={isNew ? 'Нове місто' : 'Редагування міста'} />
      <ErrorAlert message={loadError} />
      {loading && <Loading />}

      {!loading && !loadError && (
        <form onSubmit={onSubmit} noValidate>
          {form.message && <div className="alert alert-danger">{form.message}</div>}

          <Field label="Назва міста" required error={errors.cityName}>
            <input className={inputClass(errors.cityName)} maxLength={50} autoFocus {...bind('cityName')} />
          </Field>
          <Field label="Телефонний код" required error={errors.phoneCode} hint="3–6 цифр, напр. 044">
            <input className={inputClass(errors.phoneCode)} maxLength={6} inputMode="numeric" {...bind('phoneCode')} />
          </Field>
          <Field label="Тариф за 1 хв, грн" required error={errors.tariffPerMinute}>
            <input className={inputClass(errors.tariffPerMinute)} inputMode="decimal" placeholder="1,25"
                   {...bind('tariffPerMinute')} />
          </Field>

          <FormButtons saving={form.saving} onCancel={goBack} />
        </form>
      )}
    </div>
  )
}
