import { Link } from 'react-router'

export function NotFoundPage() {
  return (
    <div className="text-center py-5">
      <h1 className="h3">Сторінку не знайдено</h1>
      <Link to="/" className="btn btn-primary mt-3">На головну</Link>
    </div>
  )
}
