import { useState, type ChangeEvent } from 'react'
import { ApiError } from '../api/client'
import type { FieldErrors } from '../api/types'

/**
 * Стан форми: значення полів (рядки, як у &lt;input&gt;), помилки полів і загальне повідомлення.
 * submit() виконує запит до API; відповідь 400 розкладається по полях, решта помилок — над формою.
 */
export function useForm<V extends Record<string, string>>(initial: V) {
  const [values, setValues] = useState<V>(initial)
  const [errors, setErrors] = useState<FieldErrors>({})
  const [message, setMessage] = useState<string>()
  const [saving, setSaving] = useState(false)

  /** Прив'язка поля: {...bind('lastName')} */
  const bind = (name: keyof V & string) => ({
    name,
    value: values[name],
    onChange: (e: ChangeEvent<HTMLInputElement | HTMLSelectElement>) => {
      setValues(v => ({ ...v, [name]: e.target.value }))
      // Помилка поля зникає, щойно користувач його змінює
      setErrors(errs => {
        const rest = { ...errs }
        delete rest[name]
        return rest
      })
    },
  })

  async function submit(action: () => Promise<void>, clientErrors: FieldErrors = {}) {
    // Перевірки, які можна зробити без сервера (напр., «1,2х» — не число), — одразу
    if (Object.keys(clientErrors).length > 0) {
      setErrors(clientErrors)
      setMessage('Виправте помилки у формі.')
      return
    }
    setSaving(true)
    setMessage(undefined)
    try {
      await action()
      setErrors({})
    } catch (e) {
      if (e instanceof ApiError) {
        setErrors(e.fieldErrors)
        setMessage(e.message)
      } else {
        setMessage(e instanceof Error ? e.message : String(e))
      }
    } finally {
      setSaving(false)
    }
  }

  return { values, setValues, errors, message, setMessage, saving, bind, submit }
}
