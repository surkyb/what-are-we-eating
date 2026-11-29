# Criterios de aceptación — Notificaciones, cola de correos y reportes

**Autoría y revisión:** los redactó el agente en la sesión de la Práctica 5, a partir del enunciado, y quedaron en un commit (`b908d`) anterior al del código (`bf22c`). No consta que el estudiante los revisara antes de que se programara. Los agregados y la corrección de la Asignación 3 (ver «Cambios posteriores») también los redactó el agente, y no consta que el estudiante los revisara antes de usarlos.

Cada criterio se puede comprobar sin preguntar a nadie: se indica el requisito que cubre, la condición (dado / cuando / entonces) y cómo se comprueba.

## Decisiones de diseño que fijan los criterios

- Todas las operaciones de este documento exigen sesión válida: sin token o con sesión cerrada responden **401** (RD-06).
- Máximo de intentos de envío de un correo: **3**. Al tercer fallo el correo queda `Fallido`.
- Estados del correo: `Pendiente`, `Enviado`, `Fallido`.
- Canal de correo por usuario: preferencia `correoActivo`, **verdadera por defecto**.
- Evento del negocio (RF-NOT-03): una receta pasa a `EnRevision` → se notifica a los Administradores; una receta pasa a `Publicada` o `Rechazada` → se notifica a su autor (con el motivo si fue rechazada).
- Reporte del Core: solicitudes de permiso. Reporte del negocio: **tasa de aprobación de recetas por categoría** (¿qué categorías producen recetas que el Administrador aprueba y cuáles se rechazan?).
- Rutas: `GET /notificaciones`, `POST /notificaciones/{id}/leer`, `GET|PUT /notificaciones/preferencias`, `GET /admin/correos`, `GET /reportes/solicitudes-permiso`, `GET /reportes/recetas-por-categoria`.

## A. Notificaciones

| ID | Requisito | Dado / Cuando / Entonces | Cómo se comprueba |
| :--- | :--- | :--- | :--- |
| N-01 | RF-NOT-01 | **Dado** 2 Administradores activos y 2 Estándar. **Cuando** un Estándar crea una solicitud de permiso. **Entonces** cada Administrador activo tiene 1 notificación nueva no leída de tipo `SolicitudPermisoCreada` y ningún Estándar (ni el solicitante) la tiene. | `GET /notificaciones` con cada usuario; consultar `Notificaciones` por tipo. |
| N-02 | RF-NOT-01 | **Dado** un Administrador desactivado. **Cuando** se crea una solicitud. **Entonces** ese Administrador no recibe notificación. | `GET /notificaciones` tras reactivarlo no lo muestra; o consulta SQL. |
| N-03 | RF-NOT-02 | **Dado** una solicitud pendiente. **Cuando** un Administrador la aprueba. **Entonces** el solicitante recibe una notificación que dice que fue **aprobada**; nadie más la recibe. | `GET /notificaciones` del solicitante. |
| N-04 | RF-NOT-02 | **Dado** una solicitud pendiente. **Cuando** un Administrador la rechaza con motivo `no procede`. **Entonces** el solicitante recibe una notificación que dice **rechazada** y su mensaje contiene `no procede`. | `GET /notificaciones` del solicitante. |
| N-05 | RF-NOT-02 | **Cuando** se intenta aprobar una solicitud ya resuelta (409). **Entonces** no se crea ninguna notificación nueva. | Contar notificaciones antes y después. |
| N-06 | RF-NOT-03 | **Dado** una receta en `Borrador` con ingredientes. **Cuando** su autor la envía a revisión. **Entonces** todos los Administradores activos reciben una notificación `RecetaEnRevision`. | `GET /notificaciones` de un Administrador. |
| N-07 | RF-NOT-03 | **Dado** una receta `EnRevision`. **Cuando** un Administrador la publica, **entonces** el autor recibe `RecetaPublicada`; **cuando** la rechaza con motivo, **entonces** el autor recibe `RecetaRechazada` con el motivo en el mensaje. | `GET /notificaciones` del autor. |
| N-08 | RF-NOT-03 | **Cuando** se intenta la transición prohibida `Borrador → Publicada` (409). **Entonces** no se crea ninguna notificación. | Contar notificaciones. |
| N-09 | RF-NOT-04 | **Dado** que A y B tienen notificaciones. **Cuando** A consulta `GET /notificaciones`. **Entonces** solo aparecen las de A, y cada una indica si está leída (`leida`). | Respuesta de A no contiene ids de B. |
| N-10 | RF-NOT-04 | **Cuando** se consulta `GET /notificaciones?soloNoLeidas=true`. **Entonces** solo aparecen las no leídas. | Marcar una como leída y comparar ambas consultas. |
| N-11 | RF-NOT-05 | **Cuando** el dueño llama `POST /notificaciones/{id}/leer`. **Entonces** responde 200 y `leida = true` con `fechaLectura`. | Respuesta y consulta posterior. |
| N-12 | RF-NOT-05 | **Cuando** B llama `POST /notificaciones/{id}/leer` sobre una notificación de A. **Entonces** responde **403**, y la notificación de A sigue sin leer. | Código HTTP y estado de la notificación. |
| N-13 | RF-NOT-05 | **Cuando** el id no existe. **Entonces** 404. Marcar una ya leída es idempotente (200). | Código HTTP. |
| N-14 | RF-NOT-06 | **Dado** un destinatario con correo activo. **Cuando** se genera una notificación. **Entonces** existe la notificación interna **y** una fila `Pendiente` en `CorreosEnCola` dirigida a su correo con asunto y cuerpo que describen el evento. | `GET /notificaciones` + `SELECT` sobre `CorreosEnCola`. |
| N-15 | RF-NOT-07 | **Cuando** el usuario llama `PUT /notificaciones/preferencias` con `{"correoActivo": false}`. **Entonces** 200 y `GET /notificaciones/preferencias` devuelve `correoActivo = false`. | Respuesta del GET. |
| N-16 | RF-NOT-07 | **Dado** `correoActivo = false` en un destinatario. **Cuando** se genera una notificación para él. **Entonces** aparece en `GET /notificaciones` y **no** se agrega ninguna fila a `CorreosEnCola` para su correo. | Contar filas de `CorreosEnCola` del destinatario antes y después. |
| N-17 | RF-NOT-07 | **Cuando** el usuario vuelve a poner `correoActivo = true`. **Entonces** las notificaciones nuevas vuelven a encolar correo; las anteriores no se encolan retroactivamente. | Misma consulta SQL. |
| N-18 | RF-NOT-04, 05, 07 (RD-06) | **Cuando** se invoca cualquier operación de `/notificaciones` sin token o con sesión cerrada. **Entonces** 401. | Código HTTP. |
| N-19 | RF-NOT-08 | **Cuando** se crea una solicitud con el servidor SMTP apagado o sin variables `Smtp__*`. **Entonces** la API responde 201 normalmente (el API no usa SMTP). | Código HTTP con el perfil `correo` apagado. |
| N-20 | RF-NOT-03 | **Dado** una receta `EnRevision`. **Cuando** llegan a la vez publicar y rechazar. **Entonces** una responde 200 y la otra **409**, y el autor recibe exactamente 1 notificación, la de la decisión que se guardó. | Enviar las dos peticiones en paralelo y contar las notificaciones nuevas del autor. |
| N-21 | RF-NOT-01, RD-07 | **Cuando** el mismo usuario envía a la vez dos solicitudes del mismo permiso. **Entonces** una responde 201 y la otra **409**, queda 1 sola pendiente y cada Administrador recibe 1 notificación. | Peticiones en paralelo y `GET /notificaciones`. |
| N-22 | RF-NOT-02, 03, RD-07 | **Cuando** se rechaza una solicitud o una receta con un motivo de más de 500 caracteres. **Entonces** **400** con mensaje controlado, no cambia el estado y no se notifica. Con 500 o menos se acepta. | Código HTTP y estado posterior. |

## B. Cola de correos

| ID | Requisito | Dado / Cuando / Entonces | Cómo se comprueba |
| :--- | :--- | :--- | :--- |
| C-01 | RF-NOT-09 | **Dado** correos `Pendiente` y SMTP disponible. **Cuando** se ejecuta el MailWorker (proceso aparte, sin volver a invocar la API). **Entonces** esos correos pasan a `Enviado` con `FechaEnvio` y el proceso termina con código 0. | Ejecutar el worker; `GET /admin/correos?estado=Enviado`. |
| C-02 | RF-NOT-10 | **Dado** un correo `Pendiente` y SMTP apagado. **Cuando** el worker corre una vez. **Entonces** el correo sigue `Pendiente` con `Intentos = 1`, `UltimoError` con el motivo y `FechaUltimoIntento`. | `GET /admin/correos`. |
| C-03 | RF-NOT-10 | **Cuando** el worker corre 3 veces con SMTP apagado. **Entonces** el correo queda `Fallido` con `Intentos = 3` y `UltimoError`; una 4.ª ejecución no lo toca (`Intentos` sigue en 3). | `GET /admin/correos?estado=Fallido`. |
| C-04 | RF-NOT-10 | **Cuando** un correo `Fallido` existe. **Entonces** sigue consultable (no se borra) con su último error. | `GET /admin/correos`. |
| C-05 | RF-NOT-11 | **Cuando** un Administrador llama `GET /admin/correos`. **Entonces** 200 con, por correo: destinatario, asunto, estado, intentos, fechaCreacion, fechaUltimoIntento, fechaEnvio y ultimoError; acepta `?estado=`. | Respuesta JSON. |
| C-06 | RF-NOT-11 | **Cuando** un Estándar llama `GET /admin/correos`. **Entonces** 403. | Código HTTP. |
| C-07 | RF-NOT-12 | **Dado** correos pendientes y SMTP disponible. **Cuando** el worker corre dos veces seguidas. **Entonces** cada correo se envía exactamente una vez: la segunda ejecución reporta 0 enviados y `FechaEnvio` no cambia. | Salida del worker y la fecha en `GET /admin/correos`; contar en el SMTP de prueba. |
| C-08 | RF-NOT-13 | **Cuando** se busca la contraseña/usuario SMTP o la clave de OpenWeather en el repositorio y en `git log -p`. **Entonces** no aparecen; el worker las toma de `Smtp__*`. | `git grep` e `git log -p -S` sobre los valores reales. |
| C-09 | RF-NOT-13 | **Cuando** falta una variable `Smtp__*`. **Entonces** el worker termina con código 2 y el mensaje nombra la variable sin mostrar su valor. | Ejecutar el worker sin la variable. |
| C-10 | RF-NOT-12 | **Dado** 10 correos `Pendiente`. **Cuando** dos MailWorker se ejecutan **a la vez**. **Entonces** el servidor SMTP recibe exactamente 10 mensajes. | Dos ejecuciones en paralelo contra un SMTP de prueba que cuente entregas. |
| C-11 | RF-NOT-11, RD-07 | **Cuando** un Administrador llama `GET /admin/correos?estado=` con un valor que no es `Pendiente`, `Enviado` ni `Fallido` (un número como `0` o `1`, un texto como `abc` o una lista como `Pendiente,Enviado`). **Entonces** responde **400** con un mensaje que nombra los valores permitidos. Los tres nombres (sin distinguir mayúsculas) y la consulta sin filtro responden 200. | Códigos HTTP y contenido de cada respuesta. |
| C-12 | RF-NOT-12 | **Dado** un correo `Pendiente` que un procesador ya leyó. **Cuando**, antes de que guarde su reserva, otro lo reserva y termina su intento (lo envía o falla). **Entonces** el primero no llama al servidor de correo. | Pruebas que ejecutan al segundo procesador completo entre la lectura y la reserva del primero, una por cada resultado, también contra SQL Server. |

## C. Reportes

| ID | Requisito | Dado / Cuando / Entonces | Cómo se comprueba |
| :--- | :--- | :--- | :--- |
| R-01 | RF-REP-01, 03 | **Dado** 7 solicitudes (4 `Aplicada`, 2 `Rechazada`, 1 `Pendiente`). **Cuando** el Administrador llama `GET /reportes/solicitudes-permiso`. **Entonces** recibe filas agrupadas por estado y período (mes) con `cantidad`, y un total; hay menos filas que las 7 solicitudes. | Contar filas de la respuesta y sumar `cantidad` = 7. |
| R-02 | RF-REP-02, 03 | **Dado** recetas en varios estados y categorías. **Cuando** se llama `GET /reportes/recetas-por-categoria`. **Entonces** hay una fila por categoría con total, publicadas, rechazadas y `tasaAprobacion` (publicadas / (publicadas + rechazadas), `null` si no hubo decisiones). `publicadas` cuenta las recetas en `Publicada` o `Archivada`; `rechazadas`, las que fueron rechazadas alguna vez (ver R-11 y «Cambios posteriores»). | Verificar a mano una categoría; filas < recetas. |
| R-03 | RF-REP-03 | **Cuando** se inspecciona la implementación. **Entonces** la agrupación se hace en la consulta (`GroupBy` traducido a SQL) o en una función propia, no listando todos los registros para resumirlos en el cliente. | Revisar el servicio de reportes y el SQL generado. |
| R-04 | RF-REP-04 | **Dado** que A y B (Estándar) tienen solicitudes. **Cuando** A llama `GET /reportes/solicitudes-permiso`. **Entonces** las cantidades cuentan solo las de A; el total no incluye las de B. | Sumar cantidades = solicitudes propias de A. |
| R-05 | RF-REP-04 | **Cuando** un Estándar llama `GET /reportes/recetas-por-categoria`. **Entonces** solo cuenta las recetas de las que es autor. | Comparar con `GET /recetas/mias`. |
| R-06 | RF-REP-04 | **Cuando** un Administrador llama a cualquiera de los dos. **Entonces** ve los datos de todos los usuarios. | Total del Administrador ≥ suma de los de A y B. |
| R-07 | RF-REP-05 | **Dado** solicitudes creadas en dos meses distintos. **Cuando** se llama con `?desde=2026-10-01&hasta=2026-10-31` y luego con `?desde=2026-11-01&hasta=2026-11-30`. **Entonces** las dos respuestas son distintas y cada una solo cuenta registros de su rango. | Comparar ambas respuestas. |
| R-08 | RF-REP-05 | **Cuando** el mismo filtro se aplica a `recetas-por-categoria`. **Entonces** dos rangos distintos dan resultados distintos sobre los mismos datos. | Comparar respuestas. |
| R-09 | RF-REP-05, RD-07 | **Cuando** `desde` es posterior a `hasta`, o una fecha no tiene formato válido. **Entonces** 400 con mensaje controlado. | Código HTTP. |
| R-10 | RF-REP-04 (RD-06) | **Cuando** se llama a cualquier reporte sin sesión. **Entonces** 401. | Código HTTP. |
| R-11 | RF-REP-02 | **Dado** una receta rechazada. **Cuando** su autor la retoma y luego se publica. **Entonces** su categoría sigue mostrando ese rechazo: `rechazadas = 1`, `publicadas = 1`, `tasaAprobacion = 0.5`. Ninguna acción del autor borra una decisión del reporte. | Consultar el reporte después de cada transición. |

## D. No regresión

| ID | Requisito | Condición | Cómo se comprueba |
| :--- | :--- | :--- | :--- |
| G-01 | RF-NOT-01 a 13, RF-REP-01 a 05 | **Dado** el código de la Práctica 4. **Cuando** se agregan notificaciones y reportes. **Entonces** `dotnet test WhatAreWeEating.slnx` pasa con `Con error: 0` y sin modificar ni borrar ninguna prueba existente (solo se pueden agregar). | Ejecutar la suite. |
| G-02 | RF-NOT-08, RF-NOT-09 | Los seis frentes del README (registro con activación por cola, sesión, recuperación, permisos, recetas y documentos que sobreviven a `docker compose down`) siguen respondiendo igual. | Seguir la sección «Prueba rápida de los seis frentes». |
| G-03 | RF-NOT-04, RF-NOT-11, RF-REP-05 | Una migración nueva crea las tablas/columnas nuevas; las migraciones anteriores no se tocan y `docker compose up --build` aplica todo sin pasos manuales. | `git diff` sobre `Migrations/` y levantar el contenedor. |
| G-04 | RD-11 | Toda fecha que devuelve la API, recién creada o leída de la base, viene en UTC y termina en `Z`. | Comparar la respuesta de crear con la de un `GET` posterior. |
| G-05 | RD-07 | Ningún caso provocado en N-20 a N-22, C-10 o R-11 produce un 500. | Códigos HTTP. |

## Cambios posteriores a la entrega del agente

La versión con la que se programó es la del primer commit de este archivo. Después se cambió lo siguiente:

- **R-02:** se precisó que las recetas `Archivada` cuentan como `publicadas`. La versión original no lo decía y el código no las contaba.
- **N-18, R-10 y G-01 a G-03:** se completaron las referencias a RF-NOT / RF-REP. Sus condiciones no cambiaron.
- **Asignación 3 (auditoría):** se agregaron N-20 (H2), N-21 (H6), N-22 (H4), C-10 (H1), R-11 (H3), G-04 (H5), G-05, al corregir H7, C-11 y, al completar H1 en el cierre, C-12; y se corrigió R-02: decir que el cálculo «usa el estado actual» permitía que un rechazo desapareciera del reporte (H3). Detalle en [bitacora-asignacion-3.md](bitacora-asignacion-3.md).
