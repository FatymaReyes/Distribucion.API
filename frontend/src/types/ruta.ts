export type EstadoRuta = 0 | 1

export interface RutaDto {
  id: number
  nombre: string
  fechaCreacion: string
  estado: EstadoRuta
}

export interface RutaDetalleDto extends RutaDto {
  versiones: VersionRutaDto[]
}

export interface CrearRutaDto {
  nombre: string
}

export type ActualizarRutaDto = CrearRutaDto

export interface VersionRutaDto {
  id: number
  numeroVersion: number
  fechaCreacionUtc: string
  paradas: ParadaRutaDto[]
}

export interface CrearVersionRutaDto {
  numeroVersion: number
}

export interface ParadaRutaDto {
  id: number
  tiendaId: number
  orden: number
  nombreTiendaSnapshot: string
  direccionTiendaSnapshot: string
  latitudTiendaSnapshot: number
  longitudTiendaSnapshot: number
}

export interface AgregarParadaRutaDto {
  tiendaId: number
  orden: number
}
