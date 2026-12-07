import { useEffect, useState, type FormEvent } from 'react'
import { useParams } from 'react-router'
import { api } from '../api/client'
import type { SubscriberInput } from '../api/types'
import { FormButtons } from '../components/FormButtons'
import { useNotify } from '../components/notify'
import { inputClass } from '../components/inputClass'
import { ErrorAlert, Field, Loading, PageHeader } from '../components/Ui'
import { emptyToNull } from '../format'
import { useForm } from '../hooks/useForm'
import { useGoBack } from '../hooks/useGoBack'

const empty = { lastName: '', firstName: '', middleName: '', phoneNumber: '', street: '', house: '', apartment: '' }

/** Створення (/subscribers/new) і редагування (/subscribers/:id/edit) абонента. */
export function SubscriberFormPage() {
  const { id } = useParams()
  const isNew = id === undefined
  const goBack = useGoBack('/subscribers')
  const notify = useNotify()
  const form = useForm(empty)
  const { errors, bind, setValues } = form
  const [loadError, setLoadError] = useState<string>()
  const [loading, setLoading] = useState(!isNew)

  useEffect(() => {
    if (isNew) return
    api.subscribers.get(Number(id))
      .then(s => setValues({
        lastName: s.lastName, firstName: s.firstName, middleName: s.middleName ?? '', phoneNumber: s.phoneNumber,
        street: s.street, house: s.house, apartment: s.apartment ?? '',
      }))
      .catch((e: Error) => setLoadError(e.message))
      .finally(() => setLoading(false))
  }, [id, isNew, setValues])

  function onSubmit(e: FormEvent) {
    e.preventDefault()
    const v = form.values
    const input: SubscriberInput = {
      ...v,
      middleName: emptyToNull(v.middleName),
      apartment: emptyToNull(v.apartment),
    }
    return form.submit(async () => {
      if (isNew) await api.subscribers.create(input)
      else await api.subscribers.update(Number(id), input)
      notify(isNew ? 'Абонента додано' : 'Зміни збережено')
      goBack()
    })
  }

  return (
    <div className="form-narrow">
      <PageHeader title={isNew ? 'Новий абонент' : 'Редагування абонента'} />
      <ErrorAlert message={loadError} />
      {loading && <Loading />}

      {!loading && !loadError && (
        <form onSubmit={onSubmit} noValidate>
          {form.message && <div className="alert alert-danger">{form.message}</div>}

          <div className="row">
            <div className="col-md-4">
              <Field label="Прізвище" required error={errors.lastName}>
                <input className={inputClass(errors.lastName)} maxLength={50} autoFocus {...bind('lastName')} />
              </Field>
            </div>
            <div className="col-md-4">
              <Field label="Ім'я" required error={errors.firstName}>
                <input className={inputClass(errors.firstName)} maxLength={50} {...bind('firstName')} />
              </Field>
            </div>
            <div className="col-md-4">
              <Field label="По батькові" error={errors.middleName}>
                <input className={inputClass(errors.middleName)} maxLength={50} {...bind('middleName')} />
              </Field>
            </div>
          </div>

          <Field label="Телефонний номер" required error={errors.phoneNumber} hint="Напр. 41-23-45">
            <input className={inputClass(errors.phoneNumber)} type="tel" maxLength={20} {...bind('phoneNumber')} />
          </Field>

          <Field label="Вулиця" required error={errors.street}>
            <input className={inputClass(errors.street)} maxLength={100} placeholder="вул. Київська" {...bind('street')} />
          </Field>

          <div className="row">
            <div className="col-6">
              <Field label="Будинок" required error={errors.house}>
                <input className={inputClass(errors.house)} maxLength={10} {...bind('house')} />
              </Field>
            </div>
            <div className="col-6">
              <Field label="Квартира" error={errors.apartment}>
                <input className={inputClass(errors.apartment)} maxLength={10} {...bind('apartment')} />
              </Field>
            </div>
          </div>

          <FormButtons saving={form.saving} onCancel={goBack} />
        </form>
      )}
    </div>
  )
}
