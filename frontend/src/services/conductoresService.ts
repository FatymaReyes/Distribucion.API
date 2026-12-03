import type { ActualizarConductorDto, ConductorDto, CrearConductorDto } from '../types/conductor'
import { apiRequest, apiRequestNoContent } from './httpClient'

const conductoresPath = '/conductores'

export const conductoresService = {
  listar(signal?: AbortSignal): Promise<ConductorDto[]> {
    return apiRequest<ConductorDto[]>(conductoresPath, { signal })
  },

  obtenerPorId(id: number, signal?: AbortSignal): Promise<ConductorDto> {
    return apiRequest<ConductorDto>(`${conductoresPath}/${id}`, { signal })
  },

  crear(solicitud: CrearConductorDto): Promise<ConductorDto> {
    return apiRequest<ConductorDto>(conductoresPath, {
      method: 'POST',
      body: JSON.stringify(solicitud),
    }, 201)
  },

  actualizar(id: number, solicitud: ActualizarConductorDto): Promise<void> {
    return apiRequestNoContent(`${conductoresPath}/${id}`, {
      method: 'PUT',
      body: JSON.stringify(solicitud),
    })
  },

  activar(id: number): Promise<void> {
    return apiRequestNoContent(`${conductoresPath}/${id}/activar`, { method: 'PATCH' })
  },

  desactivar(id: number): Promise<void> {
    return apiRequestNoContent(`${conductoresPath}/${id}/desactivar`, { method: 'PATCH' })
  },
}
