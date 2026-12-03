import { useEffect, useMemo, useRef, useState } from 'react'
import { ArrowDown, ArrowUp, CircleAlert, LoaderCircle, RefreshCw, Trash2 } from 'lucide-react'
import { Toast, type ToastMessage } from '../components/Toast'
import { VisitaNoCompletadaDialog } from '../components/VisitaNoCompletadaDialog'
import { asignacionesService } from '../services/asignacionesService'
import { conductoresService } from '../services/conductoresService'
import { ApiError } from '../services/httpClient'
import { rutasService } from '../services/rutasService'
import { tiendasService } from '../services/tiendasService'
import { vehiculosService } from '../services/vehiculosService'
import { visitasService } from '../services/visitasService'
import type { AsignacionDetalleDto, AsignacionDto, VisitaAsignacionDto } from '../types/asignacion'
import type { ConductorDto } from '../types/conductor'
import type { TiendaDto } from '../types/tienda'
import type { VehiculoDto } from '../types/vehiculo'

type Point = { x: number; y: number }
type StoreSpot = { marker: Point; stop: Point; labelY: number }
type Catalogs = { conductores: ConductorDto[]; vehiculos: VehiculoDto[]; tiendas: TiendaDto[]; asignaciones: AsignacionDto[]; activeDetails: AsignacionDetalleDto[] }
type Scenario = { drivers: number[]; vehicles: number[]; stores: number[] }

function isActive(assignment: AsignacionDto) {
  return assignment.estado === 0 || assignment.estado === 1
}

function reservedStores(details: AsignacionDetalleDto[]) {
  const reservations = new Map<number, AsignacionDto[]>()
  for (const { asignacion, visitas } of details) {
    if (!isActive(asignacion)) continue
    for (const visit of visitas.filter((item) => item.estado < 3)) {
      reservations.set(visit.tiendaId, [...(reservations.get(visit.tiendaId) ?? []), asignacion])
    }
  }
  return reservations
}

const scenarioKey = 'distribucion.simulacion.escenario.v1'
const mapSize = { width: 1500, height: 980 }
const roadSize = 54
const verticalRoads = [160, 430, 700, 970, 1240]
const horizontalRoads = [130, 340, 550, 760]
const depot: Point = { x: 92, y: 130 }
const horizontalStreetNames = [
  { y: 130, name: 'Avenida Juárez' },
  { y: 340, name: 'Calle Hidalgo' },
  { y: 550, name: 'Calle Morelos' },
  { y: 760, name: 'Calle Zaragoza' },
]
const verticalStreetNames = [
  { x: 160, name: 'Calle Allende' },
  { x: 700, name: 'Calle Independencia' },
]
const storeSpots: StoreSpot[] = [
  { stop: { x: 160, y: 130 }, marker: { x: 248, y: 216 }, labelY: -30 },
  { stop: { x: 430, y: 130 }, marker: { x: 516, y: 216 }, labelY: -30 },
  { stop: { x: 700, y: 130 }, marker: { x: 786, y: 216 }, labelY: -30 },
  { stop: { x: 970, y: 130 }, marker: { x: 1056, y: 216 }, labelY: -30 },
  { stop: { x: 1240, y: 130 }, marker: { x: 1326, y: 216 }, labelY: -30 },
  { stop: { x: 160, y: 340 }, marker: { x: 248, y: 426 }, labelY: -30 },
  { stop: { x: 430, y: 340 }, marker: { x: 516, y: 426 }, labelY: -30 },
  { stop: { x: 700, y: 340 }, marker: { x: 786, y: 426 }, labelY: -30 },
  { stop: { x: 970, y: 340 }, marker: { x: 1056, y: 426 }, labelY: -30 },
  { stop: { x: 1240, y: 340 }, marker: { x: 1326, y: 426 }, labelY: -30 },
  { stop: { x: 430, y: 550 }, marker: { x: 516, y: 636 }, labelY: -30 },
  { stop: { x: 970, y: 550 }, marker: { x: 1056, y: 636 }, labelY: -30 },
]
const blockCells = verticalRoads.slice(0, -1).flatMap((x, col) =>
  horizontalRoads.slice(0, -1).map((y, row) => ({
    id: `${col}-${row}`,
    x: x + roadSize / 2,
    y: y + roadSize / 2,
    width: verticalRoads[col + 1] - x - roadSize,
    height: horizontalRoads[row + 1] - y - roadSize,
  })),
)
const travelDuration = 1800
const labels = ['Pendiente', 'En camino', 'En sitio', 'Completada', 'No completada', 'Cancelada']
const button = 'rounded-lg bg-cyan-300 px-3 py-2 text-xs font-semibold text-slate-950 hover:bg-cyan-200 disabled:cursor-not-allowed disabled:opacity-40'
const secondary = 'rounded-lg border border-white/10 px-3 py-2 text-xs text-slate-200 hover:bg-white/5 disabled:cursor-not-allowed disabled:opacity-40'

function errorMessage(error: unknown) {
  return error instanceof ApiError ? error.message : 'Ocurrió un error inesperado. Inténtalo nuevamente.'
}

function isScenario(value: unknown): value is Scenario {
  if (!value || typeof value !== 'object') return false
  const candidate = value as Record<string, unknown>
  return [candidate.drivers, candidate.vehicles, candidate.stores].every((items) => Array.isArray(items) && items.every((id: unknown) => Number.isInteger(id) && typeof id === 'number' && id > 0) && new Set(items).size === items.length)
    && Array.isArray(candidate.drivers) && candidate.drivers.length === 3
    && Array.isArray(candidate.vehicles) && candidate.vehicles.length === 3
    && Array.isArray(candidate.stores) && candidate.stores.length === 12
}

function getScenario(data: Catalogs): Scenario | null {
  const saved = localStorage.getItem(scenarioKey)
  if (saved) {
    const parsed: unknown = JSON.parse(saved)
    if (!isScenario(parsed)) throw new Error('La configuración local del escenario no es válida.')
    return parsed
  }
  const ids = <T extends { id: number }>(items: T[], count: number) => items.map((item) => item.id).sort((a, b) => a - b).slice(0, count)
  const scenario = { drivers: ids(data.conductores, 3), vehicles: ids(data.vehiculos, 3), stores: ids(data.tiendas, 12) }
  if (!isScenario(scenario)) return null
  localStorage.setItem(scenarioKey, JSON.stringify(scenario))
  return scenario
}

const nodeKey = (point: Point) => `${point.x},${point.y}`
const roadNodes: Point[] = [depot, ...verticalRoads.flatMap((x) => horizontalRoads.map((y) => ({ x, y })))]
const roadNodeIndex = new Map(roadNodes.map((point, index) => [nodeKey(point), index]))
const roadGraph: { to: number; weight: number }[][] = roadNodes.map(() => [])

function connectNodes(a: Point, b: Point) {
  const from = roadNodeIndex.get(nodeKey(a))
  const to = roadNodeIndex.get(nodeKey(b))
  if (from === undefined || to === undefined) return
  const weight = Math.abs(a.x - b.x) + Math.abs(a.y - b.y)
  roadGraph[from].push({ to, weight }); roadGraph[to].push({ to: from, weight })
}
verticalRoads.forEach((x) => horizontalRoads.slice(1).forEach((y, index) => connectNodes({ x, y: horizontalRoads[index] }, { x, y })))
horizontalRoads.forEach((y) => verticalRoads.slice(1).forEach((x, index) => connectNodes({ x: verticalRoads[index], y }, { x, y })))
connectNodes(depot, { x: verticalRoads[0], y: depot.y })

const shortestRouteCache = new Map<string, { points: Point[]; distance: number }>()

function shortestRoute(from: Point, to: Point) {
  const key = `${nodeKey(from)}>${nodeKey(to)}`
  const cached = shortestRouteCache.get(key)
  if (cached) return cached
  const start = roadNodeIndex.get(nodeKey(from))
  const end = roadNodeIndex.get(nodeKey(to))
  if (start === undefined || end === undefined) return null
  const distance = roadNodes.map(() => Infinity)
  const previous = roadNodes.map(() => -1)
  const pending = new Set(roadNodes.keys())
  distance[start] = 0
  while (pending.size > 0) {
    let current = -1
    for (const node of pending) if (current === -1 || distance[node] < distance[current]) current = node
    if (distance[current] === Infinity) break
    pending.delete(current)
    if (current === end) break
    for (const edge of roadGraph[current]) {
      if (distance[current] + edge.weight < distance[edge.to]) { distance[edge.to] = distance[current] + edge.weight; previous[edge.to] = current }
    }
  }
  if (distance[end] === Infinity) return null
  const points: Point[] = []
  for (let node = end; node !== -1; node = previous[node]) points.unshift(roadNodes[node])
  const route = { points, distance: distance[end] }
  shortestRouteCache.set(key, route)
  return route
}

function buildRoutePath(stopPoints: Point[]) {
  let current = depot
  const segments = [`M ${depot.x} ${depot.y}`]
  for (const point of stopPoints) {
    const route = shortestRoute(current, point)
    if (route) segments.push(...route.points.slice(1).map((step) => `L ${step.x} ${step.y}`))
    current = point
  }
  return segments.join(' ')
}

function buildMotionPath(from: Point, to: Point) {
  const route = shortestRoute(from, to)
  if (!route) return null
  return `M 0 0 ${route.points.slice(1).map((step) => `L ${step.x - from.x} ${step.y - from.y}`).join(' ')}`
}

// Orden de visita mínimo desde la salida, sin regresar; exacto para las 12 tiendas del plano.
function optimizeStopOrder(ids: number[], pointByStore: Map<number, Point>) {
  const count = ids.length
  if (count < 2) return ids
  const points = ids.map((id) => pointByStore.get(id))
  if (points.some((point) => !point) || count > 12) return ids
  const stops = points as Point[]
  const cost = (a: Point, b: Point) => shortestRoute(a, b)?.distance ?? Infinity
  const between = stops.map((a) => stops.map((b) => cost(a, b)))
  const full = (1 << count) - 1
  const best = new Float64Array((full + 1) * count).fill(Infinity)
  const parent = new Int8Array((full + 1) * count).fill(-1)
  stops.forEach((stop, index) => { best[(1 << index) * count + index] = cost(depot, stop) })
  for (let mask = 1; mask <= full; mask++) {
    for (let last = 0; last < count; last++) {
      const value = best[mask * count + last]
      if (!(mask & (1 << last)) || value === Infinity) continue
      for (let next = 0; next < count; next++) {
        if (mask & (1 << next)) continue
        const target = (mask | (1 << next)) * count + next
        if (value + between[last][next] < best[target]) { best[target] = value + between[last][next]; parent[target] = last }
      }
    }
  }
  let last = 0
  for (let index = 1; index < count; index++) if (best[full * count + index] < best[full * count + last]) last = index
  const order: number[] = []
  for (let mask = full; last !== -1;) {
    order.unshift(ids[last])
    const next = parent[mask * count + last]
    mask &= ~(1 << last)
    last = next
  }
  return order
}

export function SimulacionPage() {
  const [catalogs, setCatalogs] = useState<Catalogs | null>(null)
  const [scenario, setScenario] = useState<Scenario | null>(null)
  const [selectedDriverId, setSelectedDriverId] = useState<number | null>(null)
  const [drafts, setDrafts] = useState<Record<number, number[]>>({})
  const [manualOrder, setManualOrder] = useState<Record<number, boolean>>({})
  const [preparingNext, setPreparingNext] = useState(false)
  const draftStops = selectedDriverId === null ? [] : drafts[selectedDriverId] ?? []
  const [busy, setBusy] = useState(false)
  const busyRef = useRef(false)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [partialError, setPartialError] = useState<string | null>(null)
  const [traveling, setTraveling] = useState<number | null>(null)
  const [arrived, setArrived] = useState<number | null>(null)
  const [noCompleteVisit, setNoCompleteVisit] = useState<VisitaAsignacionDto | null>(null)
  const [toast, setToast] = useState<ToastMessage | null>(null)
  const finishTravelRef = useRef<(id: number) => void>(() => {})
  const motionRef = useRef<SVGAnimateMotionElement | null>(null)

  async function fetchCatalogs(signal?: AbortSignal): Promise<Catalogs> {
    const [conductores, vehiculos, tiendas, asignaciones] = await Promise.all([
      conductoresService.listar(signal), vehiculosService.listar(signal), tiendasService.listar(signal), asignacionesService.listar({ signal }),
    ])
    const activeDetails = await Promise.all(asignaciones.filter(isActive).map((item) => asignacionesService.obtenerPorId(item.id, signal)))
    const latest = new Map(activeDetails.map((item) => [item.asignacion.id, item.asignacion]))
    return { conductores, vehiculos, tiendas, asignaciones: asignaciones.map((item) => latest.get(item.id) ?? item), activeDetails }
  }

  useEffect(() => {
    const controller = new AbortController()
    void fetchCatalogs(controller.signal).then((data) => {
      if (controller.signal.aborted) return
      setScenario(getScenario(data))
      setCatalogs(data)
      setError(null)
    }).catch((failure: unknown) => {
      if (!controller.signal.aborted) setError(errorMessage(failure))
    }).finally(() => { if (!controller.signal.aborted) setLoading(false) })
    return () => controller.abort()
  }, [])

  const activeAssignment = catalogs?.asignaciones.find((item) => item.conductorId === selectedDriverId && isActive(item)) ?? null
  const currentDetail = catalogs?.activeDetails.find((item) => item.asignacion.id === activeAssignment?.id) ?? null
  const reservations = reservedStores(catalogs?.activeDetails ?? [])
  const conflictingDraft = draftStops.filter((id) => (reservations.get(id) ?? []).some((item) => item.conductorId !== selectedDriverId))

  useEffect(() => {
    if (!toast) return
    const timer = window.setTimeout(() => setToast(null), 5000)
    return () => window.clearTimeout(timer)
  }, [toast])
  useEffect(() => {
    if (traveling === null) return
    motionRef.current?.beginElement()
    const timer = window.setTimeout(() => finishTravelRef.current(traveling), travelDuration)
    return () => window.clearTimeout(timer)
  }, [traveling])

  const drivers = scenario?.drivers.map((id) => catalogs?.conductores.find((item) => item.id === id) ?? null) ?? []
  const driverIndex = scenario?.drivers.indexOf(selectedDriverId ?? -1) ?? -1
  const driver = driverIndex >= 0 ? drivers[driverIndex] : null
  const vehicle = driverIndex >= 0 ? catalogs?.vehiculos.find((item) => item.id === scenario?.vehicles[driverIndex]) ?? null : null
  const stores = scenario?.stores.map((id, index) => {
    const spot = storeSpots[index] ?? storeSpots[storeSpots.length - 1]
    return { id, store: catalogs?.tiendas.find((item) => item.id === id) ?? null, marker: spot.marker, stop: spot.stop, labelY: spot.labelY }
  }) ?? []
  const pointByStore = new Map(stores.map((item) => [item.id, item.stop]))
  const unavailableDraft = draftStops.filter((id) => !stores.find((item) => item.id === id)?.store?.activa)
  const visits = useMemo(() => (currentDetail?.visitas ?? []).slice().sort((a, b) => a.orden - b.orden), [currentDetail])
  const currentVisit = visits.find((visit) => visit.estado < 3) ?? null
  const allFinished = visits.length > 0 && visits.every((visit) => visit.estado >= 3)
  const completed = visits.filter((visit) => visit.estado === 3).length
  const resolved = visits.filter((visit) => visit.estado >= 3).length
  const showingDraft = !activeAssignment || preparingNext
  const routeStoreIds = showingDraft ? draftStops : visits.map((visit) => visit.tiendaId)
  const missingStops = routeStoreIds.some((id) => !pointByStore.has(id))
  const vehicleAssignment = vehicle ? catalogs?.asignaciones.find((item) => item.vehiculoId === vehicle.id && isActive(item)) : undefined
  const canEditDraft = showingDraft && !!driver && !busy && !loading && !error && traveling === null
  const canCreate = canEditDraft && !!driver?.activo && !!vehicle?.activo && !activeAssignment && !vehicleAssignment && !partialError
  const path = buildRoutePath(routeStoreIds.flatMap((id) => pointByStore.get(id) ?? []))
  const visitIndex = currentVisit ? visits.findIndex((visit) => visit.id === currentVisit.id) : visits.length
  const previous = visitIndex > 0 ? pointByStore.get(visits[visitIndex - 1].tiendaId) ?? depot : depot
  const destination = currentVisit ? pointByStore.get(currentVisit.tiendaId) : undefined
  const position = currentVisit && destination && (currentVisit.estado === 2 || arrived === currentVisit.id) ? destination : previous
  const motion = traveling !== null && destination ? buildMotionPath(previous, destination) : null
  const canStart = !showingDraft && currentDetail?.asignacion.estado === 0
  const canAdvance = !showingDraft && currentDetail?.asignacion.estado === 1 && !!currentVisit && currentVisit.estado !== 2 && !allFinished
  const needsDeliveryConfirmation = !showingDraft && currentDetail?.asignacion.estado === 1 && currentVisit?.estado === 2
  const canFinishAssignment = !showingDraft && currentDetail?.asignacion.estado === 1 && allFinished

  function lock() {
    if (busyRef.current) return false
    busyRef.current = true
    setBusy(true)
    return true
  }
  function unlock() { busyRef.current = false; setBusy(false) }

  async function refresh() {
    if (!lock()) return
    try {
      const data = await fetchCatalogs()
      const nextScenario = getScenario(data)
      setCatalogs(data); setScenario(nextScenario); setError(null)
    } catch (failure) { setError(errorMessage(failure)) }
    finally { unlock(); setLoading(false) }
  }

  async function reloadAssignment() {
    const data = await fetchCatalogs()
    setCatalogs(data); setError(null)
  }

  async function createRoute() {
    if (!canCreate || !driver || !vehicle || draftStops.length === 0 || conflictingDraft.length > 0 || unavailableDraft.length > 0 || !lock()) return
    let stage = 'comprobar la disponibilidad'
    let routeId: number | null = null
    try {
      const fresh = await fetchCatalogs()
      setCatalogs(fresh)
      const occupied = reservedStores(fresh.activeDetails)
      const conflicts = draftStops.filter((id) => occupied.has(id))
      if (conflicts.length > 0) {
        const names = conflicts.map((id) => fresh.tiendas.find((item) => item.id === id)?.nombre ?? `Tienda #${id}`)
        throw new Error(`Tiendas reservadas: ${names.join(', ')}. Retíralas de la selección.`)
      }
      if (!fresh.conductores.some((item) => item.id === driver.id && item.activo) || !fresh.vehiculos.some((item) => item.id === vehicle.id && item.activo) || draftStops.some((id) => !fresh.tiendas.some((item) => item.id === id && item.activa)) || fresh.asignaciones.some((item) => (item.conductorId === driver.id || item.vehiculoId === vehicle.id) && isActive(item))) {
        throw new Error('Los catálogos o la disponibilidad cambiaron. Actualiza y revisa la selección.')
      }
      stage = 'crear la ruta'
      const route = await rutasService.crear({ nombre: `Simulación ${driver.nombre} ${driver.apellidos} ${new Date().toISOString()}`.slice(0, 150) })
      routeId = route.id
      stage = 'crear la versión'
      const version = await rutasService.crearVersion(route.id, { numeroVersion: 1 })
      stage = 'agregar las paradas'
      for (const [index, tiendaId] of draftStops.entries()) await rutasService.agregarParada(route.id, version.id, { tiendaId, orden: index + 1 })
      stage = 'crear la asignación'
      const result = await asignacionesService.crear({ versionRutaId: version.id, conductorId: driver.id, vehiculoId: vehicle.id })
      setCatalogs((current) => current ? { ...current, asignaciones: [...current.asignaciones, result.asignacion], activeDetails: [...current.activeDetails, result] } : current)
      setDrafts((current) => ({ ...current, [driver.id]: [] })); setManualOrder((current) => ({ ...current, [driver.id]: false })); setPartialError(null)
      setToast({ title: 'Recorrido asignado', message: 'La asignación fue creada correctamente.', tone: 'success' })
    } catch (failure) {
      const message = failure instanceof Error ? failure.message : errorMessage(failure)
      const outcome = routeId ? `La ruta #${routeId} puede haber quedado parcialmente preparada.` : stage === 'crear la ruta' ? 'Si la respuesta se perdió, podría haberse creado una ruta.' : 'No se intentó crear una ruta.'
      setPartialError(`No se confirmó ${stage}. ${message} ${outcome} Actualiza y verifica en el servidor antes de volver a intentar; no se creó automáticamente otra ruta.`)
      try { setCatalogs(await fetchCatalogs()) } catch { setError('No se pudo verificar el estado en la API. Actualiza antes de continuar.') }
    } finally { unlock() }
  }

  async function assignmentAction(action: 'iniciar' | 'completar') {
    if (!currentDetail || !lock()) return
    const id = currentDetail.asignacion.id
    try {
      if (action === 'iniciar') await asignacionesService.iniciar(id)
      else await asignacionesService.completar(id)
      await reloadAssignment()
      setToast({ title: action === 'iniciar' ? 'Recorrido iniciado' : 'Recorrido finalizado', message: 'La asignación se actualizó.', tone: 'success' })
    } catch (failure) { setError(`No se pudo confirmar la operación: ${errorMessage(failure)}. Actualiza para consultar el estado.`) }
    finally { unlock() }
  }

  async function resolveVisit(visit: VisitaAsignacionDto, comment?: string) {
    if (!currentDetail || error || !lock()) return false
    try {
      if (comment === undefined) await visitasService.completar(currentDetail.asignacion.id, visit.id)
      else await visitasService.marcarNoCompletada(currentDetail.asignacion.id, visit.id, { comentario: comment })
      await reloadAssignment()
      setToast({ title: comment === undefined ? 'Entrega confirmada' : 'Visita no completada', message: visit.nombreTiendaSnapshot, tone: 'success' })
      return true
    } catch (failure) { setError(`No se pudo confirmar la visita: ${errorMessage(failure)}. Actualiza para consultar el estado.`); return false }
    finally { unlock() }
  }

  async function registerArrival(visit: VisitaAsignacionDto) {
    if (!currentDetail || !lock()) return
    try {
      await visitasService.registrarLlegada(currentDetail.asignacion.id, visit.id)
      await reloadAssignment()
      setArrived(null)
      setToast({ title: 'Llegada registrada', message: `Confirma la entrega en ${visit.nombreTiendaSnapshot}.`, tone: 'success' })
    } catch (failure) { setError(`No se pudo confirmar la llegada: ${errorMessage(failure)}. Actualiza para consultar el estado.`) }
    finally { unlock() }
  }

  async function advance() {
    if (!currentDetail || currentDetail.asignacion.estado !== 1 || !currentVisit || currentVisit.estado === 2 || missingStops || traveling !== null || error || !lock()) return
    if (arrived === currentVisit.id) { unlock(); await registerArrival(currentVisit); return }
    try {
      if (currentVisit.estado === 0) await visitasService.iniciarTraslado(currentDetail.asignacion.id, currentVisit.id)
      setTraveling(currentVisit.id)
    } catch (failure) { setError(`No se pudo iniciar el traslado: ${errorMessage(failure)}. Actualiza para consultar el estado.`) }
    finally { unlock() }
  }

  useEffect(() => {
    finishTravelRef.current = (id) => {
      if (!currentVisit || currentVisit.id !== id || traveling !== id) return
      setTraveling(null); setArrived(id)
      void registerArrival(currentVisit)
    }
  })

  function selectDriver(id: number) {
    if (busy || traveling !== null || id === selectedDriverId) return
    setSelectedDriverId(id); setPreparingNext(false); setArrived(null); setNoCompleteVisit(null)
  }
  function toggleStop(id: number) {
    if (selectedDriverId === null) return
    const selected = draftStops.includes(id)
    const store = stores.find((item) => item.id === id)?.store
    const owners = (reservations.get(id) ?? []).filter((item) => item.conductorId !== selectedDriverId)
    const reason = !showingDraft ? 'Abre «Preparar próximo recorrido» para editar un borrador sin cambiar la asignación actual.'
      : !canEditDraft ? 'No se puede editar el borrador mientras hay una operación, un traslado o un error de carga. Actualiza los datos si es necesario.'
      : !selected && !store ? 'La tienda ya no está disponible en el catálogo.'
      : !selected && !store?.activa ? 'La tienda está inactiva.'
      : !selected && owners.length > 0 ? `La tienda está reservada por ${owners.map((item) => `${item.nombreConductor} ${item.apellidosConductor}`).join(', ')}.`
      : null
    if (reason) {
      setToast({ title: 'No se puede seleccionar la tienda', message: reason, tone: 'error' })
      return
    }
    const stops = drafts[selectedDriverId] ?? []
    const changed = selected ? stops.filter((item) => item !== id) : [...stops, id]
    const manual = manualOrder[selectedDriverId] === true && changed.length > 0
    setDrafts((current) => ({ ...current, [selectedDriverId]: manual ? changed : optimizeStopOrder(changed, pointByStore) }))
    if (changed.length === 0) setManualOrder((current) => ({ ...current, [selectedDriverId]: false }))
  }
  function moveStop(index: number, direction: number) {
    if (selectedDriverId === null || !canEditDraft) return
    setDrafts((current) => {
      const stops = current[selectedDriverId] ?? []
      const target = index + direction
      if (target < 0 || target >= stops.length) return current
      const next = [...stops]; [next[index], next[target]] = [next[target], next[index]]
      return { ...current, [selectedDriverId]: next }
    })
    setManualOrder((current) => ({ ...current, [selectedDriverId]: true }))
  }

  return (
    <div className="flex h-full min-h-0 flex-col gap-3 overflow-y-auto lg:overflow-hidden">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div><h1 className="text-xl font-semibold text-white">Simulación de reparto</h1><p className="mt-1 text-xs text-slate-400">Plano esquemático · sin GPS ni mapas externos</p></div>
        <button className={secondary} disabled={loading || busy || traveling !== null} onClick={() => void refresh()} type="button"><RefreshCw className="mr-2 inline" size={14} />Actualizar datos</button>
      </div>
      {loading && <p className="text-sm text-slate-400" role="status">Cargando catálogos…</p>}
      {error && <p className="rounded-xl border border-rose-400/20 bg-rose-400/5 p-3 text-xs text-rose-200" role="alert"><CircleAlert className="mr-2 inline" size={14} />{error}</p>}
      {partialError && <div className="rounded-xl border border-amber-400/20 bg-amber-400/5 p-3 text-xs text-amber-100" role="alert"><p>{partialError}</p><button className={`${secondary} mt-2`} disabled={busy || !!error} onClick={() => setPartialError(null)} type="button">Ya verifiqué el estado; permitir otro intento</button></div>}
      {!loading && catalogs && !scenario && <p className="rounded-xl border border-amber-400/20 p-3 text-xs text-amber-100">Se necesitan al menos 3 conductores, 3 vehículos y 12 tiendas en la API para configurar el escenario. No se crean datos automáticamente.</p>}
      {scenario && catalogs && <div className="grid min-h-0 flex-1 items-stretch gap-4 lg:grid-cols-[minmax(0,1fr)_minmax(340px,420px)]">
        <section className="flex min-h-0 flex-col rounded-2xl border border-white/10 bg-[#0d1a2a] p-4">
          <div className="mb-3 flex flex-wrap items-center justify-between gap-2"><h2 className="text-sm font-semibold text-white">Plano de la colonia</h2><p className="text-xs text-slate-400">Blanco: disponible · amarillo: seleccionada/pendiente · rojo: reservada por otro · cian: visita actual · verde: entregada · gris: no completada</p></div>
          <div className="min-h-[320px] flex-1 overflow-hidden rounded-xl border border-white/5 bg-[#091523] lg:min-h-0">
          <svg aria-label="Plano esquemático de colonia, tiendas y recorrido" className="block h-full w-full" role="group" viewBox={`0 0 ${mapSize.width} ${mapSize.height}`}>
            <rect fill="#091523" height={mapSize.height} width={mapSize.width} />
            {blockCells.map((block, index) => <g key={block.id}>
              <rect fill={index % 2 === 0 ? '#132438' : '#102134'} height={block.height} rx={8} width={block.width} x={block.x} y={block.y} />
              {[[0.12, 0.14], [0.58, 0.14], [0.18, 0.58], [0.6, 0.58]].map(([xFactor, yFactor], houseIndex) => {
                const x = block.x + block.width * xFactor
                const y = block.y + block.height * yFactor
                return <g key={`${block.id}-${houseIndex}`}>
                  <rect fill="#1f334a" height="30" rx="4" stroke="#314964" width="46" x={x} y={y} />
                  <rect fill="#9ec4d8" height="6" opacity="0.75" width="7" x={x + 8} y={y + 9} />
                  <rect fill="#9ec4d8" height="6" opacity="0.75" width="7" x={x + 19} y={y + 9} />
                  <rect fill="#9ec4d8" height="6" opacity="0.75" width="7" x={x + 30} y={y + 9} />
                </g>
              })}
              <rect fill="#3a5675" height="42" opacity="0.65" rx="6" stroke="#5d7ca0" width="58" x={block.x + block.width * 0.39} y={block.y + block.height * 0.32} />
            </g>)}
            <g stroke="#24364a" strokeLinecap="round" strokeWidth={roadSize}>
              {horizontalRoads.map((y) => <path d={`M 0 ${y} H ${mapSize.width}`} key={`h-road-${y}`} />)}
              {verticalRoads.map((x) => <path d={`M ${x} 0 V ${mapSize.height}`} key={`v-road-${x}`} />)}
            </g>
            <g stroke="#627791" strokeDasharray="14 14" strokeWidth="2">
              {horizontalRoads.map((y) => <path d={`M 0 ${y} H ${mapSize.width}`} key={`h-lane-${y}`} />)}
              {verticalRoads.map((x) => <path d={`M ${x} 0 V ${mapSize.height}`} key={`v-lane-${x}`} />)}
            </g>
            {horizontalStreetNames.map((street) => <text fill="#d5e7f2" fontSize="16" fontWeight="600" key={street.name} x="24" y={street.y - 20}>{street.name}</text>)}
            {verticalStreetNames.map((street) => <text fill="#d5e7f2" fontSize="15" fontWeight="600" key={street.name} transform={`translate(${street.x - 20} 960) rotate(-90)`}>{street.name}</text>)}
            {routeStoreIds.length > 0 && !missingStops && <path d={path} fill="none" stroke="#22d3ee" strokeLinecap="round" strokeLinejoin="round" strokeWidth="5" />}
            <g>
              <circle cx={depot.x} cy={depot.y} fill="#67e8f9" r="11" stroke="#062433" strokeWidth="3" />
              <text fill="#a8d7f0" fontSize="12" textAnchor="middle" x={depot.x} y={depot.y - 20}>Salida</text>
            </g>
            {stores.map(({ id, store, marker, stop, labelY }, index) => {
              const visit = showingDraft ? undefined : visits.find((item) => item.tiendaId === id)
              const order = showingDraft ? draftStops.indexOf(id) + 1 : visit?.orden
              const otherReservations = (reservations.get(id) ?? []).filter((item) => item.conductorId !== selectedDriverId)
              const owners = otherReservations.map((item) => `${item.nombreConductor} ${item.apellidosConductor}`).join(', ')
              const ownReservation = (reservations.get(id) ?? []).some((item) => item.conductorId === selectedDriverId)
              const selectable = canEditDraft && (draftStops.includes(id) || (!!store?.activa && otherReservations.length === 0))
              const status = owners ? `Reservada: ${owners}` : visit ? labels[visit.estado] : ownReservation ? 'Reservada en el recorrido actual' : order ? 'Seleccionada' : store?.activa ? 'Disponible' : 'Inactiva o no disponible'
              const color = owners ? '#fb7185' : visit?.estado === 3 ? '#34d399' : visit && visit.id === currentVisit?.id ? '#67e8f9' : visit && visit.estado >= 4 ? '#64748b' : order ? '#fbbf24' : '#cbd5e1'
              return <g aria-disabled={!selectable} aria-label={`${store?.nombre ?? `Tienda ${index + 1} no disponible`}, ${status}${order ? `, parada ${order}` : ''}`} key={id} onClick={() => toggleStop(id)} onKeyDown={(event) => { if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); toggleStop(id) } }} role="button" tabIndex={selectedDriverId !== null ? 0 : -1} style={{ cursor: selectable ? 'pointer' : 'not-allowed' }}>
                <path d={`M ${stop.x} ${stop.y} L ${marker.x} ${marker.y}`} stroke={owners ? '#fda4af' : '#93a5b8'} strokeDasharray="4 5" strokeWidth="2" />
                <circle cx={stop.x} cy={stop.y} fill="#22d3ee" r="5" stroke="#062433" strokeWidth="2" />
                <rect fill="#0e2032" height="54" rx="8" stroke="#36506b" width="62" x={marker.x - 31} y={marker.y - 27} />
                <circle cx={marker.x} cy={marker.y} fill={color} r="18" />
                <text dominantBaseline="central" fill="#07111f" fontSize="12" fontWeight="700" textAnchor="middle" x={marker.x} y={marker.y}>{order || index + 1}</text>
                <text fill="#e2e8f0" fontSize="11" textAnchor="middle" x={marker.x} y={marker.y + labelY}>{store?.nombre ?? 'No disponible'}</text>
                {owners && <text fill="#fda4af" fontSize="10" textAnchor="middle" x={marker.x} y={marker.y + 38}>Reservada: {owners}</text>}
                <title>{store?.nombre ?? 'Tienda no disponible'} · {status}</title>
              </g>
            })}
            {selectedDriverId !== null && !showingDraft && <g transform={`translate(${position.x - 12} ${position.y - 10})`}>
              {motion && <animateMotion begin="indefinite" dur={`${travelDuration}ms`} fill="freeze" path={motion} ref={motionRef} />}
              <title>Vehículo del conductor seleccionado</title><path d="M2 4h15v12H2z" fill="#f8fafc" stroke="#07111f" /><path d="M17 8h5l3 4v4h-8z" fill="#67e8f9" stroke="#07111f" /><circle cx="7" cy="17" fill="#07111f" r="3" stroke="#cbd5e1" /><circle cx="20" cy="17" fill="#07111f" r="3" stroke="#cbd5e1" />
            </g>}
          </svg>
          </div>
          {missingStops && <p className="mt-3 text-xs text-amber-200">Este recorrido incluye tiendas fuera del escenario fijo. No puede animarse en este plano.</p>}
          {activeAssignment && !currentDetail && !error && <p className="mt-3 text-xs text-slate-400">Cargando recorrido seleccionado…</p>}
        </section>
        <aside className="flex min-h-0 flex-col gap-4 lg:h-full">
          <section className="rounded-2xl border border-white/10 bg-[#0d1a2a] p-4"><h2 className="text-sm font-semibold text-white">Conductores</h2><p className="mt-1 text-xs text-slate-400">Selecciona un conductor para ver su recorrido.</p>
            <div className="mt-3 space-y-2">{scenario.drivers.map((id, index) => {
              const item = drivers[index]; const assignedVehicle = catalogs.vehiculos.find((entry) => entry.id === scenario.vehicles[index]); const active = catalogs.asignaciones.find((entry) => entry.conductorId === id && (entry.estado === 0 || entry.estado === 1)); const occupied = catalogs.asignaciones.some((entry) => entry.vehiculoId === assignedVehicle?.id && (entry.estado === 0 || entry.estado === 1));
              return <button className={`w-full rounded-xl border p-3 text-left disabled:opacity-50 ${selectedDriverId === id ? 'border-cyan-300/50 bg-cyan-300/10' : 'border-white/10 bg-[#091523]'}`} disabled={busy || traveling !== null || !item} key={id} onClick={() => selectDriver(id)} type="button"><span className="block text-xs font-semibold text-white">{item ? `${item.nombre} ${item.apellidos}` : `Conductor #${id} no disponible`}</span><span className="mt-1 block text-[11px] text-slate-400">{assignedVehicle ? `${assignedVehicle.marca} ${assignedVehicle.modelo} · ${assignedVehicle.placas}` : 'Vehículo no disponible'} · {active ? 'Con recorrido activo' : item?.activo && assignedVehicle?.activo && !occupied ? 'Disponible' : 'No disponible'}</span></button>
            })}</div>
            <p className="mt-3 text-[10px] leading-relaxed text-slate-500">Parejas visuales locales; no son una relación guardada en la API.</p>
          </section>
          {selectedDriverId !== null && <section className="flex min-h-0 flex-1 flex-col rounded-2xl border border-white/10 bg-[#0d1a2a]">
            <div className="min-h-0 flex-1 space-y-3 overflow-y-auto p-4">
              <h2 className="text-sm font-semibold text-white">{showingDraft ? 'Borrador del próximo recorrido' : 'Recorrido asignado'}</h2>
              {activeAssignment && <div className="rounded-lg border border-amber-400/20 bg-amber-400/5 p-3 text-xs text-amber-100"><p>Asignación #{activeAssignment.id}: {activeAssignment.estado === 0 ? 'pendiente' : 'en curso'}. Sus paradas no se modificarán.</p><p className="mt-1">Puedes preparar otro recorrido, pero solo podrás asignarlo cuando este termine o se cancele.</p><button className={`${secondary} mt-2`} disabled={busy || traveling !== null} onClick={() => setPreparingNext(!preparingNext)} type="button">{showingDraft ? 'Ver recorrido actual' : 'Preparar próximo recorrido'}</button></div>}
              {activeAssignment && vehicle && activeAssignment.vehiculoId !== vehicle.id && <p className="text-xs text-amber-200">Esta asignación existente usa otro vehículo: {activeAssignment.marcaVehiculo} {activeAssignment.modeloVehiculo} · {activeAssignment.placasVehiculo}.</p>}
              {showingDraft && <><p className="text-xs text-slate-400">Selecciona tiendas en el plano: el orden se optimiza solo por las calles, sin regresar a la salida. Puedes reordenarlas con las flechas; al reordenar pasa a modo manual: las tiendas nuevas se agregan al final, quitar una no altera el resto y el trazado se recalcula respetando ese orden. El borrador es local y no reserva ni modifica tiendas en la API.</p><p className="text-xs font-semibold text-cyan-200">Tiendas seleccionadas: {draftStops.length}</p>{activeAssignment && <p className="text-xs text-slate-400">Puedes incluir tiendas del recorrido actual: solo se asignarán después de quedar libres.</p>}{!driver?.activo && <p className="text-xs text-amber-200">No se puede asignar: el conductor no está activo o no está disponible.</p>}{!vehicle && <p className="text-xs text-amber-200">No se puede asignar: el vehículo del escenario no está disponible.</p>}{vehicle && !vehicle.activo && <p className="text-xs text-amber-200">No se puede asignar: el vehículo está inactivo.</p>}{vehicleAssignment && vehicleAssignment.id !== activeAssignment?.id && <p className="text-xs text-amber-200">No se puede asignar: el vehículo está ocupado por {vehicleAssignment.nombreConductor} {vehicleAssignment.apellidosConductor} en la asignación #{vehicleAssignment.id}.</p>}{partialError && <p className="text-xs text-amber-200">Verifica el intento anterior antes de asignar otro recorrido.</p>}{conflictingDraft.length > 0 && <p className="text-xs text-rose-300" role="alert">Hay tiendas seleccionadas que ahora están reservadas por otro conductor. Retíralas antes de asignar.</p>}</>}
              <ol className="space-y-2">{(showingDraft ? draftStops.map((id) => ({ id, name: stores.find((item) => item.id === id)?.store?.nombre ?? 'Tienda no disponible', status: '' })) : visits.map((visit) => ({ id: visit.tiendaId, name: visit.nombreTiendaSnapshot, status: labels[visit.estado] }))).map((stop, index) => <li className="flex items-center gap-2 rounded-lg bg-[#091523] p-2 text-xs text-slate-200" key={`${stop.id}-${index}`}><span className="text-cyan-300">{index + 1}.</span><span className="min-w-0 flex-1">{stop.name}{stop.status && <span className="mt-1 block text-[10px] text-slate-400">{stop.status}</span>}</span>{showingDraft && <><button aria-label={`Subir ${stop.name}`} disabled={!canEditDraft || index === 0} onClick={() => moveStop(index, -1)} type="button"><ArrowUp size={15} /></button><button aria-label={`Bajar ${stop.name}`} disabled={!canEditDraft || index === draftStops.length - 1} onClick={() => moveStop(index, 1)} type="button"><ArrowDown size={15} /></button><button aria-label={`Quitar ${stop.name}`} disabled={!canEditDraft} onClick={() => toggleStop(stop.id)} type="button"><Trash2 size={15} /></button></>}</li>)}</ol>
              {showingDraft && unavailableDraft.length > 0 && <p className="text-xs text-rose-300" role="alert">Retira las tiendas inactivas o no disponibles: {unavailableDraft.map((id) => stores.find((item) => item.id === id)?.store?.nombre ?? `Tienda #${id}`).join(', ')}.</p>}
              {activeAssignment && !currentDetail && <p className="text-xs text-slate-400">Espera a que se cargue el recorrido.</p>}
              {!showingDraft && currentDetail && <div className="space-y-2"><p className="text-xs text-slate-300">Resueltas: {resolved}/{visits.length} · Entregas completadas: {completed}/{visits.length}</p><div aria-label={`${resolved} de ${visits.length} visitas resueltas`} aria-valuemax={visits.length} aria-valuemin={0} aria-valuenow={resolved} className="h-2 overflow-hidden rounded-full bg-slate-800" role="progressbar"><div className="h-full bg-cyan-300" style={{ width: `${visits.length ? resolved / visits.length * 100 : 0}%` }} /></div></div>}
            </div>
            <div className="sticky bottom-0 border-t border-white/10 bg-[#0d1a2a] p-4">
              {showingDraft && <button className={`${button} w-full`} disabled={!canCreate || draftStops.length === 0 || conflictingDraft.length > 0 || unavailableDraft.length > 0} onClick={() => void createRoute()} type="button">Crear y asignar recorrido</button>}
              {!showingDraft && canStart && <button className={`${button} w-full`} disabled={busy || !!error || missingStops} onClick={() => void assignmentAction('iniciar')} type="button">Iniciar recorrido</button>}
              {!showingDraft && canAdvance && <button className={`${button} w-full`} disabled={busy || !!error || traveling !== null || currentVisit?.estado === 2 || missingStops} onClick={() => void advance()} type="button">{busy ? <LoaderCircle className="mr-2 inline animate-spin" size={14} /> : null}{traveling !== null ? 'Vehículo en camino…' : arrived === currentVisit?.id ? 'Reintentar llegada' : currentVisit?.estado === 2 ? 'Confirma la entrega para continuar' : 'Avanzar a siguiente tienda'}</button>}
              {!showingDraft && needsDeliveryConfirmation && currentVisit && <div className="space-y-3 rounded-xl border border-amber-300/20 bg-amber-300/5 p-3"><p className="text-xs font-semibold text-white">¿Se completó la entrega?</p><p className="text-xs text-amber-100">{currentVisit.nombreTiendaSnapshot}</p><div className="flex flex-wrap gap-2"><button className={button} disabled={busy || !!error} onClick={() => void resolveVisit(currentVisit)} type="button">Confirmar entrega</button><button className={secondary} disabled={busy || !!error} onClick={() => setNoCompleteVisit(currentVisit)} type="button">Marcar como no completada</button></div></div>}
              {!showingDraft && canFinishAssignment && <button className={`${button} w-full`} disabled={busy || !!error} onClick={() => void assignmentAction('completar')} type="button">Completar asignación</button>}
              {!showingDraft && !canStart && !canAdvance && !needsDeliveryConfirmation && !canFinishAssignment && <p className="text-xs text-slate-400">No hay acciones pendientes en este momento.</p>}
            </div>
          </section>}
        </aside>
      </div>}
      {noCompleteVisit && <VisitaNoCompletadaDialog tienda={noCompleteVisit.nombreTiendaSnapshot} isWorking={busy} onClose={() => { if (!busy) setNoCompleteVisit(null) }} onConfirm={(comment) => { void resolveVisit(noCompleteVisit, comment).then((success) => { if (success) setNoCompleteVisit(null) }) }} />}
      {toast && <Toast {...toast} onDismiss={() => setToast(null)} />}
    </div>
  )
}
