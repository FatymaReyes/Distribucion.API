# Distribucion · Frontend

Aplicación de simulación de reparto construida con React, TypeScript, Vite, React Router, Tailwind CSS y Lucide. Una pantalla protegida permite preparar y ejecutar recorridos con los servicios reales de `Distribucion.API`; el plano es un dibujo SVG sin GPS ni mapas externos. Requiere una sesión con rol `Administrador`.

## Requisitos

- Node.js LTS
- npm

## Desarrollo local

Desde esta carpeta (`frontend`):

```bash
npm install
npm run dev
npm run build
npm run lint
npm run preview
```

La API tiene un perfil HTTP en `http://localhost:5196`. Vite reenvía `/api` a esa dirección durante el desarrollo. El destino se puede cambiar en `.env.local`:

```env
VITE_API_BASE_URL=/api
VITE_API_PROXY_TARGET=http://localhost:5196
```

Los tokens no deben configurarse como variables `VITE_*`.

Para un frontend desplegado fuera del proxy de desarrollo, define `VITE_API_BASE_URL` con la URL de la API y permite en el backend únicamente el origen exacto del frontend mediante CORS.

## Estructura

- `src/components`: diálogo de visita no completada y notificaciones.
- `src/layouts/SimulationLayout.tsx`: barra superior y cierre de sesión.
- `src/pages/SimulacionPage.tsx`: escenario, preparación y ejecución de recorridos.
- `src/routes`: login y pantalla protegida de React Router.
- `src/services/httpClient.ts`: transporte HTTP y manejo común de errores.
- `src/services/conductoresService.ts`: solicitudes del módulo Conductores.
- `src/services/tiendasService.ts`: solicitudes del módulo Tiendas.
- `src/services/vehiculosService.ts`: solicitudes del módulo Vehículos.
- `src/services/rutasService.ts`: rutas, versiones y paradas.
- `src/services/asignacionesService.ts`: consulta, creación y transiciones de asignaciones.
- `src/services/visitasService.ts`: consulta y transiciones de visitas bajo su asignación.
- `src/auth/AuthProvider.tsx`: restauración y estado de sesión administrativa.
- `src/services/authService.ts`: login, refresh single-flight, validación del rol y logout.
- `src/services/authTokenStorage.ts`: almacenamiento de tokens de sesión, sin credenciales embebidas.
- `src/services/apiConfig.ts`: URL base configurable de la API.
- `src/types`: contratos TypeScript.

## Autenticación administrativa

- `POST /api/auth/login`: recibe el DTO `LoginRequest` (`userName`, máximo 256 caracteres; `password`, máximo 1024) y devuelve `AuthenticationTokensResponse` (`accessToken`, `accessTokenExpiresAtUtc`, `refreshToken`, `refreshTokenExpiresAtUtc`). El backend acepta un correo válido mediante búsqueda de Identity por correo o, en otro caso, conserva la búsqueda por nombre de usuario. Las credenciales incorrectas reciben un mensaje genérico.
- `POST /api/auth/refresh`: recibe `RefreshRequest` (`refreshToken`) y devuelve el mismo `AuthenticationTokensResponse`, rotando los tokens.
- `POST /api/auth/logout`: recibe `LogoutRequest` (`refreshToken`) y responde `204`.

Al iniciar la aplicación, la sesión se comprueba antes de mostrar el panel. El access token se renueva hasta 60 segundos antes de expirar y también después de un `401`; las renovaciones concurrentes comparten una sola petición y cada solicitud HTTP se reintenta como máximo una vez. Si el refresh falla, se eliminan los tokens locales y se vuelve al login. Solo un JWT cuyo claim `role` sea `Administrador` puede entrar; los demás roles no reciben acceso al panel. La autorización del backend sigue siendo la protección efectiva de los recursos. El JWT actual no incluye nombre ni correo, así que el encabezado muestra `sub` (identificador de usuario) como alternativa.

Los tokens se guardan en `sessionStorage` para limitar su persistencia a la pestaña y reutilizar el mecanismo existente. Esto **no** los protege de JavaScript ejecutado en el mismo origen ni de XSS; un refresh token accesible al navegador conserva ese riesgo. El contrato actual no ofrece cookies HttpOnly, por lo que el frontend no inventa cookies ni cambia ese contrato. No se agrega registro público ni creación de cuentas.

## Contrato disponible para rutas

La pantalla de simulación usa los `POST` de ruta, versión y parada descritos aquí. El servicio también conserva las demás operaciones de la API:

- `GET /api/rutas`: lista de `RutaDto` (`id`, `nombre`, `fechaCreacion`, `estado`).
- `POST /api/rutas`: recibe `CrearRutaDto` (`nombre`); responde `201` con `RutaDto`.
- `GET /api/rutas/{id}`: detalle `RutaDetalleDto`, que incluye `versiones`.
- `PUT /api/rutas/{id}`: recibe `ActualizarRutaDto` (`nombre`); responde `204`.
- `PATCH /api/rutas/{id}/activar` y `/desactivar`: responden `204`.
- `POST /api/rutas/{rutaId}/versiones`: recibe `CrearVersionRutaDto` (`numeroVersion`, entero mayor que cero); responde `201`. Un número repetido en la ruta produce `409`.
- `GET /api/rutas/{rutaId}/versiones/{versionRutaId}`: devuelve `VersionRutaDto` con sus `paradas` ordenadas.
- `POST /api/rutas/{rutaId}/versiones/{versionRutaId}/paradas`: recibe `AgregarParadaRutaDto` (`tiendaId`, `orden`, ambos enteros positivos); responde `201`.
- `GET /api/tiendas`: se usa para seleccionar tiendas ya existentes; la UI ofrece únicamente tiendas activas (`TiendaDto.activa`).

`ParadaRutaDto` contiene la captura de tienda (`nombreTiendaSnapshot`, `direccionTiendaSnapshot`, `latitudTiendaSnapshot`, `longitudTiendaSnapshot`), además de `tiendaId` y `orden`. La API no ofrece edición ni eliminación de versiones o paradas. Agregar paradas puede responder `404` o `409`; por ejemplo, si la versión ya tiene asignaciones, la tienda está inactiva o duplicada, o el orden ya está ocupado. El estado de `RutaDto` usa los valores numéricos del enum backend (`0` Activa, `1` Inactiva) con la configuración JSON actual.

## Contrato usado por Asignaciones

- `GET /api/asignaciones`: devuelve `AsignacionDto[]`; admite filtros opcionales `conductorId` y `estado` (enum numérico: `0` Pendiente, `1` EnCurso, `2` Completada, `3` Cancelada).
- `GET /api/asignaciones/{id}`: devuelve `AsignacionDetalleDto` (`asignacion` y `visitas`) o `404`.
- `POST /api/asignaciones`: recibe `CrearAsignacionDto` con `versionRutaId`, `conductorId` y `vehiculoId` positivos; responde `201` con el detalle, `404` si falta una referencia y `409` si no se cumplen las reglas de asignación.
- `PATCH /api/asignaciones/{id}/iniciar` y `/completar`: responden `204`, `404` o `409`.
- `PATCH /api/asignaciones/{id}/cancelar`: recibe cuerpo opcional `CancelarAsignacionDto` (`comentario`, hasta 2000 caracteres) y responde `204`, `400`, `404` o `409`.
- La pantalla consulta `GET /api/conductores`, `GET /api/vehiculos` y `GET /api/tiendas` para los catálogos.

Las visitas se muestran en el orden de parada. La interfaz impide crear recorridos con conductores o vehículos inactivos u ocupados y con tiendas inactivas; el servidor vuelve a validar esas condiciones y es la autoridad frente a cambios concurrentes. Al crear una asignación, la API bloquea las tiendas seleccionadas y comprueba, en la misma transacción, que no existan visitas abiertas de asignaciones activas. Un conflicto responde `409` e identifica las tiendas reservadas. Las visitas pendientes, en camino o en sitio reservan la tienda; al completarlas o marcarlas no completadas queda disponible. Cancelar o completar la asignación también libera sus reservas sin borrar el historial. No se requiere una migración. Todas las instancias de la API deben estar actualizadas y los escritores deben seguir este protocolo; las escrituras SQL directas o versiones antiguas de la API no lo respetan. Los duplicados activos anteriores a la actualización no se corrigen automáticamente.

Las transiciones disponibles son Pendiente → EnCurso, EnCurso → Completada (solo cuando todas las visitas están finalizadas) y Pendiente/EnCurso → Cancelada. La cancelación solicita comentario si hay visitas EnCamino o EnSitio. Los estados de visita también se reciben como números (`0` Pendiente, `1` EnCamino, `2` EnSitio, `3` Completada, `4` NoCompletada, `5` Cancelada).

## Contrato usado por Visitas

- `GET /api/asignaciones`: carga asignaciones existentes; la pantalla no crea catálogos de demostración.
- `GET /api/asignaciones/{asignacionId}`: devuelve la asignación y sus visitas; se consulta después de cada transición.
- La API también ofrece `GET /api/asignaciones/{asignacionId}/visitas` y `GET /api/asignaciones/{asignacionId}/visitas/{visitaId}`; esta pantalla usa el detalle de la asignación.
- `PATCH /api/asignaciones/{asignacionId}/visitas/{visitaId}/iniciar`, `/llegada` y `/completar`: no reciben cuerpo y responden `204`, `404` o `409`.
- `PATCH /api/asignaciones/{asignacionId}/visitas/{visitaId}/no-completada`: recibe `MarcarVisitaNoCompletadaDto` (`comentario`, requerido, no vacío y máximo 2000 caracteres); responde `204`, `400`, `404` o `409`.

`VisitaAsignacionDto` se reutiliza sin alterar su contrato: incluye `id`, `paradaRutaId`, `tiendaId`, `orden`, los datos snapshot de nombre/dirección/coordenadas, `estado`, `fechaHoraLlegadaUtc`, `fechaHoraFinalizacionUtc` y `comentario`. Las transiciones son Pendiente → EnCamino → EnSitio → Completada; desde EnCamino o EnSitio también se permite NoCompletada con comentario. El backend exige que la asignación esté EnCurso para modificar visitas. Los estados Completada, NoCompletada y Cancelada son terminales; las visitas Canceladas son de solo lectura.

## Simulación en una pantalla

Al cargar se consultan conductores, vehículos, tiendas y asignaciones. El primer escenario toma los tres primeros conductores y vehículos y las doce primeras tiendas por ID, incluidos los inactivos, de los catálogos reales. El navegador guarda esos IDs y sus posiciones en `localStorage` bajo `distribucion.simulacion.escenario.v1`; son referencias a registros existentes, no datos creados ni una relación persistente conductor-vehículo. Se emparejan por posición en esas listas. Si faltan registros, no se sustituyen automáticamente; un registro inactivo no puede usarse para crear recorridos. Distintos navegadores o bases de datos pueden tener escenarios diferentes. Si se cambia de base de datos, revise la configuración local antes de usarla; borrar esa clave local vuelve a elegir los registros y puede cambiar el plano.

Seleccione un conductor, elija las tiendas en el plano y use las flechas para ordenarlas o la papelera para retirarlas. Si tiene un recorrido pendiente o en curso, «Preparar próximo recorrido» abre un borrador separado sin cambiar la asignación actual; «Ver recorrido actual» vuelve a la simulación. Se pueden incluir tiendas de ese recorrido en el borrador, pero solo se podrá crear la nueva asignación cuando la anterior termine o se cancele y las tiendas estén libres. Los borradores no reservan tiendas y se conservan en memoria al cambiar de conductor, no al recargar la página. El plano indica en rojo las tiendas reservadas por otros conductores y muestra sus nombres; el contador informa las tiendas seleccionadas. La pantalla consulta los detalles de todas las asignaciones activas y actualiza las reservas después de las operaciones y al pulsar «Actualizar datos». Si falla su consulta, bloquea la preparación. Otro usuario puede cambiar las reservas después de una consulta: la API las vuelve a comprobar al asignar. Si una tienda del borrador pasó a estar ocupada, hay que retirarla antes de asignar.

Crear y asignar comprueba nuevamente catálogos y disponibilidad, y llama en orden a crear ruta, crear versión, agregar paradas y crear asignación. Estas solicitudes no forman una transacción: si una falla o se pierde una respuesta, pueden quedar una ruta o paradas parciales, o incluso una asignación creada. La interfaz avisa, bloquea nuevos intentos hasta que el usuario verifique el servidor y no intenta borrar datos. El backend sigue validando disponibilidad y transiciones.

Seleccione un conductor con asignación activa para ver su recorrido; si el vehículo real difiere de la pareja local se muestra el vehículo de la asignación. El plano solo muestra la ruta del conductor seleccionado; si contiene tiendas fuera del escenario fijo, avisa y no permite animarla. Inicie la asignación y pulse avanzar: se inicia traslado, se anima el SVG sobre calles y se registra llegada. Confirme cada entrega o marque no completada con comentario. El progreso muestra visitas resueltas y entregas completadas por separado; cuando todas estén cerradas, complete la asignación. La animación es local, no es una ubicación real ni se persiste; después de recargar se reconstruye desde los estados. Si falla una solicitud, actualice y verifique el estado antes de continuar.

Las pruebas de build y lint no validan el comportamiento visual ni las solicitudes reales: para ello se necesita un navegador, una API activa y datos autorizados. El backend de seguimiento y revocación de sesiones no se modificó.
