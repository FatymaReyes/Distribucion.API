import type { VisitaAsignacionDto } from '../types/asignacion'
import type { MarcarVisitaNoCompletadaDto } from '../types/visita'
import { apiRequest, apiRequestNoContent } from './httpClient'

function visitasPath(asignacionId: number) {
  return `/asignaciones/${asignacionId}/visitas`
}

export const visitasService = {
  listarPorAsignacion(asignacionId: number, signal?: AbortSignal): Promise<VisitaAsignacionDto[]> {
    return apiRequest<VisitaAsignacionDto[]>(visitasPath(asignacionId), { signal })
  },

  iniciarTraslado(asignacionId: number, visitaId: number): Promise<void> {
    return apiRequestNoContent(`${visitasPath(asignacionId)}/${visitaId}/iniciar`, { method: 'PATCH' })
  },

  registrarLlegada(asignacionId: number, visitaId: number): Promise<void> {
    return apiRequestNoContent(`${visitasPath(asignacionId)}/${visitaId}/llegada`, { method: 'PATCH' })
  },

  completar(asignacionId: number, visitaId: number): Promise<void> {
    return apiRequestNoContent(`${visitasPath(asignacionId)}/${visitaId}/completar`, { method: 'PATCH' })
  },

  marcarNoCompletada(asignacionId: number, visitaId: number, solicitud: MarcarVisitaNoCompletadaDto): Promise<void> {
    return apiRequestNoContent(`${visitasPath(asignacionId)}/${visitaId}/no-completada`, {
      method: 'PATCH',
      body: JSON.stringify(solicitud),
    })
  },
}
