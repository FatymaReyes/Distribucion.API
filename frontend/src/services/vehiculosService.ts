import type { ActualizarVehiculoDto, CrearVehiculoDto, VehiculoDto } from '../types/vehiculo'
import { apiRequest, apiRequestNoContent } from './httpClient'

const vehiculosPath = '/vehiculos'

export const vehiculosService = {
  listar(signal?: AbortSignal): Promise<VehiculoDto[]> {
    return apiRequest<VehiculoDto[]>(vehiculosPath, { signal })
  },

  obtenerPorId(id: number, signal?: AbortSignal): Promise<VehiculoDto> {
    return apiRequest<VehiculoDto>(`${vehiculosPath}/${id}`, { signal })
  },

  crear(solicitud: CrearVehiculoDto): Promise<VehiculoDto> {
    return apiRequest<VehiculoDto>(vehiculosPath, {
      method: 'POST',
      body: JSON.stringify(solicitud),
    }, 201)
  },

  actualizar(id: number, solicitud: ActualizarVehiculoDto): Promise<void> {
    return apiRequestNoContent(`${vehiculosPath}/${id}`, {
      method: 'PUT',
      body: JSON.stringify(solicitud),
    })
  },

  activar(id: number): Promise<void> {
    return apiRequestNoContent(`${vehiculosPath}/${id}/activar`, { method: 'PATCH' })
  },

  desactivar(id: number): Promise<void> {
    return apiRequestNoContent(`${vehiculosPath}/${id}/desactivar`, { method: 'PATCH' })
  },
}
