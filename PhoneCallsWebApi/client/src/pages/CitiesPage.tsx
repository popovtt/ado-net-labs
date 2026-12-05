import { Link } from 'react-router'
import { api } from '../api/client'
import type { City } from '../api/types'
import { ErrorAlert, Loading, PageHeader } from '../components/Ui'
import { money } from '../format'
import { useDelete } from '../hooks/useDelete'
import { useLoad } from '../hooks/useLoad'

/** Міста й тарифи з підсумками розмов. */
export function CitiesPage() {
  const { data, error, loading, reload } = useLoad(() => api.cities.list(), [])

  const del = useDelete<City>({
    remove: c => api.cities.remove(c.id),
    question: c => `Видалити місто «${c.cityName}»?`,
    done: 'Місто видалено',
    after: reload,
  })

  return (
    <>
      <PageHeader title="Міста й тарифи">
        <Link to="/cities/new" className="btn btn-primary">+ Додати місто</Link>
      </PageHeader>

      <ErrorAlert message={error} onRetry={reload} />
      {loading && !data && <Loading />}

      {data && (
        <div className="table-responsive">
          <table className="table table-hover">
            <thead className="table-light">
              <tr>
                <th>Місто</th><th>Код</th><th className="num">Тариф, грн/хв</th>
                <th className="num">Розмов</th><th className="num">Хвилин</th><th className="num">Сума, грн</th><th />
              </tr>
            </thead>
            <tbody>
              {data.map(c => (
                <tr key={c.id}>
                  <td>{c.cityName}</td>
                  <td>{c.phoneCode}</td>
                  <td className="num">{money(c.tariffPerMinute)}</td>
                  <td className="num">{c.callsCount}</td>
                  <td className="num">{c.minutes}</td>
                  <td className="num">{money(c.total)}</td>
                  <td className="actions">
                    <Link to={`/calls?cityId=${c.id}`} className="btn btn-sm btn-outline-secondary me-1">Розмови</Link>
                    <Link to={`/cities/${c.id}/edit`} className="btn btn-sm btn-outline-primary me-1">Змінити</Link>
                    <button className="btn btn-sm btn-outline-danger" onClick={() => del.ask(c)}>Видалити</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {del.dialog}
    </>
  )
}
