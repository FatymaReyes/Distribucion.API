export type EstadoAsignacion = 0 | 1 | 2 | 3
export type EstadoVisita = 0 | 1 | 2 | 3 | 4 | 5

export interface AsignacionDto {
  id: number
  conductorId: number
  nombreConductor: string
  apellidosConductor: string
  vehiculoId: number
  marcaVehiculo: string
  modeloVehiculo: string
  placasVehiculo: string
  versionRutaId: number
  rutaId: number
  nombreRuta: string
  numeroVersion: number
  fechaAsignacion: string
  estado: EstadoAsignacion
  fechaHoraInicioUtc: string | null
  fechaHoraFinUtc: string | null
}

export interface VisitaAsignacionDto {
  id: number
  paradaRutaId: number
  tiendaId: number
  orden: number
  nombreTiendaSnapshot: string
  direccionTiendaSnapshot: string
  latitudTiendaSnapshot: number
  longitudTiendaSnapshot: number
  estado: EstadoVisita
  fechaHoraLlegadaUtc: string | null
  fechaHoraFinalizacionUtc: string | null
  comentario: string | null
}

export interface AsignacionDetalleDto {
  asignacion: AsignacionDto
  visitas: VisitaAsignacionDto[]
}

export interface CrearAsignacionDto {
  versionRutaId: number
  conductorId: number
  vehiculoId: number
}

export interface CancelarAsignacionDto {
  comentario?: string
}
