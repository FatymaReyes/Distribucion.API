# API de Seguimiento GPS

## Recepción de ubicación

`POST /api/ubicaciones-gps` requiere JWT Bearer con rol `Conductor`. El identificador de conductor se obtiene exclusivamente del claim `conductor_id`; el cliente no envía ese identificador ni `FechaRecepcionUtc`.

```json
{
  "asignacionId": 42,
  "identificadorPuntoDispositivo": "e9a29c55-9298-4ef0-9e4a-9c4c6a9dcbe7",
  "latitud": 19.432608,
  "longitud": -99.133209,
  "precisionMetros": 7.25,
  "velocidadMetrosPorSegundo": 4.1,
  "fechaCapturaUtc": "2026-11-13T23:55:00Z"
}
```

`velocidadMetrosPorSegundo` es opcional. Se conservan las restricciones de `UbicacionGps`: GUID no vacío; latitud entre -90 y 90 y longitud entre -180 y 180, con hasta seis decimales; precisión entre 0 y 999999.99, con hasta dos decimales; velocidad opcional entre 0 y 99999.999, con hasta tres decimales. `FechaRecepcionUtc` se toma del reloj del servidor.

La asignación debe existir, pertenecer al conductor autenticado y estar EnCurso. La propiedad y el estado se comprueban bajo transacción y bloqueo SQL de la fila de asignación. Un punto repetido para la misma asignación se resuelve de forma idempotente mediante `IX_UbicacionesGps_AsignacionId_IdentificadorPuntoDispositivo`: una nueva ubicación responde `201` y una repetición responde `200` con el punto ya guardado. No se crea una fila duplicada. Ambas respuestas publican el punto aceptado; los consumidores pueden deduplicar usando `identificadorPuntoDispositivo`.

Respuestas de error: `400` para validación, `401/403` para autenticación/autorización, `404` para asignación inexistente o ajena y `409` si no está EnCurso o existe un conflicto de escritura.

## SignalR

Hub autenticado en `/hubs/seguimiento`. Para WebSocket y Server-Sent Events, JWT Bearer acepta `access_token` en query únicamente para esta ruta; se recomienda TLS. El token sigue pasando la validación JWT y de sesión existente.

Métodos de cliente:

- `UnirseAsignacion(asignacionId)`: los administradores pueden unirse a una asignación existente; los conductores únicamente a una asignación cuyo `ConductorId` coincide con su claim `conductor_id`.
- `SalirAsignacion(asignacionId)`: abandona el grupo de esa conexión.

Los grupos usan `asignacion:{id}`. El Hub no expone un método para publicar ubicaciones; la recepción se realiza únicamente por HTTP.

Eventos servidor→cliente:

- `UbicacionActualizada(UbicacionGpsDto)`: se emite al grupo de la asignación después de aceptar la ubicación. Incluye `id`, `asignacionId`, `identificadorPuntoDispositivo`, coordenadas, precisión, velocidad opcional, `fechaCapturaUtc` y `fechaRecepcionUtc`.
- `SeguimientoCerrado(SeguimientoCerradoDto)`: se emite cuando una asignación se completa o cancela; incluye `asignacionId` y el estado numérico (`2` Completada, `3` Cancelada).

El esquema existente ya contiene la tabla, restricciones, clave foránea e índices necesarios; no se agrega ni aplica una migración para esta integración.

## Lectura de asignaciones y visitas

Los endpoints de consulta requieren el rol `Administrador` o `Conductor`. `GET /api/asignaciones` permite al administrador usar los filtros opcionales `conductorId` y `estado`. Para un conductor, la consulta siempre se limita al único claim `conductor_id` validado en el JWT; si envía otro `conductorId`, recibe `403` y no se consulta información ajena. `GET /api/asignaciones/{id}` permite a los administradores cualquier asignación; los conductores solo reciben la propia y obtienen `404` para IDs ajenos o inexistentes.

`GET /api/asignaciones/{asignacionId}/visitas` y `GET /api/asignaciones/{asignacionId}/visitas/{visitaId}` aplican la misma autorización a la asignación antes de consultar visitas. Los IDs ajenos o inexistentes responden `404` para no revelar su existencia; otros roles reciben `403` y las solicitudes sin sesión válida `401`.

La lectura reutiliza `ISeguimientoGpsAccessService` para verificar pertenencia en los endpoints de visitas. `POST /api/ubicaciones-gps` ya exige `Conductor` y el servicio verifica que la asignación pertenezca a ese conductor y esté EnCurso. El Hub también permite únicamente `Administrador` o `Conductor` y comprueba la pertenencia antes de `UnirseAsignacion`. Las reglas de negocio y las transiciones de estado no cambian.
