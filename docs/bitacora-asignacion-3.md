# Bitácora de delegación — Asignación 3 (auditoría de la Práctica 5)

Programación III · ITLA · 2026-C-3. Punto auditado: tag `practica-5` (`7d0cf3c`). Rama de las correcciones: `feat/asignacion-3`.

## Cómo se delegó y cómo se auditó

**Práctica 5** (sesión de Claude Code `22f40b8a-f3d9-459a-b0e9-3bf7da1180d2`, 2026-11-24). Mis instrucciones para construir fueron dos: pegar el enunciado completo de la práctica y, minutos después, `recherda tarbajar en una ramma aprate paractaca 5`. **`AGENTS.md` y los criterios los redactó el propio agente** a partir del enunciado, en esa misma sesión: los escribió primero y en un commit anterior (`b908d`, antes de `bf22c`), pero no consta que yo los revisara ni los cambiara antes de que programara. Al terminar, el agente informó 114 pruebas en verde y avisó que no había probado contra SQL Server porque Docker estaba apagado. Mis revisiones posteriores fueron generales (`comprueba lo que falta`, `todo cumple la rubrica al pie de la letra ?`).

Esa es la causa común de lo que sigue: los criterios salieron de la misma lectura del enunciado que el código, así que lo que el agente no imaginó al programar tampoco lo imaginó al escribir cómo comprobarlo.

**Asignación 3** (sesión `c19d3219-fd39-4b07-82c1-962f46737c07`, 2026-11-26 y 27). Instrucciones, textuales:

1. `no he subido la practica 5 que va primero que esta, toma eso en cuenta preparte para hacer etso cuando termine el tag y todo` (con el enunciado de la asignación pegado).
2. `ya la subir, dale con esta practica`

El agente hizo la auditoría, las correcciones, las pruebas y este borrador. Levantó el tag en un proyecto Compose aparte (`a3audit`, puerto 5238, base nueva, secretos desechables, sin leer `.env`) y provocó los casos con peticiones HTTP, consultas SQL y un servidor SMTP de prueba que anota cada mensaje recibido.

**Mi verificación:** _pendiente — completar con lo que yo reproduje y revisé antes de aceptar las correcciones._

Un defecto que **no** se cuenta aquí: el error 500 de los reportes con `hasta=9999-12-31` se detectó y corrigió antes del tag `practica-5` (`476b2`).

## Resumen

| # | Hallazgo | Área | Gravedad | Criterio o requisito | Commit |
| :--- | :--- | :--- | :--- | :--- | :--- |
| H1 | Dos procesadores a la vez envían cada correo dos veces | Cola de correos | Alta | RF-NOT-12, C-07 | `cea37` |
| H2 | Publicar y rechazar a la vez se aceptan las dos | Notificaciones | Alta | RF-NOT-03, N-07, N-08 | `42e97` |
| H3 | El reporte olvida un rechazo cuando el autor retoma | Reportes | Media | RF-REP-02, R-02 (criterio incompleto) | `6c309` |
| H4 | Motivo de rechazo largo da error 500 | Notificaciones (rechazos) | Media | RD-07, RF-NOT-02 y 03 | `32bde` |
| H5 | Fechas con y sin `Z` según de dónde salgan | Notificaciones y cola | Media | RD-11 | `270ef` |
| H6 | Dos solicitudes iguales a la vez: notificación doble y luego 500 | Notificaciones | Media | RF-NOT-01, RD-07, N-01 | `251c8` |
| H7 | `?estado=1` se acepta como filtro (sin corregir) | Cola de correos | Baja | RF-NOT-11, RD-07, C-05 | — |

**Cómo reproducir en el código anterior:** cada hallazgo corregido tiene su archivo `tests/WhatAreWeEating.Tests/Hallazgo<N>…Tests.cs`. Basta situarse en el commit anterior a la corrección (`<commit>~1`), traer solo ese archivo (`git checkout <commit> -- tests/WhatAreWeEating.Tests/<archivo>`) y ejecutar `dotnet test WhatAreWeEating.slnx --filter Hallazgo<N>`.

---

## H1 — Dos procesadores a la vez envían cada correo dos veces · Alta

- **Qué se pidió:** RF-NOT-12 («un correo enviado no se vuelve a enviar»). El criterio C-07 lo concretó como «**cuando** el worker corre dos veces **seguidas**».
- **Qué entregó el agente:** `CorreoProcessor` leía los pendientes, **enviaba** y solo después marcaba `Enviado` con una actualización condicionada, comentada «para no pisar a otra instancia». Protegía la marca, no el envío. Ejecutado: 10 correos `Pendiente` y dos contenedores MailWorker en paralelo. Salida: los dos informaron `Enviados=10, Fallidos=0, Omitidos=0`; el SMTP de prueba recibió **20 mensajes para 10 destinatarios**.
- **Por qué pasó:** criterio incompleto. C-07 solo pedía ejecuciones seguidas, que el código sí cumple. Además, la prueba de la cola declaraba que el camino de envío exitoso no se podía probar en la base en memoria (usaba `ExecuteUpdate`), así que no tenía ninguna prueba automática. El comentario sobre «otra instancia» daba por resuelto el caso y lo acepté sin ejecutarlo.
- **Corrección:** el agente (instrucción 2). Cada correo se reserva **antes** de enviarlo: columna `ReservadoHasta`, que es token de concurrencia, con vencimiento de 5 minutos. Migración `ReservaDeCorreos`. Commit `cea37`.
- **Comprobado después:** mismo caso contra SQL Server: cada procesador `Enviados=5, Omitidos=5`; **10 entregas para 10 destinatarios**; una tercera ejecución, `Enviados=0`. La prueba daba `Expected: 1, Actual: 2` antes del cambio.
- **Límite que queda:** si el proceso muere después de que el servidor SMTP acepte el correo y antes de guardar `Enviado`, se reenviará al vencer la reserva. SMTP no permite garantizar lo contrario.
- **Qué cambio:** criterio **C-10** (dos MailWorker a la vez, contando entregas) y en `AGENTS.md` la regla de reservar antes del efecto externo.

## H2 — Publicar y rechazar a la vez se aceptan las dos · Alta

- **Qué se pidió:** RF-NOT-03; criterios N-07 (el autor recibe publicada o rechazada) y N-08 (una transición prohibida no notifica).
- **Qué entregó el agente:** las notificaciones de una receta se guardaban junto con el cambio de estado, pero `Receta` no tenía control de concurrencia (las solicitudes de permiso sí, con `RowVersion`). Ejecutado: 15 recetas `EnRevision`, con `publicar` y `rechazar` en paralelo. **15 de 15 respondieron 200 las dos**; el autor recibió `RecetaPublicada` y `RecetaRechazada`, y la fila quedó `Rechazada`.
- **Por qué pasó:** criterio ausente. Ningún criterio hablaba de dos peticiones simultáneas. Las pruebas ejecutan una operación detrás de otra.
- **Corrección:** el agente (instrucción 2). `Estado` es token de concurrencia y el conflicto se devuelve como 409. Migración `ConcurrenciaEnEstadoDeReceta` (sin cambios de esquema: registra el modelo). Commit `42e97`.
- **Comprobado después:** 15 de 15 con un 200, un **409** y **exactamente una** notificación nueva. La prueba daba `Expected: TransicionNoPermitida, Actual: Ok` antes del cambio.
- **Qué falló durante la corrección:** la primera prueba exigía que quedara una sola notificación y siguió en rojo con la corrección puesta: la base en memoria no tiene transacciones y deja insertada la notificación antes de detectar el conflicto. Además, el agente había encadenado el commit de forma que se hizo con esa prueba en rojo. No reescribió el historial: apartó ese commit en la rama local `descartada/h2-prueba-en-rojo`, rehízo el H2 desde el commit del H1, cambió la prueba para exigir el rechazo de la segunda decisión y comprobó la atomicidad contra SQL Server.
- **Qué cambio:** criterio **N-20**; en `AGENTS.md`, la regla de concurrencia, «se comitea solo después de ver la suite en verde» y la prueba contra SQL Server.

## H3 — El reporte olvida un rechazo cuando el autor retoma · Media

- **Qué se pidió:** RF-REP-02: responder «¿qué categorías producen recetas que el Administrador aprueba y cuáles se rechazan?». El R-02 original (`b908d`) pedía contar publicadas y rechazadas, sin decir qué pasa cuando una receta cambia de estado después.
- **Qué entregó el agente:** contaba solo el estado actual. Ejecutado con una receta en una categoría nueva:

  | Paso | publicadas | rechazadas | tasaAprobacion |
  | :--- | :--- | :--- | :--- |
  | Tras rechazar | 0 | 1 | 0 |
  | Tras retomar el autor | 0 | **0** | **null** |
  | Tras publicar | 1 | **0** | **1** |

  Una categoría con un rechazo terminaba mostrando 100 % de aprobación, y el mismo rango de fechas daba respuestas distintas según lo que hiciera el autor.
- **Por qué pasó:** **mi criterio estaba incompleto y después legitimó el defecto.** Al detectar en la Práctica 5 que las archivadas no contaban, se corrigió ese caso y se escribió en R-02 que «el cálculo usa el estado actual», sin recorrer las demás transiciones que borran una decisión. Los datos de las pruebas fijaban el estado directamente, sin historial.
- **Corrección:** el agente (instrucción 2). `MotivoRechazo` solo se escribe al rechazar y no se borra al retomar, así que cuenta como rechazada toda receta en `Rechazada` o con motivo. No requiere migración y vale para los datos ya guardados. Commit `6c309`.
- **Comprobado después:** el mismo recorrido mantiene `rechazadas = 1` y termina en `publicadas = 1`, `tasaAprobacion = 0.5`. La prueba daba `Expected: (1, 1, 0.5), Actual: (1, 0, 1)` antes.
- **Límite que queda:** varios rechazos de una misma receta cuentan una vez. Contar cada decisión pediría guardar un historial.
- **Qué cambio:** **R-02** corregido y criterio **R-11**; regla de reportes sobre decisiones en `AGENTS.md`.

## H4 — Motivo de rechazo largo da error 500 · Media

- **Qué se pidió:** RF-NOT-02 y 03 (rechazar notifica con el motivo) y RD-07. N-04 y N-07 solo usaban motivos cortos.
- **Qué entregó el agente:** las columnas del motivo admiten 500 caracteres (`b5f52` en permisos, `afbf0` en recetas, ambas anteriores a la Práctica 5) y nada validaba el largo. En la Práctica 5 el agente enganchó las notificaciones a esas dos operaciones sin probar sus límites. Ejecutado: rechazar con 600 caracteres, en recetas y en permisos. Las dos: **500** «Ha ocurrido un error inesperado».
- **Por qué pasó:** criterio ausente sobre entradas fuera de rango, y pruebas sobre una base en memoria, que no valida largos.
- **Corrección:** el agente (instrucción 2). La regla va en las dos entidades (el defecto estaba repetido), con la misma constante que usa la columna, y se devuelve 400. Commit `32bde`.
- **Comprobado después:** las dos rutas responden **400** «El motivo del rechazo admite como máximo 500 caracteres». Las dos pruebas daban `Expected: (False, …), Actual: (True, Rechazada)` antes.
- **Qué cambio:** criterio **N-22** y la regla de largos en `AGENTS.md`.

## H5 — Fechas con y sin `Z` según de dónde salgan · Media

- **Qué se pidió:** RD-11. Los criterios no mencionaban la zona horaria.
- **Qué entregó el agente:** guardaba en UTC, pero al leer de SQL Server la marca se perdía. Ejecutado sobre la misma notificación: `GET /notificaciones` devolvía `"fechaCreacion": "2026-11-27T12:50:59.5704447"`; la respuesta de `POST …/leer` traía `"fechaLectura": "…59.6314702Z"` y el `GET` siguiente, esa misma fecha **sin `Z`**. Un cliente interpreta sin `Z` como hora local: en República Dominicana, 4 horas de diferencia.
- **Por qué pasó:** criterio ausente. La base en memoria conserva la marca que se le dio, así que ninguna prueba podía verlo, y no comparé dos respuestas de la API.
- **Corrección:** el agente (instrucción 2). Conversión global en `AppDbContext.ConfigureConventions`, no por endpoint: cubre también la cola, las solicitudes y los documentos. No cambia el esquema. Cambio visible para los clientes: las fechas leídas ahora terminan en `Z` (mismo formato ISO 8601). Commit `270ef`.
- **Comprobado después:** crear, listar, marcar leída y `GET /admin/correos` devuelven `Z`; los reportes por mes siguen respondiendo en SQL Server. La prueba daba `Expected: Utc, Actual: Unspecified` antes.
- **Qué cambio:** criterio **G-04** y la regla de fechas en `AGENTS.md`.

## H6 — Dos solicitudes iguales a la vez: notificación doble y luego 500 · Media

- **Qué se pidió:** RF-NOT-01; N-01 pide que cada Administrador reciba **una** notificación por solicitud.
- **Qué entregó el agente:** la regla de «no duplicar» era una consulta previa (código de la Práctica 2, `b5f52`) y la Práctica 5 le añadió el aviso a los Administradores. Ejecutado: el mismo usuario envía dos veces a la vez `POST /permisos/solicitudes`. **8 de 8 intentos respondieron 201 las dos**, dejando dos pendientes y avisando dos veces. Al aprobar la primera, 200; al aprobar la segunda, **500**.
- **Por qué pasó:** criterio ausente sobre simultaneidad. La prueba de duplicados envía las solicitudes una después de otra.
- **Corrección:** el agente (instrucción 2). Índice único filtrado (una pendiente por usuario y permiso) y el rechazo de la base se traduce a 409; como no se guarda, tampoco quedan sus notificaciones. La migración `SolicitudPendienteUnica` primero rechaza con un motivo explícito las pendientes sobrantes que ya existieran, sin borrar filas; sin ese paso no podría crear el índice. Commit `251c8`.
- **Comprobado después:** la migración se aplicó sobre la base de auditoría, que tenía duplicados (17 solicitudes anuladas) y la API arrancó. En paralelo: **201 y 409**; 0 de 8 con dos 201. Las dos pruebas fallaban antes (el índice no existía; la excepción de la base llegaba sin traducir).
- **Alcance de las pruebas:** la base en memoria no aplica índices; una prueba verifica que el modelo lo declara y otra que el servicio traduce el rechazo. El comportamiento completo se comprobó en SQL Server.
- **Qué cambio:** criterios **N-21** y **G-05**; regla de concurrencia en `AGENTS.md`.

## H7 — `?estado=1` se acepta como filtro · Baja · **sin corregir**

- **Qué se pidió:** RF-NOT-11; C-05 (`acepta ?estado=`). R-09 exige 400 para fechas inválidas, pero nada equivalente para el estado.
- **Qué entregó el agente:** el endpoint usa `Enum.TryParse` e `IsDefined`. Ejecutado: `GET /admin/correos?estado=1` y `?estado=Pendiente,Enviado` responden **200** con los correos `Enviado`; `?estado=7` y `?estado=abc` sí dan 400.
- **Por qué pasó:** revisión insuficiente. Solo se probaron nombres válidos y un texto inventado; `TryParse` también acepta números y listas separadas por comas.
- **Por qué no se corrige:** solo afecta a un filtro de lectura del Administrador: no expone datos que no pueda ver, no cambia nada y no produce error. La corrección queda para después: comparar contra los tres nombres.
- **Qué cambio:** queda registrado aquí; no se agregó un criterio que el tag no cumpliría.

---

## Verificación final (ejecutada por el agente, 2026-11-27)

- En un clon limpio, cada prueba `Hallazgo<N>` ejecutada sobre el commit anterior a su corrección **falla**, y en su commit la suite completa pasa (118, 119, 120, 122, 123 y 125 pruebas). En la punta: 125 superadas, `Con error: 0`; compilación sin advertencias.
- De las pruebas anteriores solo cambió un comentario en `CorreoColaTests.cs`; no se tocaron migraciones existentes ni `PoliciesCatalogo.cs`.
- Seis frentes del README sobre volúmenes nuevos, con los valores de `.env.example` (`registro 201`, activación 200; sesión 200/200/401; Estándar 403; recuperación 200/200; permisos 200/409/200/409; receta 409/200/200) y un documento que se descargó igual tras `docker compose down` y volver a levantar.
- Con el servidor de ejemplo, tres ejecuciones del procesador dejaron los 8 correos `Fallido` con 3 intentos.

---

## Qué cambio en mi forma de delegar

1. **Reviso los criterios antes de dejar programar.** En la Práctica 5 los redactó el agente y pasaron directo. Quedó escrito en la definición de terminado de `AGENTS.md`.
2. **Pido casos que rompan, no solo el camino esperado:** simultaneidad, dos procesos de fondo, entradas más largas que la columna y el historial completo de estados.
3. **No acepto «las pruebas pasan» como verificación** cuando corren sobre una base en memoria: no aplica largos, índices, transacciones ni la zona de las fechas. H4, H5 y H6 eran invisibles ahí.
4. **Pedir «¿cumple la rúbrica?» no audita.** Para encontrar defectos hubo que ejecutar el sistema.

Los cambios están en [AGENTS.md](../AGENTS.md) (convenciones y definición de terminado) y en [criterios-notificaciones-reportes.md](criterios-notificaciones-reportes.md) (N-20 a N-22, C-10, R-02, R-11, G-04, G-05 y «Cambios posteriores»).
