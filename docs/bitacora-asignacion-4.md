# Bitácora de delegación — Asignación 4 (historial de auditoría)

Programación III · ITLA · 2026-C-3. Rama de trabajo: `feat/asignacion-4`. Punto de partida: tag `asignacion-3` (`6c2b4`).

El texto de esta bitácora lo redacta el agente (Claude Code) durante el trabajo. Las frases entre comillas reproducen literalmente fragmentos de mensajes que el estudiante envió durante el trabajo; lo demás son resúmenes. Cada verificación indica quién la ejecutó.

## 1. Instrucciones de delegación

1. **Inspección sin cambios.** Pedí inspeccionar el repositorio antes de escribir código y entregar un diagnóstico. Establecí que el agente explica alternativas y riesgos, que las decisiones de diseño son mías y que no modifica archivos sin mi autorización.
2. **Base de la rama.** Sobre usar `6c2b4`: «no quiero confirmarla sin revisar qué contiene y comprobar que corresponde al estado final de la asignación anterior». Después pedí un diagnóstico de las ramas para integrar la Asignación 3 en `main`, y lo replanteé: «no quiero hacer merges innecesarios. La Asignación 4 necesita las funcionalidades anteriores del proyecto, pero no necesariamente que todas las ramas estén fusionadas en main». Pedí comparar el tag `asignacion-3` con la rama actual y continuar sin merges si no faltaba nada.
3. **Decisiones de diseño.** Pedí las alternativas con ejemplos de las entidades y operaciones del proyecto, con la recomendación del agente, sus limitaciones y lo que tendría que defender.
4. **Condiciones para implementar** (sección 3): revisar los cambios de cada etapa antes de su commit y confirmar que sus pruebas pasan; no crear el tag ni hacer push sin mi autorización expresa; conservar los archivos sin seguimiento y los cambios existentes; no eliminar volúmenes de Docker; no agregar decisiones que no sean necesarias para cumplir los requisitos.

5. **Implementación por etapas.** Tras aprobar la decisión B: «Puedes continuar con las etapas de implementación según las decisiones acordadas». Sobre la etapa 1 pedí un resumen de los cambios y el estado de git antes de su commit, y que no hubiera commit sin mi aprobación.
6. **Revisión de la etapa 2.** Después de aprobar el commit de la etapa 1, pedí preparar la etapa 2 para revisarla, con las etapas 3 y 4 fuera del índice, conservando mis tres archivos sin seguimiento y sin commit, push ni tag; también pedí que se me mostraran los archivos incluidos, lo implementado y las pruebas superadas.
7. **Pruebas de fallo del historial.** Antes de aprobar la etapa 2, pedí agregar las pruebas que faltaban para comprobar que, si falla el registro de auditoría, tampoco se guardan el rechazo, la subida ni la eliminación del documento; ver los resultados y cómo quedaba la etapa preparada, sin commit.
8. **Aviso cuando no se puede borrar un archivo.** Antes de revisar la etapa 3 pregunté qué ocurre con el archivo físico cuando falla la auditoría de una subida y qué pasa si también falla su eliminación, y pedí una mejora. Después pedí aplicarla: «Hazlo como un cambio independiente: conserva intactos los cambios pendientes de las etapas 3 y 4 y mis tres archivos sin seguimiento. No mezcles ni prepares esos archivos». También pedí su prueba, documentar la mejora y su limitación, y revisar los cambios antes de cualquier commit.
9. **Preparación de la etapa 3.** Después del commit de la mejora (`6454c`), acepté que el agente preparara la etapa 3, sin commit, para revisarla.
10. **Pruebas que faltaban en la etapa 3.** El agente informó de los huecos del hallazgo 4 y preguntó si debía agregar las pruebas antes de la revisión. Respondí: «Sí, agrégalas».
11. **Consulta sobre el 409.** Confirmé el origen de los códigos de restablecimiento, pero no el 409: «Sobre el HTTP 409, todavía no lo confirmo. Muéstrame qué endpoints se verían afectados por el cambio global, qué respuestas cambiarían y qué pruebas verifican ese comportamiento. No modifiques nada todavía».
12. **Contratos anteriores.** Con ese análisis elegí la tercera opción presentada: «Quiero conservar los contratos anteriores de todas las rutas afectadas por el cambio global. Quita la traducción global de DbUpdateConcurrencyException a 409 y resuelve los conflictos de forma controlada en cada operación, sin guardar cambios basados en datos desactualizados. Es especialmente importante que una activación que pierda el conflicto no reactive una cuenta que acaba de ser desactivada. Conserva los códigos y formatos de respuesta anteriores». Pedí además pruebas de las rutas afectadas y de las operaciones administrativas, incluidas desactivar, reactivar y forzar el restablecimiento, y revisar los cambios, las pruebas y las limitaciones antes de cualquier commit, sin mezclar la etapa 4.
13. **Correcciones del restablecimiento forzado.** El agente informó de dos cruces que había reproducido y propuso corregirlos. Pedí: «1. Renueva la versión del usuario al forzar el restablecimiento, para impedir que un cambio de contraseña simultáneo invalide ese restablecimiento. 2. Comprueba la versión y el estado de la cuenta al crear una sesión, para impedir que un login con la contraseña anterior genere una sesión después de un restablecimiento forzado». Pedí las pruebas de ambos cruces, comprobar en una copia aislada que las 195 pruebas de la etapa 3 siguieran pasando, no ampliar más el alcance y revisar los resultados antes de decidir el commit.
14. **Aprobación de la etapa 3.** «Apruebo el commit de la etapa 3 con el contenido del árbol `b6d60a0`». Pedí hacer únicamente ese commit, sin la etapa 4 ni mis tres archivos y sin push ni tag; dejar documentadas las comprobaciones pendientes de SQL Server y de la aplicación levantada para la integración final, y pasar después a revisar la etapa 4.
15. **Preparación de la etapa 4.** «Parte del commit `a9378`, repite las pruebas en una copia aislada y actualiza la cifra de pruebas de la bitácora». Pedí además que los títulos de la etapa 2 y de la mejora reflejaran sus commits, incluir los cambios pendientes de la bitácora de las etapas anteriores sin reescribir sus registros, dejar fuera mis tres archivos sin seguimiento, no hacer commit, push ni tag, y mostrarme los archivos, los cambios, las pruebas y las limitaciones.
16. **Pruebas de los filtros sobre la ruta.** «Sí, agrega las pruebas de los filtros directamente sobre la ruta. Comprueba que cada filtro y sus combinaciones devuelvan los registros correctos, incluyendo usuario, entidad, identificador y fechas». Pedí no cambiar el código de la aplicación si las pruebas confirmaban que funciona, no modificar el alcance de la etapa ni mis tres archivos, repetir la suite completa en una copia aislada y revisar los resultados y el diff, sin commit, push ni tag.
17. **Aprobación de la etapa 4.** «Apruebo el commit de la etapa 4 con el contenido exacto del árbol `c32cf97`». Pedí hacer únicamente ese commit, sin mis tres archivos y sin push ni tag, y pasar después a la integración final, el README y la bitácora.
18. **Integración final.** El agente propuso un plan y lo aprobé: «Empieza la integración usando un proyecto de Docker independiente y sin tocar los volúmenes existentes». Condiciones: no abrir ni mostrar mi `.env` ni guardar secretos en el repositorio; no detener ni borrar contenedores o volúmenes existentes; ante un error de la aplicación, detenerse antes de modificar el código y mostrarme la reproducción, la causa y la corrección propuesta; sin commit, push ni tag sin mi aprobación; registrar en la bitácora las pruebas ejecutadas, las que pasaron y las pendientes. Prioridad: SQL Server y persistencia de los registros; después autenticación, eventos, filtros y concurrencia; luego README y bitácora. Sin funcionalidades nuevas.
19. **Corrección de los dos errores de concurrencia.** El agente mostró la reproducción, la causa y la corrección propuesta de cada uno, con el límite de la segunda, y preguntó: «¿Preparo la corrección de los errores, con sus pruebas y sin commit?». Respondí: «Sí, ambos».
20. **Cierre de la documentación.** Tras pedir la revisión del árbol `3e85ea5` (archivos, diff de los servicios, la prueba modificada y la correspondencia de las pruebas con ese árbol), respondí: «Apruebo el commit del árbol `3e85ea5`, aceptando las limitaciones que identificaste». Pedí precisar el hallazgo 8 y continuar con el README, la comparación de un registro real con un commit y la revisión de la rúbrica, sin funcionalidades nuevas, sin corregir el escenario del bloqueo vencido y sin tag ni push sin mi autorización.
21. **Commit de la documentación, clon limpio y etiqueta.** «Apruebo el commit con el contenido exacto del árbol `8374e5f`». Pedí hacer únicamente ese commit sin mis tres archivos, revisar un clon limpio siguiendo el README con la suite completa y, solo si todo pasaba, crear la etiqueta `asignacion-4` y subir únicamente esa etiqueta. Condición: ante una prueba fallida, documentación que no reprodujera los pasos o un problema de Git, detenerse antes de la etiqueta.
22. **Corrección del README.** El agente se detuvo, mostró el paso que faltaba y preguntó: «¿Corrijo el README y registro el fallo en la bitácora, sin commit?». Respondí: «Sí, corrige».
23. **Corrección del bloque al pegarlo.** Pegué en mi terminal el bloque del README y fallaron las operaciones de Administrador. Con la corrección preparada fuera del repositorio, la pegué y funcionó. El agente preguntó: «¿Autorizas corregir el README, hacer el commit y mover el tag?», después de explicar que el commit incluiría el README y la bitácora, que ejecutaría la suite y que, si pasaba, movería `asignacion-4` y subiría solo la rama y esa etiqueta. Respondí: «Sí, autorizo».

## 2. Comprobación de la base (ejecutada por el agente, 2026-11-29)

- `HEAD` de la rama, tag local `asignacion-3` y tag del remoto: el mismo commit, `6c2b47d40beb639d14e5f1dc521704fb4d21890e`. Sin archivos distintos.
- `dotnet test WhatAreWeEating.slnx` sobre ese commit: 133 de 133.
- Las operaciones que exigen RF-AUD-02 a 05 existen en el código y en las rutas.

Con ese resultado se cumplió la condición que puse y se continuó desde la rama actual, sin merges.

## 3. Decisiones de diseño

### Decisión 1 — Dónde se escribe el registro (aprobada)

Cada servicio agrega el registro y se guarda junto con el cambio de negocio; si falla el registro, falla la operación. «Prefiero impedir que se confirme un cambio sin su correspondiente evidencia, aunque eso signifique que un problema en auditoría pueda impedir completar la operación.» «No tendría sentido que la solicitud aparezca aprobada si no existe su registro de auditoría.»

Costo aceptado: hay que llamar al servicio de auditoría en cada operación y probar todos los eventos para evitar omisiones.

### Decisión 2 — Valor anterior y nuevo (aprobada)

JSON con campos seleccionados. «vamos a auditar diferentes tipos de entidades y no quiero que el modelo de auditoría tenga que incorporar columnas específicas para usuarios, permisos y documentos. También entiendo que no debemos serializar las entidades completas porque podríamos terminar guardando información sensible.»

- La subida de un documento tiene como valor anterior `{"existe":false}`.
- Se conservan los datos que identifican y explican el cambio (nombre y tipo del documento, propietario, motivo del rechazo). No se guardan claves de almacenamiento, contraseñas, hashes, códigos de recuperación ni otros secretos.
- Los valores se capturan antes de modificar la entidad. Las pruebas interpretan el JSON y comprueban claves y valores.

### Decisión 3 — Estado al aprobar (aprobada)

Un registro `Pendiente` → `Aplicada`. «quiero que los valores de auditoría representen el estado que realmente quedó persistido. La acción «Aprobar solicitud» identifica la decisión del Administrador, mientras que los valores anterior y nuevo muestran el cambio efectivo. No considero necesario generar dos registros para una sola operación.»

### Decisiones A, C, D, E y F

Propuestas por el agente; las aprobé «con las condiciones que indicas».

| | Decisión | Condiciones y límites |
| :--- | :--- | :--- |
| A | Solo se auditan cambios reales, sin cambiar las respuestas actuales. Cada restablecimiento forzado exitoso cuenta. En desactivación y reactivación se registra `estadoCuenta` (`PendienteActivacion`, `Activo`, `Desactivado`) | Corrige la propuesta anterior del agente (sección 5, hallazgo 1) |
| C | Registro sin modificación pública, servicios solo para agregar y consultar, sin ruta de edición ni borrado, control en `AppDbContext` que rechaza registros modificados o eliminados al guardar y sin relaciones que los borren en cascada | El control no detiene `ExecuteUpdate`, `ExecuteDelete`, SQL directo ni a un administrador de la base. Sin triggers |
| D | `usuarioId` es quien actuó; `entidad` es una lista cerrada, con `entidadId` opcional; `desde` y `hasta` en formato `yyyy-MM-dd`, en UTC y con el último día incluido; orden del más reciente al más antiguo; solo Administrador, comprobado en el endpoint y en el servicio; filtro inválido, 400 | El día es el de UTC, como en los reportes |
| E | `Eliminado` detecta dos eliminaciones simultáneas de un documento (la que pierde recibe 404). Los usuarios llevan una versión que cambia con rol, activación, desactivación y reactivación, y desde el hallazgo 6 también con el restablecimiento forzado (conflicto en operaciones administrativas: 409) | El riesgo se identificó leyendo el código; no se ha reproducido |
| F | `Microsoft.EntityFrameworkCore.Sqlite` solo en el proyecto de pruebas, en memoria, para las operaciones con transacciones | SQLite no demuestra el comportamiento de SQL Server, que se comprueba aparte |

### Decisión B — Restablecimiento de contraseña (aprobada)

Antes de aprobarla pedí: «confirma qué operación concreta representa el restablecimiento iniciado por el usuario en el código existente y si el cambio de contraseña con sesión corresponde a ese requisito o es una operación distinta».

El agente respondió que el restablecimiento propio es la recuperación con código (`POST /auth/recuperar` pide el código sin cambiar nada y `POST /auth/restablecer` cambia la contraseña) y que `/auth/cambiar-password` es otra operación: exige sesión y contraseña actual, y el proyecto la identifica con RF-CA-22. Señaló un límite: no encontró en el repositorio el enunciado original de RF-CA-13 ni de RF-CA-22.

Aprobé:

- Auditar la finalización exitosa del restablecimiento propio, con la cuenta como actor e `iniciadoPor: Propio`.
- Auditar el restablecimiento forzado exitoso, con el Administrador como actor e `iniciadoPor: Administrador`.
- No auditar la solicitud del código, porque no cambia la contraseña, ni `/auth/cambiar-password`.
- Los códigos anteriores a la migración tienen origen desconocido. «Nunca infieras que fueron propios.»

## 4. Trabajo delegado y verificaciones

### Etapa 1 — Modelo, registro y protección (commit `5b756`, aprobado por el estudiante)

**Entregado por el agente:**

- Core: entidad `RegistroAuditoria` (sin modificación pública; no se crea si le falta un dato de RF-AUD-01) y contrato `IAuditoriaService`, cuya única operación agrega un registro sin guardarlo. Core sigue sin referencias a otros proyectos.
- Infrastructure: `AuditoriaService` (fecha UTC mediante `TimeProvider`, enums por nombre, letras como la ñ sin escape), configuración sin relaciones con otras tablas, registro en la inyección de dependencias, control en `AppDbContext` y migración `AgregarRegistroAuditoria`, que solo crea la tabla y sus índices.
- Pruebas: `AuditoriaRegistroTests`, 8 casos.

Todavía ninguna operación de negocio registra eventos.

**Verificaciones ejecutadas por el agente (2026-11-29):**

- Compilación completa: 0 advertencias, 0 errores.
- `dotnet test WhatAreWeEating.slnx`: 141 de 141.
- Con el control de `AppDbContext` desactivado temporalmente, fallaron las 3 pruebas de registros modificados o eliminados (138 de 141). El archivo se restauró idéntico y la suite volvió a 141 de 141.
- `dotnet ef migrations has-pending-model-changes`: sin cambios pendientes.
- No se ha probado contra SQL Server; la migración no se ha aplicado a ninguna base.
- La salida de git que compartió el estudiante corresponde a los 11 archivos preparados de esta etapa. Sobre una copia aislada de ese contenido: compilación con 0 advertencias y 0 errores, y 141 de 141 pruebas.

**Revisión del estudiante (2026-11-29):**

- Ejecutó `git status --short` y `git diff --cached` y compartió la salida.
- Revisó la versión preparada de esta bitácora, consideró adecuadas la estructura y la separación entre su participación y el trabajo del agente, y pidió comprobar las citas y actualizar el estado de esta etapa.
- Aprobó el commit de esta etapa. Antes del commit, el agente repitió la suite sobre una copia aislada del contenido preparado: 141 de 141.
- Hizo su propia revisión técnica del código y de las pruebas, y ejecutó la suite con `dotnet test`.

### Etapa 2 — Solicitudes y documentos (commit `62fb2`, aprobado por el estudiante)

**Entregado por el agente:**

- Registro de auditoría al aprobar y rechazar una solicitud (RF-AUD-02) y al subir y eliminar un documento (RF-AUD-03). Cada registro se guarda en el mismo guardado que el cambio.
- Catálogo de entidades y acciones auditadas en Core (`CatalogoAuditoria`). Ya declara las de usuarios, que todavía no usa ninguna operación.
- `Documento.Eliminado` como token de concurrencia: la eliminación que pierde responde 404. Migración `ConcurrenciaEnEliminacionDeDocumento`, sin operaciones sobre la base.
- `PermisoService` y `DocumentoService` exigen el servicio de auditoría.
- Paquete `Microsoft.EntityFrameworkCore.Sqlite` solo en el proyecto de pruebas (decisión F).
- Pruebas: `AuditoriaPermisosTests` y `AuditoriaDocumentosTests`, 11 casos, con apoyo común en `AuditoriaPruebas`. En las pruebas existentes cambió la forma de construir los servicios; sus comprobaciones no cambiaron.

**Verificaciones ejecutadas por el agente sobre una copia aislada de esta etapa:**

- Compilación completa: 0 advertencias, 0 errores.
- `dotnet test WhatAreWeEating.slnx`: 152 de 152.
- Sin el token de concurrencia falló la prueba de las dos eliminaciones (148 de 149, antes de agregar las tres pruebas de fallo del historial); al restaurarlo volvieron a pasar las 149.
- Con un fallo de escritura del historial provocado en SQLite (un disparador que rechaza la inserción), el cambio de negocio no se guarda:
  - Aprobación: la solicitud sigue `Pendiente` y no se concede el permiso.
  - Rechazo: la solicitud sigue `Pendiente`, sin motivo, sin quien la resolvió y sin fecha de resolución.
  - Subida: respuesta `AlmacenamientoNoDisponible`, sin fila del documento y sin archivo en la carpeta.
  - Eliminación: el documento sigue sin eliminar y sin fecha de eliminación.
- Para comprobar que las pruebas de rechazo, subida y eliminación detectan un guardado separado, el agente modificó temporalmente en una copia aislada cada operación, una a la vez, para que guardara el cambio antes de registrar la auditoría. En los tres casos falló su prueba; en la eliminación falló además la de las dos eliminaciones. Con el código restaurado: 152 de 152.
- `dotnet ef migrations has-pending-model-changes`: sin cambios pendientes.

**Sin comprobar:** SQL Server; dos resoluciones simultáneas de una solicitud con auditoría (SQLite no actualiza `RowVersion`). En el rechazo y la eliminación, el error de escritura del historial llega como excepción desde el servicio; la respuesta HTTP de ese caso no se probó.

### Mejora — Aviso cuando no se puede borrar un archivo (commit `6454c`, aprobado por el estudiante)

Posterior al commit `62fb2` de la etapa 2.

**Situación:** si una subida no se completa, `DocumentoService` borra el archivo que había escrito. Cuando ese borrado fallaba con `IOException` o `UnauthorizedAccessException`, el error se ignoraba sin dejar rastro: podía quedar un archivo sin fila en la base ni registro de auditoría. El agente lo explicó al responder la pregunta del estudiante y propuso un aviso en el log del servidor.

**Entregado por el agente:**

- Ante ese fallo, el servicio escribe un aviso con la clave de almacenamiento y el tipo de error. No escribe el contenido, el nombre original, datos del usuario ni la ruta completa, y no adjunta la excepción, cuyo mensaje incluye la ruta. La clave sigue fuera de los valores de auditoría y de las respuestas de la API.
- La respuesta de la subida no cambia. Sin migraciones ni paquetes nuevos. El logger es un parámetro opcional del constructor, así que las pruebas anteriores no cambiaron.
- Prueba `Subir_CuandoTampocoSePuedeBorrarElArchivo_DejaUnAvisoSoloConLaClaveYElTipoDeError`: antes del guardado reemplaza el archivo por una carpeta en la misma ruta, provoca el fallo del guardado y compara el nivel y el texto exacto del aviso, sin excepción adjunta.

**Verificaciones ejecutadas por el agente en copias aisladas (el commit `62fb2` más esta mejora, sin las etapas 3 y 4):**

- Compilación completa: 0 advertencias, 0 errores.
- `dotnet test WhatAreWeEating.slnx`: 153 de 153.
- Sin la escritura del aviso falló solo la prueba nueva (152 de 153).
- `dotnet ef migrations has-pending-model-changes`: sin cambios pendientes.
- Con una prueba temporal, que no forma parte del proyecto, el contenedor de dependencias entregó el logger al servicio. Esa prueba repite los registros necesarios; no levanta la aplicación.

**Limitación:** el aviso ayuda a detectar un borrado fallido, pero no garantiza la limpieza. El «todo o nada» de la auditoría cubre la base de datos, no el sistema de archivos.

- No hay reintentos ni proceso de limpieza.
- Si el proceso se interrumpe antes de intentar el borrado, puede quedar el archivo sin ningún aviso.
- Si el guardado se confirma pero se pierde la confirmación, el servicio borraría el archivo aunque existan el documento y su registro; por eso el aviso pide revisar la base. Es una deducción del código; no se ha reproducido.
- El aviso indica que falló el borrado, no que el archivo exista.
- La prueba se ejecutó en Windows; no en Linux. No se ha comprobado el aviso en el log de la aplicación en contenedor.

### Etapa 3 — Usuarios y contraseñas (commit `a9378`, aprobado por el estudiante)

**Entregado por el agente:**

- Registro de cambio de rol, desactivación y reactivación (RF-AUD-04), y de restablecimiento forzado y restablecimiento completado con código (RF-AUD-05). Cada registro se guarda con el cambio.
- `ReactivarAsync` recibe quién actúa; la ruta recibe los mismos datos y ahora declara además la respuesta 409.
- `Usuario.VersionAdministracion` como token de concurrencia: se renueva al cambiar el rol, desactivar, reactivar, activar la cuenta y forzar el restablecimiento (esto último, hallazgo 6).
- Al crear una sesión, el inicio de sesión escribe la fila del usuario, aunque no haya nada que limpiar, y después guarda la sesión, en una misma transacción: no se crea si la versión cambió desde la lectura (hallazgo 6).
- Origen y Administrador iniciador en `TokensUnUso`; migración `AuditoriaDeUsuariosYRestablecimientos` (tres columnas nuevas).
- Ante un conflicto de concurrencia, el cambio y el restablecimiento de contraseña, la activación de la cuenta, el inicio de sesión y la preferencia de correo repiten la operación completa, hasta tres intentos (`ReintentoPorConflicto`). Cada intento descarta lo leído y vuelve a evaluar sus condiciones. No hay traducción global a 409: `ErrorHandlingMiddleware` queda como estaba antes de esta etapa.
- El cambio de contraseña con sesión comprueba además que la cuenta siga activa.
- Cambiar el rol, desactivar, reactivar y forzar el restablecimiento no se repiten: la operación que pierde responde 409 con `MensajeResponse`, tratado en `UsuarioAdminService`.
- Pruebas: `AuditoriaUsuariosTests` y `AuditoriaPasswordTests` (23 casos, 6 de ellos agregados en la primera revisión, hallazgo 4) y `ConflictoDeConcurrenciaTests` (24 casos, 5 de ellos del hallazgo 6).

**Origen de los códigos, confirmado por el estudiante:** «el administrador queda como actor al forzar el restablecimiento y la cuenta como actor cuando utiliza el código. Se registra `iniciadoPor: Administrador` en ambos casos. Los códigos solicitados por el usuario llevan `Propio` y los anteriores cuyo origen no pueda determinarse quedan como `Desconocido`».

**Respuestas cuando otra operación cambia la cuenta durante la petición:**

| Ruta | Si la cuenta se desactivó | Si el otro cambio no impide la operación | Si los tres intentos chocan |
|---|---|---|---|
| `POST /auth/login` | 403, sin sesión | respuesta normal | 401 con el mensaje de credenciales incorrectas |
| `POST /auth/restablecer` | 400 de código inválido o expirado; el código queda sin usar | 200 | 400 «No fue posible restablecer la contraseña.» |
| `POST /auth/cambiar-password` | 400 «No fue posible cambiar la contraseña.» | 200 | el mismo 400 |
| `GET /auth/activar` | 400 de enlace inválido o expirado; la cuenta sigue desactivada | 200 | 400 «No fue posible activar la cuenta. Intente de nuevo.» |
| `PUT /notificaciones/preferencias` | no se probó | 200, conservando los dos cambios | 400 «No fue posible guardar la preferencia. Intente de nuevo.» |

**Decisiones propuestas por el agente y confirmadas por el estudiante al aprobar el commit:** «1. Cambiar la contraseña requiere que la cuenta siga activa. 2. Si se agotan los tres intentos, login responde 401 y las otras cuatro rutas responden 400, con los mensajes indicados. 3. Los conflictos administrativos de cambio de rol, desactivación, reactivación y restablecimiento forzado conservan el 409».

1. La comprobación de cuenta activa en el cambio de contraseña. Sin ella, al repetir la operación se cambiaría la contraseña de la cuenta recién desactivada.
2. Las respuestas de la última columna de la tabla. Usan códigos HTTP que esas rutas ya podían devolver y el formato `MensajeResponse`; los textos de activación y de preferencia son nuevos.
3. Las cuatro operaciones administrativas conservan el 409. No dependía de la traducción global: lo produce `UsuarioAdminService` (decisión E).

**Verificaciones ejecutadas por el agente en una copia aislada (el commit `6454c` más esta etapa, sin la etapa 4):**

- Compilación completa: 0 advertencias, 0 errores.
- `dotnet test WhatAreWeEating.slnx`: 200 de 200. Comparadas por nombre, las 195 que pasaban antes de las correcciones del hallazgo 6 siguen aprobadas; las 5 restantes son nuevas. En dos de las anteriores, las de acceso correcto cruzado con un cambio de rol y con una desactivación, la otra operación pasó a lanzarse antes de abrir la transacción en lugar de antes del guardado, porque el guardado quedó dentro de la transacción y SQLite en memoria no admite otra anidada. Sigue ocurriendo entre la lectura y la escritura, y sus comprobaciones no cambiaron.
- `dotnet ef migrations has-pending-model-changes`: sin cambios pendientes.
- `ConflictoDeConcurrenciaTests` ejecuta el manejador real de cada ruta sobre SQLite, sin levantar la aplicación, y comprueba los códigos de respuesta y los datos guardados, y el cuerpo en la mayoría de los rechazos. En el restablecimiento el cruce es simulado: ese flujo lee al usuario dentro de su transacción y SQLite en memoria no admite otra a la vez, así que el cambio se hace dentro de la misma transacción y se repite al deshacerla.
- Cada parte de las correcciones del hallazgo 6 se quitó en una copia distinta:
  - Renovar la versión al forzar: fallaron los dos cruces con el restablecimiento forzado. Sin ella, el cambio de contraseña respondió 200 y dejó la contraseña nueva, y el inicio de sesión respondió 200 y creó una sesión.
  - Escribir al usuario al crear la sesión: fallaron 3 pruebas.
  - La transacción del inicio de sesión: fallaron 4. En tres de ellas la causa es que usan el inicio de la transacción para lanzar el cruce; la que comprueba que la escritura del usuario no se confirma por separado es `Login_CuandoLaSesionNoSeGuarda_TampocoConfirmaLaEscrituraDelUsuario`.
  - Guardar usuario y sesión en un solo paso: falló la prueba del orden de escritura.
- Se repitieron las 13 comprobaciones anteriores, quitando cada control en una copia distinta; en todas fallaron pruebas:
  - Un solo intento (16 pruebas) y no descartar lo leído entre intentos (12).
  - El reintento de cada ruta por separado: inicio de sesión (6), restablecer (3), cambiar contraseña (4), activar (3) y preferencias (2).
  - La comprobación de cuenta activa (1).
  - El token de concurrencia (15). Sin él, la activación que cruza con una desactivación respondió 200 y dejó la cuenta activa.
  - El tratamiento del 409 al forzar (1), cambiar el rol (5), desactivar (1) y reactivar (1).

**Verificaciones anteriores al cambio de la respuesta 409:**

- Al quitar la renovación de la versión al cambiar el rol falló la prueba de los dos cambios de rol; al quitarla al desactivar y reactivar, las de cruce con esas operaciones; al quitarla al activar, la de cruce con la activación. Estas comprobaciones no se repitieron después.
- Al modificar temporalmente el cambio de rol, la desactivación o la reactivación para confirmar el cambio antes de registrar la auditoría, falló la prueba de fallo del historial de esa operación. En el cambio de rol fallaron además las cuatro pruebas de conflicto. Tampoco se repitieron.
- Con un fallo provocado del historial no se confirma el cambio de rol, la desactivación (la cuenta y su sesión siguen activas), la reactivación ni el restablecimiento forzado o completado; en este último, el código queda sin usar. Estas pruebas forman parte de las 200.

**Limitaciones:**

- Efectos de las correcciones del hallazgo 6: todo acceso correcto escribe la fila del usuario. Además, un cambio de rol o un segundo restablecimiento forzado que crucen con un restablecimiento forzado entran en conflicto y, por el código, responden 409; estos dos cruces no se han reproducido.
- El inicio de sesión escribe primero al usuario y después la sesión para tomar las filas en el mismo orden que quien las revoca. Es una medida contra interbloqueos deducida del código; no se ha probado en SQL Server.
- Dos contraseñas incorrectas simultáneas podrían contar un solo intento: ese contador no es token de concurrencia. Es una deducción del código; no se ha reproducido.
- Sin comprobar: SQL Server, incluidos la migración sobre datos existentes, los bloqueos, los posibles interbloqueos y estos cruces; dos inicios de sesión simultáneos; la aplicación levantada, con autenticación y middleware.

**Pendiente para la integración final (nada de esto se ha ejecutado):**

- SQL Server en contenedor, en un proyecto de Compose propio:
  - Migraciones de la asignación sobre una base nueva y sobre una con datos anteriores.
  - Cada evento auditado y la forma en que queda su registro.
  - Dos resoluciones simultáneas de una solicitud y dos eliminaciones simultáneas de un documento.
  - Cruces de las rutas de la tabla anterior y de las operaciones administrativas, incluidos el cambio de contraseña y el inicio de sesión contra un restablecimiento forzado, y los de un cambio de rol y un segundo forzado contra ese restablecimiento.
  - Dos inicios de sesión simultáneos de la misma cuenta, bloqueos e interbloqueos.
  - Dos contraseñas incorrectas simultáneas.
  - Entradas más largas que su columna.
  - Persistencia del historial después de `docker compose down`, sin borrar volúmenes.
- Aplicación levantada:
  - Autenticación con un token real, autorización por rol y middleware.
  - Códigos y cuerpos de las respuestas, incluidas las de un rechazo y una eliminación cuando falla la escritura del historial.
  - El aviso de borrado fallido en el log del contenedor.

### Etapa 4 — Consulta e inmutabilidad (commit `6b7d4`, aprobado por el estudiante)

**Entregado por el agente:** `GET /admin/auditoria` con los filtros de la decisión D, la operación nueva `ConsultarAuditoria` (solo Administrador, sin modificar las existentes), comprobación del rol también en el servicio, y pruebas de filtros, límites del rango, entradas inválidas, autorización e inmutabilidad (`AuditoriaConsultaTests` y `AuditoriaInmutabilidadTests`, 39 casos, 17 de ellos agregados en la revisión, hallazgo 7). La validación del rango de fechas es la misma de los reportes.

**Verificaciones ejecutadas por el agente en una copia aislada (el commit `a9378` más esta etapa):**

- Compilación completa: 0 advertencias, 0 errores.
- `dotnet test WhatAreWeEating.slnx`: 239 de 239 (las 200 del commit `a9378` y 39 de esta etapa).
- `dotnet ef migrations has-pending-model-changes`: sin cambios pendientes.
- `WhatAreWeEating.Core` no referencia otros proyectos.
- Las 17 pruebas agregadas ejecutan el manejador real de la ruta sobre la base en memoria y comparan los registros devueltos y su orden: sin filtros; cada filtro por separado, con dos valores para usuario, entidad e identificador; las dos fechas juntas; los cinco filtros juntos; los cinco menos uno, en sus cinco variantes, y una combinación sin resultados. No prueban todas las combinaciones posibles. Pasaron sin cambiar el código de la aplicación.
- Primera ronda, con 222 pruebas: se hicieron 20 alteraciones, cada una en una copia distinta. En 15 fallaron pruebas y en 5 siguieron pasando todas: la ruta dejaba de entregar al servicio el usuario, la entidad, el identificador o las fechas, o intercambiaba el usuario con el identificador (hallazgo 7).
- Segunda ronda, con 239: se repitieron las 20 y se agregaron 3 (la ruta ignora solo `desde`, ignora solo `hasta` o intercambia las fechas). En las 23 fallaron pruebas:
  - En el servicio: quitar el filtro por usuario, entidad o identificador, quitar `desde` o `hasta`, excluir el último día, quitar el orden y quitar la comprobación del rol.
  - En la autorización y la validación: permitir la consulta a ambos roles, quitar la política de la ruta, aceptar cualquier entidad e ignorar un identificador inválido.
  - En los filtros de la ruta: las 8 alteraciones que pierden o cruzan un filtro. En ellas solo fallaron casos de la prueba nueva.
  - En la inmutabilidad: agregar una ruta de borrado, acceder al historial desde otro servicio y hacer pública la modificación de una propiedad del registro.
- En la primera ronda, una prueba temporal, que no forma parte del proyecto, mostró además que la ruta devolvía los valores anterior y nuevo como objetos JSON y la fecha en UTC. Las pruebas del proyecto no comprueban esas dos cosas sobre la ruta.

**Limitaciones:**

- La consulta no tiene paginación: devuelve todos los registros que cumplen los filtros.
- La prueba de rutas solo revisa las rutas de los grupos `Map…Endpoints` cuyo patrón contiene «auditoria». La prueba que revisa el código es una búsqueda de texto sobre `src`, sin las migraciones, y no detecta una modificación escrita dentro de los cuatro archivos permitidos.
- El control de `AppDbContext` actúa al guardar entidades; no detiene `ExecuteUpdate`, `ExecuteDelete` ni SQL directo. La protección es de la aplicación: quien tenga acceso a la base de datos puede alterar el historial.
- Sin comprobar: SQL Server, incluida la traducción de los filtros y el orden; la aplicación levantada, con un token real, el middleware y las respuestas 401 y 403.
- Falta documentar en el README cómo provocar cada evento y consultar con cada filtro.

### Integración final con SQL Server (ejecutada por el agente)

**Entorno:** copias obtenidas con `git archive`, sin archivo `.env`; secretos aleatorios generados fuera del repositorio; proyecto de Compose propio `waw-a4-integ` (puerto 5328) y un proyecto auxiliar `waw-a4-base` (puerto 5329) con la versión `asignacion-3`, para comparar. Los volúmenes de ambos son nuevos. No se detuvieron ni borraron contenedores o volúmenes que ya existían. Las comprobaciones se hicieron con scripts temporales que no forman parte del proyecto, por HTTP contra la aplicación levantada y con consultas a SQL Server. El código probado es el del commit `6b7d4`; no se modificó.

**Migraciones con datos anteriores — pasó.** Se levantó `asignacion-3` (13 migraciones) y se crearon 6 usuarios, un documento, una solicitud pendiente y códigos de recuperación, incluidos uno propio y uno forzado sin usar. Al actualizar a `6b7d4` sobre los mismos volúmenes se aplicaron las 3 migraciones de la asignación (16 en total). Los conteos de usuarios, documentos, solicitudes, códigos y correos no cambiaron; el historial quedó vacío, los 7 códigos sin origen y la tabla de auditoría sin claves foráneas. Después se aprobó la solicitud antigua, se eliminó el documento antiguo y se usaron los dos códigos antiguos: ambos restablecimientos quedaron con `iniciadoPor: Desconocido`.

**Persistencia — pasó.** La huella del historial completo, leído de la base y por la API, fue idéntica antes y después de `docker compose restart` y de `docker compose down` sin `-v` seguido de `up`, con contenedores nuevos. Se comprobó dos veces: con 4 registros y, al terminar las pruebas, con 399.

**Autenticación, eventos, secretos e inmutabilidad — pasó, 36 de 36.** Con tokens reales: 401 sin token, con un token ilegible, con una sesión real firmada con otra clave, tras cerrar sesión, tras desactivar la cuenta y tras forzar el restablecimiento; 403 para un Estándar en el historial y en las operaciones de administración probadas. Cada tipo de evento dejó un solo registro con actor, entidad, valores y fecha UTC esperados, y las operaciones rechazadas o sin cambio que se probaron no dejaron registro. No se encontró ninguno de los valores secretos buscados (contraseñas, hashes, códigos, tokens de activación, claves de almacenamiento y claves de prueba) en el historial, en su respuesta ni en el log de la API; en la primera ejecución fueron 53 valores, y la salida conservada de la segunda no muestra su cantidad. `POST`, `PUT`, `PATCH` y `DELETE` sobre el historial respondieron 404 o 405. En la primera ejecución pasaron 33 de 35: las dos fallas eran expectativas equivocadas del script (el valor anterior de un rechazo incluye `motivoRechazo` nulo, y la aplicación no restringe tipos de archivo). Se corrigieron y se repitió completo.

**Filtros — pasó, 31 de 31.** Cada filtro y varias combinaciones devolvieron lo mismo, y en el mismo orden, que una consulta SQL escrita aparte. Los límites de fecha, incluido el último instante del día, se probaron con 4 filas de 2001 insertadas directamente en la base de prueba y borradas después. Los 13 filtros inválidos, incluidos textos de 5000 caracteres, respondieron 400 con mensaje.

**Todo o nada con el historial caído — pasó, 10 de 10.** Con un disparador temporal que rechazaba la escritura del historial, ninguna de las 9 operaciones auditadas guardó cambios, correos, códigos usados ni sesiones revocadas, y la subida no dejó archivo. La subida respondió 503; las otras ocho, 500 con el mensaje genérico. Ninguna respuesta mostró detalles internos. El disparador se retiró.

**Entradas largas — pasó, 16 de 16.** Textos de 5000 caracteres en registro, acceso, recuperación, activación, cambio de contraseña, solicitud, motivo y rol dieron 4xx sin registro; un motivo largo con acentos y emoji quedó igual en el historial; un nombre y un tipo de archivo de 1000 caracteres se guardaron recortados y el historial coincide con lo guardado. No se probaron las entradas de recetas.

**Concurrencia — un error.** Se lanzaron peticiones simultáneas con desfases aleatorios. En la primera ronda, de 12 repeticiones en cada uno de 17 escenarios:

- Dos aprobaciones de la misma solicitud: una respondió 500 en 8 de 12 (error 1).
- Dos desactivaciones y dos reactivaciones: el script esperaba un registro por cada 200. Una repetición sobre una cuenta que ya está en ese estado responde 200 sin registro (decisión A), como se confirmó con peticiones una tras otra. Corregida la expectativa, ambos escenarios y tres más (restablecimiento forzado contra inicio de sesión y contra cambio de contraseña, y desactivación contra activación) pasaron en 20 repeticiones.
- Los otros 14 escenarios pasaron: aprobación contra rechazo; dos eliminaciones de documento; dos restablecimientos forzados; cambio de rol contra desactivación y contra forzado; desactivación contra forzado, inicio de sesión, activación, restablecimiento, cambio de contraseña y preferencias; forzado contra inicio de sesión y contra cambio de contraseña, y cinco inicios de sesión simultáneos.
- En las repeticiones que pasaron no quedó una cuenta desactivada activa o con sesiones, ni una sesión sin revocar tras un forzado, ni se pudo entrar con una contraseña invalidada. El 409 del segundo restablecimiento forzado se observó; el de un cambio de rol que pierde contra un forzado, no.
- El log no registró interbloqueos. Sus únicos errores SQL fueron los del error 1. Las peticiones simultáneas no garantizan recorrer todos los órdenes posibles.

**Errores de la aplicación encontrados.** Los dos se reprodujeron también en `asignacion-3`. Al encontrarlos no se modificó el código; la corrección posterior se describe más abajo.

1. **Dos aprobaciones simultáneas responden 500 a la que pierde.** En `asignacion-3` ocurrió en 9 de 12. La solicitud queda `Aplicada`, con un solo permiso concedido y, en `6b7d4`, un solo registro. Causa: ambas leen la solicitud `Pendiente`; la que pierde falla al insertar el permiso por el índice único `IX_PermisosConcedidos_UsuarioId_Permiso` (error 2601), antes de que se detecte el conflicto de `RowVersion`, y `PermisoService` solo trata `DbUpdateConcurrencyException`. Las pruebas sobre la base en memoria y SQLite no lo mostraron.
2. **Las contraseñas incorrectas simultáneas no se cuentan y no bloquean la cuenta (RF-CA-19).** En `6b7d4`, 4 simultáneas contaron 1 y 20 contaron 2, sin bloqueo; una tras otra, 5 bloquean. En `asignacion-3`, 4 contaron 1 y 20 contaron 1 y 2, sin bloqueo. Causa: cada petición lee el contador y guarda el valor leído más uno; el contador no es token de concurrencia ni se incrementa en la base.

**Pendiente al terminar esta integración** (el README y la comparación con un commit se completaron después):

- Las secciones «Auditoría» y «Pruebas» del README y la comparación entre un registro real y un commit.
- El aviso de borrado fallido en el log del contenedor.
- El MailWorker y las entradas largas de recetas no se probaron en esta integración.

### Corrección de los errores de concurrencia (commit `0840f`, aprobado por el estudiante)

**Pruebas antes de corregir.** Se escribieron 5 pruebas sobre SQLite. Sin los cambios fallaron 4 por las mismas causas vistas en SQL Server (choque con el índice único; un intento contado en lugar de dos). La quinta, que comprueba que se vuelve a contar tras vencer el bloqueo, es de control y ya pasaba. En las pruebas del bloqueo, el segundo intento se completa mientras el primero verifica la contraseña.

**Cambios:**

- `PermisoService`: si el guardado falla con `DbUpdateException`, se relee la solicitud. Si ya no está `Pendiente`, responde 409 «La solicitud ya fue resuelta por otra operación.»; si sigue `Pendiente`, el error continúa, como cuando el historial no está disponible.
- `SesionService`: el intento fallido se suma, y bloquea al llegar a 5, en una sola instrucción que la base calcula sobre el valor guardado y que no actúa si la cuenta ya está bloqueada. La respuesta sigue siendo 401.

**Una prueba que dejó de probar su cruce.** `Login_ConPasswordIncorrectaCruzadoConUnCambioDeRol` provocaba el cambio de rol justo antes de `SaveChanges`, que el intento fallido ya no usa. La suite pasó (244 de 244) aunque el cruce no ocurría. El agente lo detectó al revisar qué pruebas dependían de ese punto, lo movió antes del `UPDATE` y añadió la comprobación del rol, para que la prueba falle si el cruce no ocurre.

**Copia aislada:** 0 advertencias y 244 de 244. Se quitó o alteró cada parte de las correcciones en 7 mutaciones y todas hicieron fallar pruebas.

**SQL Server,** con la aplicación reconstruida sobre los mismos volúmenes:

- El historial (402 registros) quedó idéntico antes y después de actualizar.
- Dos aprobaciones simultáneas: 60 repeticiones adicionales, todas con un 200 y un 409 y un solo registro.
- Concurrencia: los 17 escenarios sin incumplimientos en 20 repeticiones cada uno. El 409 de un cambio de rol que pierde contra un restablecimiento forzado tampoco se observó.
- Contraseñas incorrectas simultáneas: 4 (20 repeticiones) contaron 4; 5 (20 repeticiones) y 20 (10 repeticiones) bloquearon la cuenta. Todas las incorrectas respondieron 401, y después la contraseña correcta recibió 423 en las cuentas bloqueadas y 200 en las demás.
- Autenticación y eventos 36 de 36 (2908 valores secretos buscados), filtros 31 de 31, todo o nada 10 de 10 y entradas largas con bloqueo 20 de 20. Con el historial caído, aprobar sigue respondiendo 500 sin guardar nada.
- En la primera repetición, el script de autenticación se detuvo porque intentó registrar correos que ya existían y un filtro combinado eligió datos sin coincidencias (la API y SQL devolvieron cero filas). Se cambiaron los datos que eligen los scripts y se repitieron completos.
- Los 8 errores no controlados del log de la API desde la reconstrucción son los provocados al bloquear el historial. EF Core sigue anotando en el log el error 2601 de la aprobación que pierde, que ahora se responde con 409. No se registraron interbloqueos.

**Límite:** las peticiones de una ráfaga que pasaron la revisión del bloqueo antes de que la cuenta se bloqueara todavía evalúan su contraseña, incluida una correcta. Impedirlo requiere reservar cada intento antes de verificarlo, un cambio mayor que no se hizo.

**Revisión antes del commit.** Los 244 tests se repitieron sobre una exportación de `3e85ea5` idéntica byte por byte (0 advertencias). La imagen probada en SQL Server se había construido desde una copia en la que `PermisoService.cs` y `SesionService.cs` diferían de ese árbol solo en los finales de línea (ninguno tiene textos de varias líneas); la otra diferencia era la bitácora, y la imagen excluye `docs/` y `tests/`. Las 7 mutaciones no se repitieron sobre la exportación. El estudiante aprobó el commit aceptando estas limitaciones.

**Escenario adicional sin corregir (deducido del código, no reproducido):** un inicio de sesión correcto que haya leído un bloqueo ya vencido podría borrar un bloqueo nuevo creado a la vez. El código anterior tampoco lo impedía. El estudiante indicó no corregirlo en esta entrega.

### README verificado desde una base vacía (ejecutado por el agente)

En un clon nuevo en `0840f`, con `.env` copiado de `.env.example` y un proyecto de Compose con otro nombre y puerto para no usar volúmenes existentes, `docker compose up --build` creó la base vacía y aplicó las 16 migraciones. Se ejecutó en Windows PowerShell 5.1 el bloque «Provocar cada evento y consultarlo», tomado del README aún sin commit; solo se sustituyeron el puerto y las dos contraseñas que el bloque pide teclear. Resultado: 10 registros, uno por operación (dos cambios de rol); por entidad `Documento` 2, por elemento 2, combinados 5 y 403 para el Estándar, como indica el README. Tras `docker compose down` sin `-v` y `up`, la cantidad y la suma de comprobación de los registros fueron las mismas. El comando de las pruebas de auditoría ejecutó 111 pruebas y la suite completa 244, sin errores (en el árbol de trabajo).

### Clon limpio del commit `7f92124` y corrección del README (ejecutado por el agente)

**Clon limpio:** el commit tiene el árbol `8374e5f`. Con una base vacía en el puerto 5228 y un proyecto de Compose con otro nombre, el bloque del README generó 10 registros y 403 para el Estándar; los 10 registros se conservaron tras `down` sin `-v` y `up`. El comando de la sección «Pruebas» ejecutó 244 pruebas y el de auditoría 111, sin errores. Para ejecutar el bloque se sustituyeron las dos contraseñas que pide teclear y se añadió una línea que muestra el valor de `iniciadoPor`. El bloque no reproducía el restablecimiento iniciado por el propio usuario (hallazgo 9), así que no se creó ni se subió la etiqueta.

**Corrección:** el bloque pide y usa un código propio (`/auth/recuperar` y `/auth/restablecer`) y muestra los dos registros `RestablecerPassword`. Se ejecutó, tomado del README aún sin commit, con la aplicación de `7f92124` y una base nueva y vacía (solo se sustituyeron las dos contraseñas y el puerto, y se añadieron al final dos líneas de comprobación): 11 registros; por usuario Administrador 7, por entidad `Documento` 2, por elemento 2, por fechas 11, combinados 5; un registro con `iniciadoPor: Propio` y otro con `Administrador`, ambos con el usuario como actor; 403 para el Estándar. La persistencia no se repitió con este bloque. No cambió el código de la aplicación.

## 5. Hallazgos sobre el trabajo del agente

### Hallazgo 1 — La propuesta de valores no contemplaba al usuario nunca activado

- **Qué se pidió:** las alternativas para representar el valor anterior y el nuevo con las entidades reales del proyecto.
- **Qué devolvió el agente:** una tabla que representaba la desactivación como `activo: true` → `activo: false`.
- **Qué estaba mal:** un usuario nunca activado ya tiene `Activo = false`. Al desactivarlo, `activo` no cambia, pero `UsuarioAdminService.DesactivarAsync` llena `FechaActivacion`, y eso impide que se active por el flujo público. El registro propuesto habría mostrado una operación sin cambio.
- **Cómo se detectó:** lo detectó el propio agente al releer el código y su propuesta, antes de implementar. No lo detectó el estudiante.
- **Corrección:** propuso registrar `estadoCuenta`, derivado de `Activo` y `FechaActivacion` (decisión A). Implementada en la etapa 3, con la prueba `Desactivar_UnUsuarioNuncaActivado_RegistraDePendienteADesactivado`.

### Hallazgo 2 — El paquete propuesto traía una dependencia vulnerable

- **Qué devolvió el agente:** en la decisión F propuso `Microsoft.EntityFrameworkCore.Sqlite` sin advertir sobre sus dependencias.
- **Qué estaba mal:** la versión 10.0.8 trae `SQLitePCLRaw.lib.e_sqlite3` 2.1.11, con una vulnerabilidad de gravedad alta conocida (GHSA-2m69-gcr7-jv3q).
- **Cómo se detectó:** aviso `NU1903` al agregar el paquete y al compilar.
- **Corrección:** el agente fijó `SQLitePCLRaw.lib.e_sqlite3` 2.1.14 en el proyecto de pruebas. La compilación completa volvió a 0 advertencias.

### Hallazgo 3 — La propuesta de concurrencia omitía un efecto sobre otras operaciones

- **Qué devolvió el agente:** en la decisión E propuso una versión dedicada a los cambios administrativos para evitar conflictos con otras escrituras, como los intentos de inicio de sesión.
- **Qué estaba incompleto:** Entity Framework compara un token de concurrencia en toda actualización de la fila. La versión dedicada evita que esas otras escrituras hagan fallar un cambio administrativo, pero no lo contrario: si el cambio administrativo termina entre la lectura y el guardado de otra operación que actualiza la fila, esta entra en conflicto. Sin tratarlo, la respuesta habría sido un error 500.
- **Cómo se detectó:** lo detectó el agente al implementar la etapa 3. Al preparar su revisión precisó el alcance (etapa 3, comportamiento 2).
- **Corrección:** la primera fue una traducción global a 409 en el middleware, retirada después (hallazgo 5). La vigente resuelve el conflicto en cada operación (etapa 3). Los cruces con cambios administrativos se prueban sobre SQLite; no sobre SQL Server.

### Hallazgo 4 — Las pruebas de la etapa 3 no protegían todo lo implementado

- **Qué devolvió el agente:** la etapa 3 con una prueba de concurrencia para el cambio de rol y pruebas de fallo del historial para los restablecimientos.
- **Qué faltaba:** ninguna prueba falla si se quita la renovación de la versión al desactivar, reactivar o activar una cuenta, y no hay pruebas de fallo del historial para cambio de rol, desactivación ni reactivación.
- **Cómo se detectó:** lo detectó el agente al preparar la etapa para revisión, quitando cada renovación en una copia aislada y revisando la lista de pruebas.
- **Corrección:** el agente agregó seis pruebas: tres de conflicto (desactivación, reactivación y activación que terminan antes de guardar un cambio de rol) y tres de fallo del historial (cambio de rol, desactivación y reactivación). No cambió el código de la aplicación. Al repetir las comprobaciones, cada control quitado hace fallar al menos una prueba.

### Hallazgo 5 — La corrección propuesta cambiaba contratos anteriores

- **Qué devolvió el agente:** para corregir el hallazgo 3, una traducción global de `DbUpdateConcurrencyException` a 409, con una sola prueba del middleware.
- **Qué estaba mal:** cambiaba las respuestas de rutas construidas antes de esta asignación, cuyo contrato debía conservarse. El análisis pedido por el estudiante mostró además que el cuerpo (`status`, `message`) no usaba el formato `MensajeResponse`, que esas cinco rutas no declaraban el 409 y que ninguna prueba ejecutaba esos cruces. En las operaciones administrativas solo se probaba el conflicto del cambio de rol, no el de desactivar, reactivar ni forzar.
- **Cómo se detectó:** el agente señaló al presentar la etapa que había un cambio de comportamiento pendiente de confirmación. El estudiante no lo confirmó, pidió las rutas, las respuestas y las pruebas afectadas, y eligió conservar los contratos anteriores.
- **Corrección:** se retiraron la traducción global y su prueba; cada operación resuelve su conflicto y `ConflictoDeConcurrenciaTests` quedó con 19 casos sobre las rutas.

### Hallazgo 6 — El restablecimiento forzado quedaba fuera de la protección de concurrencia

- **Qué devolvió el agente:** en la decisión E y en la etapa 3, una versión del usuario que se renovaba con el cambio de rol, la activación, la desactivación y la reactivación, pero no al forzar un restablecimiento. El inicio de sesión sin intentos ni bloqueo por limpiar creaba la sesión sin escribir la fila del usuario.
- **Qué estaba mal:** un cambio de contraseña que hubiera leído la cuenta antes del forzado reemplazaba la invalidación, y un inicio de sesión con la contraseña anterior dejaba una sesión sin revocar. Por el código, ambos cruces ya eran posibles antes de esta etapa; la protección agregada no los cubría.
- **Cómo se detectó:** el agente lo identificó al revisar los conflictos para la corrección del hallazgo 5, reprodujo los dos cruces con pruebas temporales sobre SQLite (respuesta 200 en ambos) y lo presentó como limitación. El estudiante pidió las dos correcciones.
- **Corrección:** el restablecimiento forzado renueva la versión. Al crear una sesión, el inicio de sesión escribe la fila del usuario en la misma transacción, antes de la sesión; si la versión cambió, repite la operación y vuelve a evaluar la contraseña y el estado de la cuenta. Se agregaron 5 pruebas.

### Hallazgo 7 — Las pruebas de la consulta no comprobaban que la ruta aplicara los filtros

- **Qué devolvió el agente:** en la etapa 4, pruebas de cada filtro sobre el servicio y pruebas de la ruta que solo comprobaban el código de respuesta.
- **Qué faltaba:** ninguna prueba falla si la ruta ignora el usuario, la entidad, el identificador o las fechas, o si intercambia el usuario con el identificador. El Administrador recibiría resultados sin filtrar con la suite en verde.
- **Cómo se detectó:** lo detectó el agente al preparar la etapa para revisión, alterando la ruta en copias aisladas. Una prueba temporal mostró que la ruta actual filtra correctamente: el defecto está en las pruebas, no en el código.
- **Corrección:** el estudiante pidió probar los filtros directamente sobre la ruta, solos y combinados. El agente agregó 17 casos que comparan los registros devueltos, sobre datos en los que cada registro se distingue del buscado en una sola condición. No cambió el código de la aplicación. Al repetir las alteraciones, cada pérdida o cruce de un filtro hace fallar casos nuevos.

### Hallazgo 8 — La corrección del bloqueo dejó una prueba sin su cruce

- **Qué devolvió el agente:** al corregir el conteo de intentos fallidos, una suite que pasaba completa (244 de 244).
- **Qué estaba mal:** `Login_ConPasswordIncorrectaCruzadoConUnCambioDeRol` dependía de un `SaveChanges` que el intento fallido dejó de usar. El cambio de rol ya no ocurría y la prueba pasaba sin comprobar el cruce.
- **Cómo se detectó:** lo detectó el agente al revisar, antes de presentar la corrección, qué pruebas dependían de ese punto.
- **Corrección:** el cruce se provoca antes del `UPDATE` del usuario y la prueba comprueba también el rol guardado. Con la mutación que vuelve a guardar el intento con `SaveChanges`, la prueba falla porque detecta que el cambio de rol no se conserva (queda `Estandar`: el cruce no ocurre); el contador permanece en 1, así que no detecta un conteo perdido. El conteo simultáneo lo protegen las pruebas de `BloqueoSimultaneoTests`.

### Hallazgo 9 — El README no reproducía el restablecimiento iniciado por el propio usuario

- **Qué se pidió:** una sección «Auditoría» del README que dijera cómo provocar cada evento, y la revisión contra la rúbrica.
- **Qué devolvió el agente:** un bloque que solo completaba el restablecimiento forzado por un Administrador, y una revisión de la rúbrica que daba los eventos auditados «sin pendientes detectados».
- **Qué estaba mal:** el restablecimiento debe identificar si lo inició el usuario o un Administrador (RF-AUD-05) y la revisión contempla ambos casos. Siguiendo el README solo aparecía `iniciadoPor: Administrador`. La aplicación y sus pruebas sí cubrían los dos; el error estaba en la documentación y en su revisión. La primera verificación desde una base vacía no lo detectó porque comprobó que las cifras coincidieran con lo que el propio README anunciaba.
- **Cómo se detectó:** lo detectó el agente al revisar el clon limpio del commit, mostrando el `valorNuevo` de los registros `RestablecerPassword` y comparándolo con lo que se revisa en la entrega. Se detuvo antes de crear la etiqueta.
- **Corrección:** se agregó el paso 10 y la consulta de ambos registros, y se actualizó el total esperado a 11 (verificado en la sección anterior).

### Hallazgo 10 — El bloque del README fallaba al pegarlo en la terminal

- **Qué se pidió:** un README que pudiera seguirse al pie de la letra.
- **Qué devolvió el agente:** un bloque para pegar que pedía dos contraseñas con `Read-Host`, verificado sustituyendo esas dos líneas y ejecutándolo como archivo.
- **Qué estaba mal:** al pegarlo, `Read-Host` no esperó la respuesta y tomó texto del propio bloque: la contraseña del Administrador quedó como `pletarlo con el código de la cola`. Después hubo respuestas 401, 404 y 400 y las consultas mostraron cero. La forma en que el agente lo verificó no podía detectarlo.
- **Cómo se detectó:** al revisar la rúbrica, el agente señaló que nunca había probado pegar el bloque; el estudiante lo pegó en su terminal y mostró el fallo.
- **Corrección:** el bloque va entre `. {` y `}` y sin líneas vacías, para que PowerShell lo lea completo antes de ejecutar. El agente ejecutó esa versión como archivo y el estudiante la pegó en su terminal: esperó las dos contraseñas, mostró los restablecimientos `Propio` y `Administrador` y terminó con `Estandar: 403`, sin errores en la salida enviada. La base ya tenía registros de pruebas anteriores, así que los totales fueron mayores que los de una base nueva. No se probó en otras terminales.

## 6. Comparación entre un registro de auditoría y un commit de git

**Registro real:** obtenido con `GET /admin/auditoria` durante la verificación del README (usuarios de prueba, base de prueba).

```json
{
  "id": "4e0d0bb9-c3f1-4e64-aae4-29dfe332f7c5",
  "usuarioActorId": "bf2430cb-b0ff-4c4a-95a0-4d9d09651418",
  "accion": "AprobarSolicitud",
  "entidad": "SolicitudPermiso",
  "entidadId": "cedc6ab2-3826-436d-9988-d7e6742f63c7",
  "fecha": "2026-11-30T03:09:45.4139495Z",
  "valorAnterior": { "estado": "Pendiente", "solicitanteId": "1305cccf-556c-4eb1-bbe9-52c445d2073a", "permiso": "directorio.consultar" },
  "valorNuevo": { "estado": "Aplicada", "solicitanteId": "1305cccf-556c-4eb1-bbe9-52c445d2073a", "permiso": "directorio.consultar" }
}
```

**Commit real de este repositorio:** `git cat-file -p 0840f` (los correos se omiten aquí).

```text
tree 3e85ea5b2ab9bc312b530a2092fbdd42ec587491
parent 6b7d4c79c384cf98393d12426aa6834958a6a6e6
author surkyb <correo omitido> 1796008061 -0400
committer surkyb <correo omitido> 1796008061 -0400

Corrige dos errores de concurrencia en aprobaciones y bloqueo por intentos fallidos

Co-Authored-By: Claude Sonnet 5.5 <correo omitido>
```

### Campo por campo

| Pregunta | Registro de auditoría | Commit | Diferencia |
| :--- | :--- | :--- | :--- |
| ¿Cuál es? | `id` = `4e0d0bb9-…` | Hash `0840f1961bb1cbf924f739c8d84a04f90054ef7b` | El `id` no depende del contenido. El hash se calcula con el contenido del commit: si cambia algo, es otro commit. |
| ¿Quién? | `usuarioActorId` = `bf2430cb-…` | `author` y `committer`: `surkyb`, con correo | El actor sale de la sesión autenticada. En git es texto tomado de la configuración; sin firma, como en este commit, no está verificado. Git separa autor y quien registra. |
| ¿Qué hizo? | `accion` = `AprobarSolicitud` | Mensaje: «Corrige dos errores de concurrencia…» | La acción sale de una lista cerrada. El mensaje es libre y puede no describir bien el cambio. |
| ¿Sobre qué? | `entidad` = `SolicitudPermiso`, `entidadId` = `cedc6ab2-…` | `tree 3e85ea5b…` | El registro señala un elemento. El árbol es el proyecto completo; los 6 archivos cambiados no están escritos en el commit, se calculan comparando con el padre. |
| ¿Cuándo? | `fecha` en UTC, reloj del servidor | `1796008061 -0400` en autor y committer (2026-11-29T23:07:41-04:00) | El registro guarda una fecha que pone la aplicación. Git guarda dos, en segundos y con zona, tomadas del equipo y que quien hace el commit puede fijar. |
| **Diff:** ¿cómo estaba antes? | `valorAnterior`: estado `Pendiente` | Lado `-` del diff, calculado contra `parent 6b7d4c79…` | El registro copia los campos elegidos al ocurrir el cambio. El commit no guarda el diff: apunta al anterior y git lo calcula al comparar los dos árboles. |
| **Diff:** ¿cómo quedó? | `valorNuevo`: estado `Aplicada` | Lado `+` del diff, según `tree 3e85ea5b…` | Campos de negocio de un elemento frente a líneas de todos los archivos que cambiaron. |

Fragmento real de `git diff 6b7d4 0840f -- src/WhatAreWeEating.Infrastructure/Services/PermisoService.cs`, junto al cambio que describe el registro:

```diff
-            return new PermisoResultado(ResultadoPermiso.TransicionNoPermitida,
-                "La solicitud ya fue resuelta por otra operación.");
+            return YaResuelta();
```

```text
valorAnterior.estado = "Pendiente"   →   valorNuevo.estado = "Aplicada"
```

### Qué guarda cada uno que el otro no

**Solo el registro de auditoría:** un actor ligado a una sesión autenticada de la aplicación; el tipo de operación como valor cerrado; el elemento afectado, y los valores de negocio antes y después, que permiten filtrar por usuario, entidad, elemento y fecha. Además, la aplicación lo guarda en la misma operación que el cambio.

**Solo el commit:** el enlace con su antecesor, que forma una cadena; un identificador que permite detectar alteraciones; el estado completo de los archivos, con el que se puede reconstruir esa versión; el autor separado de quien registra, y un mensaje libre donde se puede explicar el cambio (aquí, también la coautoría del agente).

**Consecuencia para la inmutabilidad:** los registros no están encadenados. La aplicación impide modificarlos o borrarlos, pero un cambio hecho directamente en SQL Server no se detectaría solo con la tabla. En git, alterar un commit cambia su hash y el de sus descendientes; la historia se puede reescribir, pero se nota al compararla con un hash conocido o con otra copia.

### Por qué la aplicación necesita su propio historial

Git registra cómo cambia el código; no se entera de lo que hacen los usuarios con la aplicación en ejecución. Aprobar una solicitud, desactivar una cuenta o eliminar un documento cambia datos en SQL Server sin generar ningún commit. La tabla de esas entidades solo conserva el estado actual (o parte de la última decisión), y un cambio posterior puede reemplazarlo: un rol cambiado dos veces no deja ver quién lo cambió ni qué valor tuvo en medio. El historial de auditoría conserva cada operación con su actor, su momento y sus valores, y el Administrador la consulta desde la propia aplicación.
