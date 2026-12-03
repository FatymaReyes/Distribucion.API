export interface ConductorDto {
  id: number
  nombre: string
  apellidos: string
  telefono: string
  correo: string
  activo: boolean
}

export interface CrearConductorDto {
  nombre: string
  apellidos: string
  telefono: string
  correo: string
}

export type ActualizarConductorDto = CrearConductorDto

export type ConductorStatusFilter = 'todos' | 'activos' | 'inactivos'
