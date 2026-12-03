export interface TiendaDto {
  id: number
  nombre: string
  direccion: string
  latitud: number
  longitud: number
  activa: boolean
}

export interface CrearTiendaDto {
  nombre: string
  direccion: string
  latitud: number
  longitud: number
}

export type ActualizarTiendaDto = CrearTiendaDto

export type TiendaStatusFilter = 'todos' | 'activas' | 'inactivas'
