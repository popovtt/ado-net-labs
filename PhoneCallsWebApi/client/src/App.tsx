import { NavLink, Outlet, Route, Routes } from 'react-router'
import { NotificationsProvider } from './components/Notifications'
import { CallFormPage } from './pages/CallFormPage'
import { CallsPage } from './pages/CallsPage'
import { CitiesPage } from './pages/CitiesPage'
import { CityFormPage } from './pages/CityFormPage'
import { HomePage } from './pages/HomePage'
import { NotFoundPage } from './pages/NotFoundPage'
import { SubscriberFormPage } from './pages/SubscriberFormPage'
import { SubscribersPage } from './pages/SubscribersPage'

/** Маршрути клієнта. Сервер віддає index.html для будь-якої адреси поза /api, тож працює й оновлення сторінки. */
export function App() {
  return (
    <NotificationsProvider>
      <Routes>
        <Route element={<Layout />}>
          <Route index element={<HomePage />} />
          <Route path="subscribers" element={<SubscribersPage />} />
          <Route path="subscribers/new" element={<SubscriberFormPage />} />
          <Route path="subscribers/:id/edit" element={<SubscriberFormPage />} />
          <Route path="cities" element={<CitiesPage />} />
          <Route path="cities/new" element={<CityFormPage />} />
          <Route path="cities/:id/edit" element={<CityFormPage />} />
          <Route path="calls" element={<CallsPage />} />
          <Route path="calls/new" element={<CallFormPage />} />
          <Route path="calls/:id/edit" element={<CallFormPage />} />
          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Routes>
    </NotificationsProvider>
  )
}

function Layout() {
  const link = ({ isActive }: { isActive: boolean }) => `nav-link${isActive ? ' active' : ''}`
  return (
    <>
      <nav className="navbar navbar-expand-md navbar-dark bg-primary mb-4">
        <div className="container">
          <NavLink className="navbar-brand" to="/">📞 Телефонні розмови</NavLink>
          <ul className="navbar-nav me-auto">
            <li className="nav-item"><NavLink className={link} to="/" end>Головна</NavLink></li>
            <li className="nav-item"><NavLink className={link} to="/subscribers">Абоненти</NavLink></li>
            <li className="nav-item"><NavLink className={link} to="/cities">Міста й тарифи</NavLink></li>
            <li className="nav-item"><NavLink className={link} to="/calls">Розмови</NavLink></li>
          </ul>
          <a className="nav-link text-white-50 small" href="/scalar" target="_blank" rel="noreferrer">API ↗</a>
        </div>
      </nav>
      <main className="container pb-5">
        <Outlet />
      </main>
    </>
  )
}
