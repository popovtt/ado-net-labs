import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { api } from '../api/client'
import { ErrorAlert, Loading, PageHeader } from '../components/Ui'
import { money } from '../format'
import { useLoad } from '../hooks/useLoad'

/** Головна: статистика й підсумки по абонентах. */
export function HomePage() {
  const { data, error, loading, reload } = useLoad(() => api.report.summary(), [])
  const [onlyMultiCity, setOnlyMultiCity] = useState(false)
  const navigate = useNavigate()

  const rows = data?.rows.filter(r => !onlyMultiCity || r.cities >= 2) ?? []

  return (
    <>
      <PageHeader title="Телефонні розмови" />
      <ErrorAlert message={error} onRetry={reload} />
      {loading && !data && <Loading />}

      {data && (
        <>
          <div className="row g-3 mb-4">
            <Stat to="/subscribers" label="Абонентів" value={data.subscribersCount} />
            <Stat to="/cities" label="Міст" value={data.citiesCount} />
            <Stat to="/calls" label="Розмов" value={data.callsCount} />
            <Stat label="Загальна вартість" value={`${money(data.totalCost)} грн`} />
          </div>

          <h2 className="h5">Підсумки по абонентах</h2>
          <div className="form-check mb-2">
            <input className="form-check-input" type="checkbox" id="multiCity"
                   checked={onlyMultiCity} onChange={e => setOnlyMultiCity(e.target.checked)} />
            <label className="form-check-label" htmlFor="multiCity">
              Лише абоненти, які дзвонили щонайменше у два різні міста (у таблиці виділені зеленим)
            </label>
          </div>
          <p className="text-muted small">Натисніть на рядок, щоб переглянути розмови абонента.</p>

          <div className="table-responsive">
            <table className="table table-hover">
              <thead className="table-light">
                <tr>
                  <th>Абонент</th><th>Телефон</th>
                  <th className="num">Розмов</th><th className="num">Різних міст</th>
                  <th className="num">Хвилин</th><th className="num">Сума, грн</th>
                </tr>
              </thead>
              <tbody>
                {rows.map(r => (
                  <tr key={r.subscriberId} className={`clickable ${r.cities >= 2 ? 'table-success' : ''}`}
                      onClick={() => navigate(`/calls?subscriberId=${r.subscriberId}`)}>
                    <td>{r.subscriber}</td>
                    <td>{r.phone}</td>
                    <td className="num">{r.calls}</td>
                    <td className="num">{r.cities}</td>
                    <td className="num">{r.minutes}</td>
                    <td className="num">{money(r.total)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}
    </>
  )
}

function Stat({ label, value, to }: { label: string; value: string | number; to?: string }) {
  const body = (
    <div className="card-body">
      <div className="text-muted small">{label}</div>
      <div className="value">{value}</div>
    </div>
  )
  return (
    <div className="col-6 col-md-3">
      {to ? <Link to={to} className="card stat h-100">{body}</Link> : <div className="card stat h-100">{body}</div>}
    </div>
  )
}
