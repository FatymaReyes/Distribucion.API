export interface VehiculoDto {
  id: number
  marca: string
  modelo: string
  placas: string
  capacidadCarga: number
  activo: boolean
}

export interface CrearVehiculoDto {
  marca: string
  modelo: string
  placas: string
  capacidadCarga: number
}

export type ActualizarVehiculoDto = CrearVehiculoDto

export type VehiculoStatusFilter = 'todos' | 'activos' | 'inactivos'
