import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { api } from '../api/client'
import type { SubscriberListItem } from '../api/types'
import { ErrorAlert, Loading, PageHeader } from '../components/Ui'
import { useDelete } from '../hooks/useDelete'
import { useLoad } from '../hooks/useLoad'

/** Абоненти: пошук «на льоту», перехід до розмов, редагування, видалення. */
export function SubscribersPage() {
  const [search, setSearch] = useState('')
  const [term, setTerm] = useState('')   // те, що реально шукаємо — з затримкою після введення

  useEffect(() => {
    const t = setTimeout(() => setTerm(search.trim()), 300)
    return () => clearTimeout(t)
  }, [search])

  const { data, error, loading, reload } = useLoad(() => api.subscribers.list(term), [term])

  const del = useDelete<SubscriberListItem>({
    remove: s => api.subscribers.remove(s.id),
    question: s => `Видалити абонента «${s.fullName}»?`,
    done: 'Абонента видалено',
    after: reload,
  })

  return (
    <>
      <PageHeader title="Абоненти">
        <Link to="/subscribers/new" className="btn btn-primary">+ Додати абонента</Link>
      </PageHeader>

      <div className="d-flex align-items-center gap-3 mb-3">
        <input type="search" className="form-control" style={{ maxWidth: 420 }} value={search}
               placeholder="Пошук за ПІБ, телефоном або вулицею…" onChange={e => setSearch(e.target.value)} />
        {loading && <span className="spinner-border spinner-border-sm text-secondary" />}
      </div>

      <ErrorAlert message={error} onRetry={reload} />
      {loading && !data && <Loading />}

      {data && (
        data.length === 0 ? <p className="text-muted">Абонентів не знайдено.</p> : (
          <div className="table-responsive">
            <table className="table table-hover">
              <thead className="table-light">
                <tr><th>ПІБ</th><th>Телефон</th><th>Адреса</th><th className="num">Розмов</th><th /></tr>
              </thead>
              <tbody>
                {data.map(s => (
                  <tr key={s.id}>
                    <td>{s.fullName}</td>
                    <td>{s.phoneNumber}</td>
                    <td>{s.address}</td>
                    <td className="num">{s.callsCount}</td>
                    <td className="actions">
                      <Link to={`/calls?subscriberId=${s.id}`} className="btn btn-sm btn-outline-secondary me-1">Розмови</Link>
                      <Link to={`/subscribers/${s.id}/edit`} className="btn btn-sm btn-outline-primary me-1">Змінити</Link>
                      <button className="btn btn-sm btn-outline-danger" onClick={() => del.ask(s)}>Видалити</button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )
      )}
      {del.dialog}
    </>
  )
}
