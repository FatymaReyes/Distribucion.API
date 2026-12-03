import type { AsignacionDetalleDto, AsignacionDto, CancelarAsignacionDto, CrearAsignacionDto, EstadoAsignacion } from '../types/asignacion'
import { apiRequest, apiRequestNoContent } from './httpClient'

const asignacionesPath = '/asignaciones'

interface AsignacionFilters {
  conductorId?: number
  estado?: EstadoAsignacion
  signal?: AbortSignal
}

export const asignacionesService = {
  listar(filters: AsignacionFilters = {}): Promise<AsignacionDto[]> {
    const query = new URLSearchParams()
    if (filters.conductorId !== undefined) {
      query.set('conductorId', filters.conductorId.toString())
    }
    if (filters.estado !== undefined) {
      query.set('estado', filters.estado.toString())
    }
    const queryString = query.toString()
    return apiRequest<AsignacionDto[]>(queryString ? `${asignacionesPath}?${queryString}` : asignacionesPath, { signal: filters.signal })
  },

  obtenerPorId(id: number, signal?: AbortSignal): Promise<AsignacionDetalleDto> {
    return apiRequest<AsignacionDetalleDto>(`${asignacionesPath}/${id}`, { signal })
  },

  crear(solicitud: CrearAsignacionDto): Promise<AsignacionDetalleDto> {
    return apiRequest<AsignacionDetalleDto>(asignacionesPath, {
      method: 'POST',
      body: JSON.stringify(solicitud),
    }, 201)
  },

  iniciar(id: number): Promise<void> {
    return apiRequestNoContent(`${asignacionesPath}/${id}/iniciar`, { method: 'PATCH' })
  },

  completar(id: number): Promise<void> {
    return apiRequestNoContent(`${asignacionesPath}/${id}/completar`, { method: 'PATCH' })
  },

  cancelar(id: number, solicitud?: CancelarAsignacionDto): Promise<void> {
    return apiRequestNoContent(`${asignacionesPath}/${id}/cancelar`, {
      method: 'PATCH',
      ...(solicitud ? { body: JSON.stringify(solicitud) } : {}),
    })
  },
}
