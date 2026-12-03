import { Navigate, Route, Routes } from 'react-router-dom'
import { LoginPage } from '../pages/LoginPage'
import { SimulationLayout } from '../layouts/SimulationLayout'
import { SimulacionPage } from '../pages/SimulacionPage'
import { AnonymousOnlyRoute, RequireAdministrator } from './ProtectedRoutes'

export function AppRoutes() {
  return (
    <Routes>
      <Route
        element={(
          <AnonymousOnlyRoute>
            <LoginPage />
          </AnonymousOnlyRoute>
        )}
        path="/login"
      />
      <Route element={<RequireAdministrator />}>
        <Route element={<SimulationLayout />} path="/">
          <Route element={<SimulacionPage />} index />
          <Route element={<Navigate replace to="/" />} path="*" />
        </Route>
      </Route>
    </Routes>
  )
}
