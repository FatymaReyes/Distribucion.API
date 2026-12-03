import type {
  ActualizarRutaDto,
  AgregarParadaRutaDto,
  CrearRutaDto,
  CrearVersionRutaDto,
  ParadaRutaDto,
  RutaDetalleDto,
  RutaDto,
  VersionRutaDto,
} from '../types/ruta'
import { apiRequest, apiRequestNoContent } from './httpClient'

const rutasPath = '/rutas'

export const rutasService = {
  listar(signal?: AbortSignal): Promise<RutaDto[]> {
    return apiRequest<RutaDto[]>(rutasPath, { signal })
  },

  obtenerPorId(id: number, signal?: AbortSignal): Promise<RutaDetalleDto> {
    return apiRequest<RutaDetalleDto>(`${rutasPath}/${id}`, { signal })
  },

  crear(solicitud: CrearRutaDto): Promise<RutaDto> {
    return apiRequest<RutaDto>(rutasPath, {
      method: 'POST',
      body: JSON.stringify(solicitud),
    }, 201)
  },

  actualizar(id: number, solicitud: ActualizarRutaDto): Promise<void> {
    return apiRequestNoContent(`${rutasPath}/${id}`, {
      method: 'PUT',
      body: JSON.stringify(solicitud),
    })
  },

  activar(id: number): Promise<void> {
    return apiRequestNoContent(`${rutasPath}/${id}/activar`, { method: 'PATCH' })
  },

  desactivar(id: number): Promise<void> {
    return apiRequestNoContent(`${rutasPath}/${id}/desactivar`, { method: 'PATCH' })
  },

  crearVersion(rutaId: number, solicitud: CrearVersionRutaDto): Promise<VersionRutaDto> {
    return apiRequest<VersionRutaDto>(`${rutasPath}/${rutaId}/versiones`, {
      method: 'POST',
      body: JSON.stringify(solicitud),
    }, 201)
  },

  obtenerVersion(rutaId: number, versionRutaId: number, signal?: AbortSignal): Promise<VersionRutaDto> {
    return apiRequest<VersionRutaDto>(`${rutasPath}/${rutaId}/versiones/${versionRutaId}`, { signal })
  },

  agregarParada(rutaId: number, versionRutaId: number, solicitud: AgregarParadaRutaDto): Promise<ParadaRutaDto> {
    return apiRequest<ParadaRutaDto>(`${rutasPath}/${rutaId}/versiones/${versionRutaId}/paradas`, {
      method: 'POST',
      body: JSON.stringify(solicitud),
    }, 201)
  },
}
