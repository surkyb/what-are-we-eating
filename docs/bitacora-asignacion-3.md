# Bitácora de delegación — Asignación 3 (auditoría de la Práctica 5)

Programación III · ITLA · 2026-C-3. Punto auditado: tag `practica-5` (`7d0cf3c`). Rama de las correcciones: `feat/asignacion-3`.

## Cómo se delegó y cómo se auditó

**Práctica 5** (sesión de Claude Code `22f40b8a-f3d9-459a-b0e9-3bf7da1180d2`, 2026-11-24). Al agente se le entregó el enunciado completo de la práctica. **`AGENTS.md` y los criterios los redactó el propio agente** a partir del enunciado, en esa misma sesión: los escribió primero y en un commit anterior (`b908d`, antes de `bf22c`), pero no consta que yo los revisara ni los cambiara antes de que programara. Al terminar, el agente informó 114 pruebas en verde y avisó que no había probado contra SQL Server porque Docker estaba apagado.

Esa es la causa común de lo que sigue: los criterios salieron de la misma lectura del enunciado que el código, así que lo que el agente no imaginó al programar tampoco lo imaginó al escribir cómo comprobarlo.

**Asignación 3** (sesión `c19d3219-fd39-4b07-82c1-962f46737c07`, 2026-11-26 al 29). Resumen de las instrucciones, en orden:

1. Entregué al agente el enunciado completo de la asignación, con sus requisitos de auditoría, correcciones, un commit y una prueba de regresión por hallazgo corregido, y bitácora. Le indiqué que se preparara, porque antes faltaba subir la Práctica 5.
2. Después de subir la Práctica 5, le pedí que hiciera la asignación siguiendo los requisitos que le había compartido sobre qué se debía revisar y cómo. Al final verifiqué los hallazgos con sus pruebas (ver «Mi verificación»).
3. Le pedí comprobar si el resultado cumplía la rúbrica. El agente señaló dos faltas en esta bitácora: H7 no reflejaba ningún cambio y no estaban los comandos para reproducir contra la aplicación.
4. Le pedí corregir ambas faltas. Se agregaron la regla de H7 en `AGENTS.md` y el anexo.
5. Le pedí corregir H7, que había quedado sin corregir (texto completo en la sección de H7).
6. (29/11, sesión `87adffae-8a5b-413e-b317-4baa4be65840`) Le pedí cerrar la asignación: clasificar los hallazgos de una revisión final antes de modificar nada y corregir solo los indispensables, cada uno reproducido, con prueba y commit propio, dejando registrados los diferidos. Con la clasificación delante, aprobé corregir solo dos: la prueba de H1 y la autoría de la bitácora y los criterios (ver «Cierre»).
7. (29/11, misma sesión) El agente informó que al escribir esa prueba había encontrado un reenvío que su corrección de H1 no cubría, y recomendó corregirlo. Autoricé corregirlo.

El agente hizo la auditoría, las correcciones y las pruebas, y redactó el texto de esta bitácora. Levantó el tag en un proyecto Compose aparte (`a3audit`, puerto 5238, base nueva, secretos desechables, sin leer `.env`) y provocó los casos con peticiones HTTP, consultas SQL y un servidor SMTP de prueba que anota cada mensaje recibido.

**Mi verificación (29/11):** en un clon aparte ejecuté la prueba de cada hallazgo, de H1 a H7, sobre el código anterior a su corrección, y todas fallaron. En la rama corregida ejecuté por separado las de H1 a H4, H6 y H7, y pasaron. Después ejecuté la suite completa, que incluye H5: pasaron las 130 pruebas. Esta verificación fue con las pruebas automáticas; no reproduje los casos contra la aplicación levantada.

**Mi verificación del cierre (29/11):** en otro clon, en `4332e`, con los comandos que me indicó el agente:

- Con el código anterior a `9ebab`, las dos pruebas de `Hallazgo1IntentoAjeno` fallaron (`Expected: 1, Actual: 2`); en la rama corregida, las dos pasaron.
- Quité el token de concurrencia de `ReservadoHasta`, comprobé el cambio con `git diff` y la prueba `Hallazgo1ReservaSimultanea` falló (`Expected: 1, Actual: 2`). La salida mostró el mensaje «la reserva venció y otro procesador lo tomó»; en esta comprobación, el segundo envío se produjo porque retiré el token de concurrencia, no porque esperara a que venciera una reserva.
- Restauré el código con `git checkout -- src`; `git status --short` no mostró cambios y la suite completa pasó: 133 pruebas, 0 con error.

También fue con las pruebas automáticas sobre la base en memoria. No quité por separado los tokens de `Estado` e `Intentos`, ni repetí las comprobaciones contra SQL Server, con los MailWorker o de los seis frentes.

Un defecto que **no** se cuenta aquí: el error 500 de los reportes con `hasta=9999-12-31` se detectó y corrigió antes del tag `practica-5` (`476b2`).

## Resumen

| # | Hallazgo | Área | Gravedad | Criterio o requisito | Commit |
| :--- | :--- | :--- | :--- | :--- | :--- |
| H1 | Dos procesadores a la vez envían cada correo dos veces | Cola de correos | Alta | RF-NOT-12, C-07 | `cea37`, `9ebab` |
| H2 | Publicar y rechazar a la vez se aceptan las dos | Notificaciones | Alta | RF-NOT-03, N-07, N-08 | `42e97` |
| H3 | El reporte olvida un rechazo cuando el autor retoma | Reportes | Media | RF-REP-02, R-02 (criterio incompleto) | `6c309` |
| H4 | Motivo de rechazo largo da error 500 | Notificaciones (rechazos) | Media | RD-07, RF-NOT-02 y 03 | `32bde` |
| H5 | Fechas con y sin `Z` según de dónde salgan | Notificaciones y cola | Media | RD-11 | `270ef` |
| H6 | Dos solicitudes iguales a la vez: notificación doble y luego 500 | Notificaciones | Media | RF-NOT-01, RD-07, N-01 | `251c8` |
| H7 | `?estado=1` se acepta como filtro | Cola de correos | Baja | RF-NOT-11, RD-07, C-05 | `4c63e` |

**Cómo reproducir en el código anterior:** cada hallazgo corregido tiene su archivo `tests/WhatAreWeEating.Tests/Hallazgo<N>…Tests.cs`. Basta situarse en el commit anterior a la corrección (`<commit>~1`), traer solo ese archivo (`git checkout <commit> -- tests/WhatAreWeEating.Tests/<archivo>`) y ejecutar `dotnet test WhatAreWeEating.slnx --filter Hallazgo<N>`. H7 necesita además el `.csproj` de pruebas (ver su sección). H1 tiene otros dos archivos, agregados en el cierre, que se comprueban de otra forma (ver su sección). Para provocar cada caso contra la API y SQL Server, ver el [anexo](#anexo--reproducir-cada-hallazgo-contra-la-aplicación-levantada).

---

## H1 — Dos procesadores a la vez envían cada correo dos veces · Alta

- **Qué se pidió:** RF-NOT-12 («un correo enviado no se vuelve a enviar»). El criterio C-07 lo concretó como «**cuando** el worker corre dos veces **seguidas**».
- **Qué entregó el agente:** `CorreoProcessor` leía los pendientes, **enviaba** y solo después marcaba `Enviado` con una actualización condicionada, comentada «para no pisar a otra instancia». Protegía la marca, no el envío. Ejecutado: 10 correos `Pendiente` y dos contenedores MailWorker en paralelo. Salida: los dos informaron `Enviados=10, Fallidos=0, Omitidos=0`; el SMTP de prueba recibió **20 mensajes para 10 destinatarios**.
- **Por qué pasó:** criterio incompleto. C-07 solo pedía ejecuciones seguidas, que el código sí cumple. Además, la prueba de la cola declaraba que el camino de envío exitoso no se podía probar en la base en memoria (usaba `ExecuteUpdate`), así que no tenía ninguna prueba automática. El comentario sobre «otra instancia» daba por resuelto el caso, y no hay registro de que en la Práctica 5 se ejecutara con dos procesadores.
- **Corrección:** el agente, como parte de la solicitud común de atender los hallazgos identificados y acompañar las correcciones con pruebas de regresión (instrucción 2; no hubo una instrucción técnica individual para H1). Cada correo se reserva **antes** de enviarlo: columna `ReservadoHasta`, que es token de concurrencia, con vencimiento de 5 minutos. Migración `ReservaDeCorreos`. Commit `cea37`.
- **Comprobado después:** mismo caso contra SQL Server: cada procesador `Enviados=5, Omitidos=5`; **10 entregas para 10 destinatarios**; una tercera ejecución, `Enviados=0`. La prueba daba `Expected: 1, Actual: 2` antes del cambio.
- **Límite que queda:** si el proceso muere después de que el servidor SMTP acepte el correo y antes de guardar `Enviado`, se reenviará al vencer la reserva. SMTP no permite garantizar lo contrario.
- **Qué cambio:** criterio **C-10** (dos MailWorker a la vez, contando entregas) y en `AGENTS.md` la regla de reservar antes del efecto externo.
- **Refuerzo de la prueba (cierre, instrucción 6):** la revisión final mostró que, al quitar el token de concurrencia de `ReservadoHasta`, **las 130 pruebas seguían pasando**: la prueba de `cea37` arranca el segundo procesador cuando la reserva del primero ya está guardada. El agente agregó `Hallazgo1ReservaSimultaneaTests.cs`, en la que el segundo reserva y queda enviando justo antes de que el primero guarde. Sin el token falla (`Expected: 1, Actual: 2`); con el código intacto pasó 5 de 5 veces; suite: 131. No cambia el código de la aplicación. Commit `549dc`.
- **Segunda corrección: un orden que `cea37` no cubría (instrucción 7).**
  - *Qué fallaba:* el primer procesador lee el correo; antes de que guarde su reserva, el segundo lo reserva, intenta enviarlo y **termina**, dejando `ReservadoHasta` vacío, como estaba. Era el único token de concurrencia, así que el primero reservaba sin conflicto y volvía a llamar al servidor de correo, tanto si el otro había enviado como si había fallado (RF-NOT-12).
  - *Por qué pasó:* el agente eligió como único token un campo que vuelve a su valor anterior, y ni C-10 ni sus pruebas recorrían el orden en que el otro procesador termina antes de la reserva. Las 3 rondas de 20 correos con dos MailWorker no lo mostraron.
  - *Reproducido antes del cambio* (`84efd`), con el `CorreoProcessor` real: las dos pruebas nuevas dieron `Expected: 1, Actual: 2` en la base en memoria y también contra **SQL Server** (las mismas pruebas apuntando a la base del contenedor, en una copia desechable).
  - *Corrección:* el agente. `Estado` e `Intentos` pasan a ser también tokens de concurrencia: un envío cambia el estado y un fallo cambia los intentos. Migración `ConcurrenciaEnEstadoEIntentosDeCorreo`, sin cambios de esquema. Commit `9ebab`.
  - *Prueba:* `Hallazgo1IntentoAjenoTerminadoTests.cs`, una para el envío del otro y otra para su fallo. Al quitar un token cada vez, falla la prueba que le corresponde: `Estado`, la del envío; `Intentos`, la del fallo; `ReservadoHasta`, la de `549dc`. Para ver el fallo anterior: situarse en `9ebab~1`, traer solo ese archivo desde `9ebab` y ejecutar `dotnet test WhatAreWeEating.slnx --filter Hallazgo1IntentoAjeno`.
  - *Comprobado después:* suite de 133, sin advertencias al compilar; las dos pruebas pasan contra SQL Server, sobre la misma base, tras aplicarse la migración al arrancar; con dos MailWorker, 3 rondas de 20 correos dieron 20 entregas para 20 destinatarios y una ejecución posterior envió 0; con el puerto cerrado, `Intentos` 1, 2 y 3, `Fallido`, y la cuarta ejecución no lo tocó.
  - *Qué cambia:* criterio **C-12** y una regla en `AGENTS.md` sobre qué campos sirven como token.

## H2 — Publicar y rechazar a la vez se aceptan las dos · Alta

- **Qué se pidió:** RF-NOT-03; criterios N-07 (el autor recibe publicada o rechazada) y N-08 (una transición prohibida no notifica).
- **Qué entregó el agente:** las notificaciones de una receta se guardaban junto con el cambio de estado, pero `Receta` no tenía control de concurrencia (las solicitudes de permiso sí, con `RowVersion`). Ejecutado: 15 recetas `EnRevision`, con `publicar` y `rechazar` en paralelo. **15 de 15 respondieron 200 las dos**; el autor recibió `RecetaPublicada` y `RecetaRechazada`, y la fila quedó `Rechazada`.
- **Por qué pasó:** criterio ausente. Ningún criterio hablaba de dos peticiones simultáneas. Las pruebas ejecutan una operación detrás de otra.
- **Corrección:** el agente, como parte de la solicitud común de corrección de los hallazgos (instrucción 2). `Estado` es token de concurrencia y el conflicto se devuelve como 409. Migración `ConcurrenciaEnEstadoDeReceta` (sin cambios de esquema: registra el modelo). Commit `42e97`.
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
- **Por qué pasó:** **el criterio, redactado por el agente, estaba incompleto y después legitimó el defecto.** Al detectar en la Práctica 5 que las archivadas no contaban, se corrigió ese caso y se escribió en R-02 que «el cálculo usa el estado actual», sin recorrer las demás transiciones que borran una decisión. Los datos de las pruebas fijaban el estado directamente, sin historial.
- **Corrección:** el agente, como parte de la solicitud común de corrección de los hallazgos (instrucción 2). `MotivoRechazo` solo se escribe al rechazar y no se borra al retomar, así que cuenta como rechazada toda receta en `Rechazada` o con motivo. No requiere migración y vale para los datos ya guardados. Commit `6c309`.
- **Comprobado después:** el mismo recorrido mantiene `rechazadas = 1` y termina en `publicadas = 1`, `tasaAprobacion = 0.5`. La prueba daba `Expected: (1, 1, 0.5), Actual: (1, 0, 1)` antes.
- **Límite que queda:** varios rechazos de una misma receta cuentan una vez. Contar cada decisión pediría guardar un historial.
- **Qué cambio:** **R-02** corregido y criterio **R-11**; regla de reportes sobre decisiones en `AGENTS.md`.

## H4 — Motivo de rechazo largo da error 500 · Media

- **Qué se pidió:** RF-NOT-02 y 03 (rechazar notifica con el motivo) y RD-07. N-04 y N-07 solo usaban motivos cortos.
- **Qué entregó el agente:** las columnas del motivo admiten 500 caracteres (`b5f52` en permisos, `afbf0` en recetas, ambas anteriores a la Práctica 5) y nada validaba el largo. En la Práctica 5 el agente enganchó las notificaciones a esas dos operaciones sin probar sus límites. Ejecutado: rechazar con 600 caracteres, en recetas y en permisos. Las dos: **500** «Ha ocurrido un error inesperado».
- **Por qué pasó:** criterio ausente sobre entradas fuera de rango, y pruebas sobre una base en memoria, que no valida largos.
- **Corrección:** el agente, como parte de la solicitud común de corrección de los hallazgos (instrucción 2). La regla va en las dos entidades (el defecto estaba repetido), con la misma constante que usa la columna, y se devuelve 400. Commit `32bde`.
- **Comprobado después:** las dos rutas responden **400** «El motivo del rechazo admite como máximo 500 caracteres». Las dos pruebas daban `Expected: (False, …), Actual: (True, Rechazada)` antes.
- **Qué cambio:** criterio **N-22** y la regla de largos en `AGENTS.md`.

## H5 — Fechas con y sin `Z` según de dónde salgan · Media

- **Qué se pidió:** RD-11. Los criterios no mencionaban la zona horaria.
- **Qué entregó el agente:** guardaba en UTC, pero al leer de SQL Server la marca se perdía. Ejecutado sobre la misma notificación: `GET /notificaciones` devolvía `"fechaCreacion": "2026-11-27T12:50:59.5704447"`; la respuesta de `POST …/leer` traía `"fechaLectura": "…59.6314702Z"` y el `GET` siguiente, esa misma fecha **sin `Z`**. Un cliente interpreta sin `Z` como hora local: en República Dominicana, 4 horas de diferencia.
- **Por qué pasó:** criterio ausente. La base en memoria conserva la marca que se le dio, así que ninguna prueba podía verlo, y no hay registro de que en la Práctica 5 se compararan dos respuestas de la API.
- **Corrección:** el agente, como parte de la solicitud común de corrección de los hallazgos (instrucción 2). Conversión global en `AppDbContext.ConfigureConventions`, no por endpoint: cubre también la cola, las solicitudes y los documentos. No cambia el esquema. Cambio visible para los clientes: las fechas leídas ahora terminan en `Z` (mismo formato ISO 8601). Commit `270ef`.
- **Comprobado después:** crear, listar, marcar leída y `GET /admin/correos` devuelven `Z`; los reportes por mes siguen respondiendo en SQL Server. La prueba daba `Expected: Utc, Actual: Unspecified` antes.
- **Qué cambio:** criterio **G-04** y la regla de fechas en `AGENTS.md`.

## H6 — Dos solicitudes iguales a la vez: notificación doble y luego 500 · Media

- **Qué se pidió:** RF-NOT-01; N-01 pide que cada Administrador reciba **una** notificación por solicitud.
- **Qué entregó el agente:** la regla de «no duplicar» era una consulta previa (código de la Práctica 2, `b5f52`) y la Práctica 5 le añadió el aviso a los Administradores. Ejecutado: el mismo usuario envía dos veces a la vez `POST /permisos/solicitudes`. **8 de 8 intentos respondieron 201 las dos**, dejando dos pendientes y avisando dos veces. Al aprobar la primera, 200; al aprobar la segunda, **500**.
- **Por qué pasó:** criterio ausente sobre simultaneidad. La prueba de duplicados envía las solicitudes una después de otra.
- **Corrección:** el agente, como parte de la solicitud común de corrección de los hallazgos (instrucción 2). Índice único filtrado (una pendiente por usuario y permiso) y el rechazo de la base se traduce a 409; como no se guarda, tampoco quedan sus notificaciones. La migración `SolicitudPendienteUnica` primero rechaza con un motivo explícito las pendientes sobrantes que ya existieran, sin borrar filas; sin ese paso no podría crear el índice. Commit `251c8`.
- **Comprobado después:** la migración se aplicó sobre la base de auditoría, que tenía duplicados (17 solicitudes anuladas) y la API arrancó. En paralelo: **201 y 409**; 0 de 8 con dos 201. Las dos pruebas fallaban antes (el índice no existía; la excepción de la base llegaba sin traducir).
- **Alcance de las pruebas:** la base en memoria no aplica índices; una prueba verifica que el modelo lo declara y otra que el servicio traduce el rechazo. El comportamiento completo se comprobó en SQL Server.
- **Qué cambio:** criterios **N-21** y **G-05**; regla de concurrencia en `AGENTS.md`.

## H7 — `?estado=1` se acepta como filtro · Baja

- **Qué se pidió:** RF-NOT-11; C-05 (`acepta ?estado=`). R-09 exige 400 para fechas inválidas, pero nada equivalente para el estado.
- **Qué entregó el agente:** el endpoint usaba `Enum.TryParse` e `IsDefined`. Ejecutado: `GET /admin/correos?estado=1` y `?estado=Pendiente,Enviado` respondían **200** con los correos `Enviado`; `?estado=7` y `?estado=abc` sí daban 400. Al reproducirlo otra vez el 29/11 también respondían 200 `0` (los `Pendiente`), `2` (el filtro `Fallido`) y `Pendiente,Fallido`.
- **Por qué pasó:** revisión insuficiente. Solo se habían probado nombres válidos y un texto inventado; `TryParse` también acepta números y listas separadas por comas.
- **Decisión:** en la auditoría quedó sin corregir por ser de gravedad baja (solo afecta a un filtro de lectura del Administrador). Después decidí que debía corregirse: es un problema de validación, y devolver un resultado ante un valor no permitido es ambiguo.
- **Corrección:** el agente (instrucción 5). Se busca el texto en la lista de nombres de `EstadoCorreo` y solo entonces se convierte; los nombres válidos siguen sin distinguir mayúsculas y la consulta sin filtro no cambia. Commit `4c63e`.

  Instrucción 5, tal como la envié. El texto lo redactó el agente a petición mía, con mi razón para corregir H7:

  > Quiero que corrijas H7 en la carpeta what-are-we-eating-a3, rama feat/asignacion-3. Había quedado sin corregir, pero considero que debe arreglarse porque es un problema de validación: el filtro de correos acepta valores no permitidos y devuelve un resultado como si fueran válidos, lo que resulta ambiguo. Es como una calculadora que, al dividir por cero, devuelve 0 en vez de indicar un error.
  >
  > Antes de empezar, revisa los cambios sin commit. Si son solo de la bitácora, guárdalos en un commit aparte para no mezclarlos con la corrección.
  >
  > 1. Reproduce el fallo antes de cambiar el código.
  > 2. GET /admin/correos?estado= debe aceptar solo los nombres Pendiente, Enviado y Fallido. Valores como 1, 7, abc o Pendiente,Enviado deben dar 400 con un mensaje claro. Los nombres válidos y la consulta sin filtro deben seguir funcionando como antes.
  > 3. Corrige la causa y revisa si el mismo error se repite en otra parte. Si afecta a algo fuera de este alcance, avísame antes de cambiarlo.
  > 4. Agrega una prueba de regresión que cite H7, con Preparar, Actuar y Verificar, sin levantar la aplicación completa. Comprueba que falle sin la corrección y pase con ella.
  > 5. Ejecuta toda la suite y comprueba el caso contra la aplicación levantada. No leas el archivo .env ni borres volúmenes.
  > 6. Haz la corrección y su prueba en un commit propio que cite H7, solo con la suite en verde.
  > 7. Actualiza la bitácora, los criterios, AGENTS.md, el README y el anexo donde corresponda, para que H7 ya no aparezca como pendiente. Conserva que el fallo se reproduce en practica-5. En la bitácora, registra esta instrucción, quién hizo la corrección, el commit y los resultados reales. No pongas nada como verificado por mí.
  >
  > No hagas push ni crees tags. Al terminar, explícame en palabras sencillas qué cambió y cómo puedo verificarlo yo.

**Evidencia de la sesión: instrucción para corregir H7 y primeros pasos del agente.**

![Captura de la instrucción para corregir H7 y la reproducción inicial del defecto](evidencia/instruccion-correccion-h7.png)

- **Si se repetía:** se revisaron los usos de `Enum.TryParse`, `Parse` e `IsDefined`. El rol en `/admin/usuarios/{id}/rol` ya se compara contra los nombres. `TryGetRol` usa `TryParse` sobre el rol de un JWT que firma el propio servidor, no sobre una entrada libre; es parte de la autenticación y no se tocó.
- **Prueba:** `Hallazgo7FiltroEstadoCorreoTests.cs`, cinco casos (`0`, `1`, `2`, `Pendiente,Enviado`, `Pendiente,Fallido`). Ejecuta el manejador real del endpoint sin levantar el servidor; no prueba la autenticación. Para ello el proyecto de pruebas referencia al de la API (sin paquetes NuGet nuevos). Sobre el código anterior, los cinco daban `Expected: 400, Actual: 200`; con la corrección pasan.
- **Para reproducir la prueba en el commit anterior** hay que traer dos archivos, porque sin la referencia nueva no compila: `git checkout 4c63e -- tests/WhatAreWeEating.Tests/Hallazgo7FiltroEstadoCorreoTests.cs tests/WhatAreWeEating.Tests/WhatAreWeEating.Tests.csproj`
- **Comprobado después:** en un clon limpio, 5 de 5 fallan en `4c63e~1` y la suite completa pasa en `4c63e` (130). Contra la aplicación y SQL Server, `0`, `1`, `2`, `7`, `abc`, `Pendiente,Enviado` y `Pendiente,Fallido` responden **400** «Estado inválido. Use Pendiente, Enviado o Fallido.»; sin filtro, con `estado=` vacío, `Pendiente`, `Enviado`, `Fallido` y `enviado` los resultados fueron los mismos que antes del cambio; sin sesión, 401.
- **Qué cambio:** criterio **C-11** y, en `AGENTS.md`, la regla de validar los parámetros de valores cerrados contra la lista de nombres y probarlos con números y listas.

---

## Verificación final (ejecutada por el agente, 2026-11-27)

- En un clon limpio, cada prueba `Hallazgo<N>` ejecutada sobre el commit anterior a su corrección **falla**, y en su commit la suite completa pasa (118, 119, 120, 122, 123 y 125 pruebas). En la punta: 125 superadas, `Con error: 0`; compilación sin advertencias.
- De las pruebas anteriores solo cambió un comentario en `CorreoColaTests.cs`; no se tocaron migraciones existentes ni `PoliciesCatalogo.cs`.
- Seis frentes del README sobre volúmenes nuevos, con los valores de `.env.example` (`registro 201`, activación 200; sesión 200/200/401; Estándar 403; recuperación 200/200; permisos 200/409/200/409; receta 409/200/200) y un documento que se descargó igual tras `docker compose down` y volver a levantar.
- Con el servidor de ejemplo, tres ejecuciones del procesador dejaron los 8 correos `Fallido` con 3 intentos.
- 2026-11-28: los bloques del anexo, ejecutados tal como están escritos (con los valores de `.env.example`), reprodujeron H1 a H7 en `practica-5` (H1: 20 entregas; H2: 8 de 15 dobles y 23 notificaciones; H6: 8 de 8 duplicadas y un 500). Sobre la misma base, ya en la rama corregida, H1 a H6 no se reprodujeron (10 entregas; 15 de 15 con 200 y 409; 8 de 8 con 201 y 409) y H7, todavía sin corregir ese día, siguió igual.
- 2026-11-29, tras corregir H7: suite de 130 pruebas, `Con error: 0`, y compilación sin advertencias. Los resultados de H7 están en su sección. El bloque H7 del anexo, tal como está escrito, dio 200 en los cinco valores no permitidos en `practica-5` y 400 en la versión corregida. Ese día no se repitieron H1 a H6 contra la aplicación.
- 2026-11-29, seis frentes con H7 incluido (`07ae7`), en un clon limpio, con volúmenes nuevos y los valores de `.env.example`; comandos del README ejecutados en un script que completa el token, el código y los identificadores: registro 201 y activación 200 con el token leído de la cola; sesión 200/200/401; Estándar 403; recuperación y restablecimiento 200, y entra con la contraseña nueva; permisos 201/200/409 y 201/200/409; receta 409/200/200. Un documento seguía listado y se descargó idéntico tras `docker compose down` (sin `-v`) y volver a levantar, y la usuaria de prueba pudo iniciar sesión. 23 controles, ningún fallo.
- 2026-11-29, cierre: después de `549dc`, suite de 131 pruebas, `Con error: 0`. Hasta ese punto no había cambiado ningún archivo de `src/` respecto de `07ae7`.
- 2026-11-29, tras `9ebab`, que sí cambia `src/`: suite de 133 pruebas, `Con error: 0`, y compilación sin advertencias.
- 2026-11-29, seis frentes repetidos en `9ebab`, en un clon limpio, con volúmenes nuevos y los valores de `.env.example`, con el mismo script: 23 controles, ningún fallo, incluido el documento que sigue disponible tras `docker compose down` (sin `-v`) y volver a levantar.
- Los resultados de esta sección son ejecuciones del agente. Lo que verifiqué está al principio, en «Mi verificación» y «Mi verificación del cierre».

---

## Cierre (2026-11-29)

**Evidencia de la sesión: solicitud de revisión final y primeros pasos del agente.**

![Captura de la solicitud de revisión final exhaustiva y primeros pasos del agente](evidencia/solicitud-revision-final.png)

Antes de entregar, el agente hizo una revisión final de solo diagnóstico, sobre `07ae7`, y reportó 16 hallazgos: 2 altos, 9 medios y 5 bajos. No es una revisión independiente: la hizo el mismo agente que corrigió. Los números `F` son los de esa revisión; no son los `H` de esta auditoría. Con la clasificación delante se aprobó corregir solo los dos altos. Un tercer defecto alto, encontrado durante esas correcciones, se autorizó después (instrucción 7).

| Revisión | Qué era | Corrección | Commit |
| :--- | :--- | :--- | :--- |
| F1 | La prueba de H1 no fallaba al quitar el token de concurrencia | Prueba nueva (ver H1) | `549dc` |
| F2 | Los criterios decían estar escritos antes de delegar, y la bitácora tenía frases en primera persona sin confirmar | Documentación: autoría y revisión según lo que consta. No lleva prueba | `2824e` |

### Encontrado durante el cierre: reenvío si el otro procesador ya había terminado · Alta

Se detectó al escribir la prueba de F1, después de aprobada la clasificación. Se documentó primero como pendiente y se corrigió al autorizarlo: commit `9ebab`. El detalle está en la sección de H1.

### Hallazgos diferidos

Se difieren por la regla de la instrucción 6: en este cierre solo se corrigen los de gravedad alta que afecten el alcance o supongan un riesgo importante. Diferido no significa que esté resuelto.

| # | Gravedad | Qué pasa (confirmado en la revisión final) | Motivo para diferirlo |
| :--- | :--- | :--- | :--- |
| F3 | Media | Aprobar la misma solicitud dos veces a la vez: 200 y **500** en 12 de 15 intentos (RD-07) | Quedó una sola notificación y no se dañó el estado |
| F4 | Media | Pedir un permiso mientras se aprueba puede dejar una pendiente sobrante; aprobarla da **500** | Depende del momento exacto; la pendiente se puede rechazar |
| F5 | Media | Dos `PUT` simultáneos en la despensa de un usuario sin despensa: 200 y **500** en 10 de 15 | Módulo de recetas, fuera de esta asignación |
| F6 | Media | Crear una receta con `"ingredientes":[null]` da **500** | Módulo de recetas |
| F7 | Media | Una cantidad de 100000000 da **500** en recetas y despensa | Módulo de recetas |
| F8 | Media | La cantidad 0.001 se acepta y se guarda como 0.00 | Módulo de recetas; afecta la precisión de esos datos |
| F9 | Baja | Un envío exitoso no suma en `Intentos` (RF-NOT-11) | No cambia el envío ni el máximo de reintentos |
| F10 | Media | Con `Smtp__From` mal formado el procesador sale con código 0 y gasta intentos | Requiere mala configuración. Riesgo: los correos pueden quedar `Fallido` y la API no permite reencolarlos |
| F11 | Media | El registro acepta direcciones como `x<otra@dominio>`, y un correo a esa dirección se entrega a `otra@dominio` | Validación del registro, fuera de esta asignación. Conviene atenderlo: permite escribir a un buzón ajeno |
| F12 | Media | Varias reglas (permisos HTTP de `/admin/correos`, validación de fechas, límite final del reporte de recetas, entre otras) se pueden romper sin que falle ninguna prueba | En la aplicación se comportaron bien |
| F13 | Baja | Los errores de lectura de la petición no usan `MensajeResponse` (regla de `AGENTS.md`) | Solo afecta la forma de la respuesta |
| F14 | Baja | 23 pruebas de la Práctica 4 no marcan las tres fases | No cambia lo que prueban. Se corrigió la frase del README que decía que todas las tenían |
| F15 | Baja | El README y el anexo de esta bitácora contienen las contraseñas de ejemplo, y la restricción 1 de `AGENTS.md` no admite excepciones | Son datos de ejemplo. La regla no se cambió |
| F16 | Baja | Por la migración de la Práctica 5, las recetas que ya existían toman como fecha de creación la de la migración (visto en el código, no ejecutado) | Solo afecta bases con datos anteriores; no se editan migraciones existentes |

Límite aparte, también observado: si el servidor SMTP recibe el mensaje y no confirma, el reintento lo entrega otra vez.

---

## Qué cambia en la forma de delegar

Conclusiones redactadas por el agente a partir de los hallazgos:

1. **Revisar los criterios antes de dejar programar.** En la Práctica 5 los redactó el agente y no consta que se revisaran. La regla quedó en la definición de terminado de `AGENTS.md`; tampoco consta que se cumpliera con los criterios agregados en esta asignación.
2. **Pedir casos que rompan, no solo el camino esperado:** simultaneidad, dos procesos de fondo, entradas más largas que la columna y el historial completo de estados.
3. **No aceptar «las pruebas pasan» como única verificación** cuando corren sobre una base en memoria: no aplica largos, índices ni transacciones, y conserva la zona de las fechas que se le da. H4, H5 y H6 eran invisibles ahí.
4. **Revisar contra la rúbrica no basta para auditar.** Para encontrar defectos hubo que ejecutar el sistema.

Los cambios están en [AGENTS.md](../AGENTS.md) (convenciones y definición de terminado) y en [criterios-notificaciones-reportes.md](criterios-notificaciones-reportes.md) (N-20 a N-22, C-10, C-11, R-02, R-11, G-04, G-05 y «Cambios posteriores»).

---

## Anexo — Reproducir cada hallazgo contra la aplicación levantada

En bash (Git Bash en Windows) con Docker Desktop; H1 necesita además Python 3. Los bloques se pegan **en orden y en la misma terminal**.

Para ver los defectos, en un clon aparte: `git checkout practica-5`. Para comprobar que ya no ocurren: `git checkout asignacion-3` y repetir desde el primer bloque. Esta bitácora no existe en `practica-5`: hay que tenerla abierta antes de cambiar de versión. Se usa un proyecto Compose propio (`auditoria-a3`) para no tocar otros datos; el puerto 5228 debe estar libre.

**Preparación** (con el `.env` copiado de `.env.example`, como dice el README):

```bash
export COMPOSE_PROJECT_NAME=auditoria-a3
docker compose up -d --build
A=http://localhost:5228; J="Content-Type: application/json"
until [ "$(curl -s -o /dev/null -w '%{http_code}' $A/)" = 200 ]; do sleep 3; done
T=$(mktemp -d)
code() { curl -s -o /dev/null -w "%{http_code}" "$@"; }
idd() { sed 's/^[^{]*{"id":"\([^"]*\)".*/\1/'; }
sql() { docker compose exec -T db sqlcmd -C -S localhost -d WhatAreWeEating -h -1 -W -Q "SET NOCOUNT ON; $1"; }
login() { curl -s $A/auth/login -H "$J" -d "{\"correo\":\"$1\",\"password\":\"$2\"}" | sed 's/.*"token":"\([^"]*\)".*/\1/'; }
usuario() {   # registra y activa un usuario nuevo; deja su sesión en TU
  local correo="aud$RANDOM$RANDOM@example.com" enlace
  curl -s -o /dev/null $A/auth/registro -H "$J" -d "{\"nombre\":\"Auditor\",\"correo\":\"$correo\",\"password\":\"Clave12345\"}"
  enlace=$(docker compose exec -T db sqlcmd -C -S localhost -d WhatAreWeEating -y 0 -Q "SELECT TOP 1 Cuerpo FROM CorreosEnCola WHERE Destinatario='$correo' ORDER BY FechaCreacion DESC" | grep -o 'token=[^[:space:]]*' | head -1 | tr -d '\r')
  curl -s -o /dev/null "$A/auth/activar?$enlace"
  TU=$(login "$correo" Clave12345)
}
TAD=$(login admin@whatareweeating.test Admin12345)
ING=$(curl -s $A/ingredientes -H "$J" -H "Authorization: Bearer $TAD" -d '{"nombre":"Sal de auditoria","unidadBase":"g"}' | idd)
categoria() { curl -s $A/categorias -H "$J" -H "Authorization: Bearer $TAD" -d "{\"nombre\":\"Auditoria $RANDOM\"}" | idd; }
CAT=$(categoria)
en_revision() {   # $1 = token del autor, $2 = categoría; deja el id en R
  R=$(curl -s $A/recetas -H "$J" -H "Authorization: Bearer $1" -d "{\"nombre\":\"Sopa\",\"instrucciones\":\"Hervir\",\"categoriaId\":\"$2\",\"ingredientes\":[{\"ingredienteId\":\"$ING\",\"cantidad\":1,\"unidad\":\"g\"}]}" | idd)
  curl -s -o /dev/null -X POST $A/recetas/$R/enviar-a-revision -H "Authorization: Bearer $1"
}
echo "Listo"
```

**H1 — dos procesadores a la vez.** Un SMTP de prueba que anota cada mensaje, 10 correos nuevos y dos MailWorker en paralelo.

```bash
python -u - > "$T/entregas.log" <<'PY' &
import socketserver, time
class H(socketserver.StreamRequestHandler):
    def handle(self):
        di = lambda t: self.wfile.write((t + "\r\n").encode())
        di("220 prueba"); datos = False
        for cruda in self.rfile:
            linea = cruda.decode("latin-1").rstrip("\r\n")
            if datos:
                if linea == ".":
                    datos = False; time.sleep(0.3); print("entrega"); di("250 ok")
                continue
            if linea.upper().startswith("DATA"): datos = True; di("354 adelante")
            elif linea.upper().startswith("QUIT"): di("221 adios"); return
            else: di("250 ok")
socketserver.ThreadingTCPServer(("0.0.0.0", 2525), H).serve_forever()
PY
SMTP_PID=$!
procesador() { docker compose --profile correo run --rm -T -e Smtp__Host=host.docker.internal -e Smtp__Port=2525 -e Smtp__EnableSsl=false --entrypoint dotnet mailworker WhatAreWeEating.MailWorker.dll 2>&1 | grep terminado; }
docker compose --profile correo build mailworker > /dev/null 2>&1
procesador                      # vacía lo que ya estuviera pendiente
: > "$T/entregas.log"
sql "INSERT INTO CorreosEnCola (Id,Destinatario,Asunto,Cuerpo,Estado,FechaCreacion,Intentos) SELECT TOP 10 NEWID(), CONCAT('h1-', ROW_NUMBER() OVER(ORDER BY (SELECT 1)), '@example.com'), 'H1', 'H1', 'Pendiente', SYSUTCDATETIME(), 0 FROM sys.objects"
procesador & P1=$!; procesador & P2=$!; wait $P1 $P2
echo "H1: $(grep -c entrega "$T/entregas.log") entregas para 10 correos"
kill $SMTP_PID
```

- En `practica-5`: **20 entregas** (más de 10 basta para reproducirlo; si un contenedor arranca mucho después que el otro, repetir desde `: > "$T/entregas.log"`).
- En `asignacion-3`: 10.

**H2 — publicar y rechazar a la vez**, 15 veces con un autor nuevo.

```bash
usuario; AUTOR=$TU
for i in $(seq 15); do
  en_revision "$AUTOR" "$CAT"
  code -X POST $A/recetas/$R/publicar -H "Authorization: Bearer $TAD" > "$T/p" &
  P1=$!
  code -X POST $A/recetas/$R/rechazar -H "$J" -H "Authorization: Bearer $TAD" -d '{"motivo":"falta sal"}' > "$T/r" &
  P2=$!
  wait $P1 $P2
  echo "publicar=$(cat "$T/p") rechazar=$(cat "$T/r")"
done | sort | uniq -c
echo "H2: notificaciones del autor por 15 recetas: $(curl -s $A/notificaciones -H "Authorization: Bearer $AUTOR" | grep -o '"tipo":"Receta[A-Za-z]*"' | wc -l)"
```

- En `practica-5`: aparecen filas `publicar=200 rechazar=200` y el autor tiene **más de 15** notificaciones. Depende de que las dos peticiones se solapen: la proporción cambia entre ejecuciones (con este bloque, 8 de 15 el 28/11).
- En `asignacion-3`: en cada intento, un 200 y un 409; exactamente 15 notificaciones.

**H3 — el reporte tras retomar una receta rechazada.**

```bash
usuario; AUTOR=$TU; CAT3=$(categoria)
fila() { echo "$1: $(curl -s $A/reportes/recetas-por-categoria -H "Authorization: Bearer $TAD" | grep -o "{\"categoriaId\":\"$CAT3\"[^}]*}" | grep -o '"publicadas".*[^}]')"; }
paso() { curl -s -o /dev/null -X POST $A/recetas/$R/$1 -H "$J" -H "Authorization: Bearer $2" ${3:+-d "$3"}; }
en_revision "$AUTOR" "$CAT3"
paso rechazar "$TAD" '{"motivo":"sin-sal"}';  fila "tras rechazar"
paso retomar "$AUTOR";                        fila "tras retomar"
paso enviar-a-revision "$AUTOR"; paso publicar "$TAD"; fila "tras publicar"
```

- En `practica-5`: tras retomar, `rechazadas` es 0; tras publicar, `tasaAprobacion` es 1.
- En `asignacion-3`: `rechazadas` sigue en 1; la tasa final es 0.5.

**H4 — motivo de 600 caracteres.**

```bash
MOTIVO=$(printf 'x%.0s' $(seq 600))
usuario; en_revision "$TU" "$CAT"
echo "H4 receta: $(code -X POST $A/recetas/$R/rechazar -H "$J" -H "Authorization: Bearer $TAD" -d "{\"motivo\":\"$MOTIVO\"}")"
S=$(curl -s $A/permisos/solicitudes -H "$J" -H "Authorization: Bearer $TU" -d '{"permiso":"directorio.consultar"}' | idd)
echo "H4 permiso: $(code -X POST $A/permisos/solicitudes/$S/rechazar -H "$J" -H "Authorization: Bearer $TAD" -d "{\"motivo\":\"$MOTIVO\"}")"
```

- En `practica-5`: 500 y 500. En `asignacion-3`: 400 y 400.

**H5 — fechas leídas de la base.** La primera notificación sin leer del Administrador, antes y después de marcarla.

```bash
N=$(curl -s "$A/notificaciones?soloNoLeidas=true" -H "Authorization: Bearer $TAD" | idd)
echo "H5 al listar:        $(curl -s $A/notificaciones -H "Authorization: Bearer $TAD" | grep -o '"fechaCreacion":"[^"]*"' | head -1)"
echo "H5 al marcar leída:  $(curl -s -X POST $A/notificaciones/$N/leer -H "Authorization: Bearer $TAD" | grep -o '"fechaLectura":"[^"]*"')"
echo "H5 al volver a leer: $(curl -s $A/notificaciones -H "Authorization: Bearer $TAD" | grep -o "\"id\":\"$N\"[^}]*" | grep -o '"fechaLectura":"[^"]*"')"
```

- En `practica-5`: la primera y la tercera **no** terminan en `Z`; la segunda sí.
- En `asignacion-3`: las tres terminan en `Z`.

**H6 — la misma solicitud de permiso dos veces a la vez**, con 8 usuarios nuevos; después se aprueban las solicitudes de un usuario que quedó duplicado (o del último).

```bash
solicitar() { code $A/permisos/solicitudes -H "$J" -H "Authorization: Bearer $TU" -d '{"permiso":"directorio.consultar"}'; }
DUP=""
for i in $(seq 8); do
  usuario
  solicitar > "$T/a" & P1=$!; solicitar > "$T/b" & P2=$!; wait $P1 $P2
  echo "H6 intento $i: $(cat "$T/a") $(cat "$T/b")"
  if [ "$(cat "$T/a") $(cat "$T/b")" = "201 201" ]; then DUP=$TU; fi
done
for S in $(curl -s $A/permisos/solicitudes/mias -H "Authorization: Bearer ${DUP:-$TU}" | grep -o '{"id":"[^"]*"' | cut -d'"' -f4); do
  echo "H6 aprobar: $(code -X POST $A/permisos/solicitudes/$S/aprobar -H "Authorization: Bearer $TAD")"
done
```

- En `practica-5`: intentos con `201 201`; al aprobar, 200 y después **500**.
- En `asignacion-3`: un 201 y un 409 en cada intento; una sola solicitud que aprobar (200).

**H7 — filtro de estado con valores no permitidos.**

```bash
for e in 0 1 2 Pendiente,Enviado Pendiente,Fallido 7 abc Enviado; do echo "H7 estado=$e: $(code "$A/admin/correos?estado=$e" -H "Authorization: Bearer $TAD")"; done
```

- En `practica-5`: 200 en `0`, `1`, `2` y las dos listas; 400 en `7` y `abc`; 200 en `Enviado`.
- En `asignacion-3`: 400 en todos menos `Enviado`, que responde 200.

Al terminar: `docker compose --profile correo down` (sin `-v`).

---

## Nota final

Esta bitácora se escribió con ayuda del agente: redactó el texto y trabajó su dicción y presentación.
