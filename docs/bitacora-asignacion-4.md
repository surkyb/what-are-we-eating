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
| E | `Eliminado` detecta dos eliminaciones simultáneas de un documento (la que pierde recibe 404). Los usuarios llevan una versión que cambia con rol, activación, desactivación y reactivación (conflicto: 409) | El riesgo se identificó leyendo el código; no se ha reproducido |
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
- No consta su revisión técnica del código y de las pruebas, ni que haya ejecutado la suite.

### Etapa 2 — Solicitudes y documentos (pendiente de revisión del estudiante; sin commit)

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

### Mejora — Aviso cuando no se puede borrar un archivo (pendiente de revisión del estudiante; sin commit)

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

## 5. Hallazgos sobre el trabajo del agente

### Hallazgo 1 — La propuesta de valores no contemplaba al usuario nunca activado

- **Qué se pidió:** las alternativas para representar el valor anterior y el nuevo con las entidades reales del proyecto.
- **Qué devolvió el agente:** una tabla que representaba la desactivación como `activo: true` → `activo: false`.
- **Qué estaba mal:** un usuario nunca activado ya tiene `Activo = false`. Al desactivarlo, `activo` no cambia, pero `UsuarioAdminService.DesactivarAsync` llena `FechaActivacion`, y eso impide que se active por el flujo público. El registro propuesto habría mostrado una operación sin cambio.
- **Cómo se detectó:** lo detectó el propio agente al releer el código y su propuesta, antes de implementar. No lo detectó el estudiante.
- **Corrección:** propuso registrar `estadoCuenta`, derivado de `Activo` y `FechaActivacion` (decisión A). Corrigió el diseño; todavía no hay código ni prueba de este caso.

### Hallazgo 2 — El paquete propuesto traía una dependencia vulnerable

- **Qué devolvió el agente:** en la decisión F propuso `Microsoft.EntityFrameworkCore.Sqlite` sin advertir sobre sus dependencias.
- **Qué estaba mal:** la versión 10.0.8 trae `SQLitePCLRaw.lib.e_sqlite3` 2.1.11, con una vulnerabilidad de gravedad alta conocida (GHSA-2m69-gcr7-jv3q).
- **Cómo se detectó:** aviso `NU1903` al agregar el paquete y al compilar.
- **Corrección:** el agente fijó `SQLitePCLRaw.lib.e_sqlite3` 2.1.14 en el proyecto de pruebas. La compilación completa volvió a 0 advertencias.
