import { Link, useSearchParams } from 'react-router'
import { api } from '../api/client'
import type { Call } from '../api/types'
import { ErrorAlert, Loading, PageHeader } from '../components/Ui'
import { dateTime, money } from '../format'
import { useDelete } from '../hooks/useDelete'
import { useLoad } from '../hooks/useLoad'

/**
 * Розмови з фільтром за абонентом і містом. Фільтр зберігається в адресі (/calls?subscriberId=3&cityId=1),
 * тож на нього можна послатися з інших сторінок, і він переживає оновлення сторінки.
 */
export function CallsPage() {
  const [params, setParams] = useSearchParams()
  const subscriberId = Number(params.get('subscriberId')) || undefined
  const cityId = Number(params.get('cityId')) || undefined

  const lookups = useLoad(() => Promise.all([api.subscribers.list(), api.cities.list()]), [])
  const [subscribers, cities] = lookups.data ?? [[], []]
  const calls = useLoad(() => api.calls.list({ subscriberId, cityId }), [subscriberId, cityId])

  function setFilter(name: 'subscriberId' | 'cityId', value: string) {
    const next = new URLSearchParams(params)
    if (value) next.set(name, value)
    else next.delete(name)
    setParams(next)
  }

  const del = useDelete<Call>({
    remove: c => api.calls.remove(c.id),
    question: c => `Видалити розмову ${c.subscriber} з містом ${c.city} від ${dateTime(c.callDate)}?`,
    done: 'Розмову видалено',
    after: calls.reload,
  })

  // Нова розмова — з абонентом і містом, вибраними у фільтрі
  const newLink = `/calls/new?${new URLSearchParams({
    ...(subscriberId && { subscriberId: String(subscriberId) }),
    ...(cityId && { cityId: String(cityId) }),
  })}`

  const data = calls.data
  return (
    <>
      <PageHeader title="Телефонні розмови">
        <Link to={newLink} className="btn btn-primary">+ Додати розмову</Link>
      </PageHeader>

      <div className="row g-2 align-items-end mb-3">
        <div className="col-md-5">
          <label className="form-label small fw-semibold mb-1">Абонент</label>
          <select className="form-select" value={subscriberId ?? ''} onChange={e => setFilter('subscriberId', e.target.value)}>
            <option value="">— усі абоненти —</option>
            {subscribers.map(s => <option key={s.id} value={s.id}>{s.fullName} ({s.phoneNumber})</option>)}
          </select>
        </div>
        <div className="col-md-3">
          <label className="form-label small fw-semibold mb-1">Місто</label>
          <select className="form-select" value={cityId ?? ''} onChange={e => setFilter('cityId', e.target.value)}>
            <option value="">— усі міста —</option>
            {cities.map(c => <option key={c.id} value={c.id}>{c.cityName} ({c.phoneCode})</option>)}
          </select>
        </div>
        <div className="col-auto">
          <button className="btn btn-outline-secondary" disabled={!subscriberId && !cityId} onClick={() => setParams({})}>
            Скинути фільтр
          </button>
        </div>
        <div className="col-auto">
          {calls.loading && <span className="spinner-border spinner-border-sm text-secondary" />}
        </div>
      </div>

      <ErrorAlert message={lookups.error ?? calls.error} onRetry={() => { lookups.reload(); calls.reload() }} />
      {calls.loading && !data && <Loading />}

      {data && (
        <>
          <div className="table-responsive">
            <table className="table table-hover">
              <thead className="table-light">
                <tr>
                  <th>Дата й час</th><th>Абонент</th><th>Місто</th><th>Код</th>
                  <th className="num">Хвилин</th><th className="num">Тариф</th><th className="num">Вартість</th><th />
                </tr>
              </thead>
              <tbody>
                {data.items.length === 0 && (
                  <tr><td colSpan={8} className="text-muted text-center py-4">Розмов за цим фільтром немає.</td></tr>
                )}
                {data.items.map(c => (
                  <tr key={c.id}>
                    <td className="text-nowrap">{dateTime(c.callDate)}</td>
                    <td>{c.subscriber}</td>
                    <td>{c.city}</td>
                    <td>{c.phoneCode}</td>
                    <td className="num">{c.durationMin}</td>
                    <td className="num">{money(c.tariff)}</td>
                    <td className="num">{money(c.cost)}</td>
                    <td className="actions">
                      <Link to={`/calls/${c.id}/edit`} className="btn btn-sm btn-outline-primary me-1">Змінити</Link>
                      <button className="btn btn-sm btn-outline-danger" onClick={() => del.ask(c)}>Видалити</button>
                    </td>
                  </tr>
                ))}
              </tbody>
              <tfoot className="table-light fw-semibold">
                <tr>
                  <td colSpan={4}>Разом розмов: {data.items.length}</td>
                  <td className="num">{data.totalMinutes}</td>
                  <td />
                  <td className="num">{money(data.totalCost)}</td>
                  <td />
                </tr>
              </tfoot>
            </table>
          </div>
        </>
      )}
      {del.dialog}
    </>
  )
}
