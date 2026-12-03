import type { ActualizarTiendaDto, CrearTiendaDto, TiendaDto } from '../types/tienda'
import { apiRequest, apiRequestNoContent } from './httpClient'

const tiendasPath = '/tiendas'

export const tiendasService = {
  listar(signal?: AbortSignal): Promise<TiendaDto[]> {
    return apiRequest<TiendaDto[]>(tiendasPath, { signal })
  },

  obtenerPorId(id: number, signal?: AbortSignal): Promise<TiendaDto> {
    return apiRequest<TiendaDto>(`${tiendasPath}/${id}`, { signal })
  },

  crear(solicitud: CrearTiendaDto): Promise<TiendaDto> {
    return apiRequest<TiendaDto>(tiendasPath, {
      method: 'POST',
      body: JSON.stringify(solicitud),
    }, 201)
  },

  actualizar(id: number, solicitud: ActualizarTiendaDto): Promise<void> {
    return apiRequestNoContent(`${tiendasPath}/${id}`, {
      method: 'PUT',
      body: JSON.stringify(solicitud),
    })
  },

  activar(id: number): Promise<void> {
    return apiRequestNoContent(`${tiendasPath}/${id}/activar`, { method: 'PATCH' })
  },

  desactivar(id: number): Promise<void> {
    return apiRequestNoContent(`${tiendasPath}/${id}/desactivar`, { method: 'PATCH' })
  },
}
