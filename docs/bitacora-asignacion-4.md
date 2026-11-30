# Bitácora de delegación — Asignación 4 (historial de auditoría)

Programación III · ITLA · 2026-C-3. Rama de trabajo: `feat/asignacion-4`. Punto de partida: tag `asignacion-3` (`6c2b4`).

El texto de esta bitácora lo redacta el agente (Claude Code) durante el trabajo. Las frases entre comillas reproducen literalmente fragmentos de mensajes que el estudiante envió durante el trabajo; lo demás son resúmenes. Cada verificación indica quién la ejecutó.

## 1. Instrucciones de delegación

1. **Inspección sin cambios.** Pedí inspeccionar el repositorio antes de escribir código y entregar un diagnóstico. Establecí que el agente explica alternativas y riesgos, que las decisiones de diseño son mías y que no modifica archivos sin mi autorización.
2. **Base de la rama.** Sobre usar `6c2b4`: «no quiero confirmarla sin revisar qué contiene y comprobar que corresponde al estado final de la asignación anterior». Después pedí un diagnóstico de las ramas para integrar la Asignación 3 en `main`, y lo replanteé: «no quiero hacer merges innecesarios. La Asignación 4 necesita las funcionalidades anteriores del proyecto, pero no necesariamente que todas las ramas estén fusionadas en main». Pedí comparar el tag `asignacion-3` con la rama actual y continuar sin merges si no faltaba nada.
3. **Decisiones de diseño.** Pedí las alternativas con ejemplos de las entidades y operaciones del proyecto, con la recomendación del agente, sus limitaciones y lo que tendría que defender.
4. **Condiciones para implementar** (sección 3): revisar los cambios de cada etapa antes de su commit y confirmar que sus pruebas pasan; no crear el tag ni hacer push sin mi autorización expresa; conservar los archivos sin seguimiento y los cambios existentes; no eliminar volúmenes de Docker; no agregar decisiones que no sean necesarias para cumplir los requisitos.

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

### Etapa 1 — Modelo, registro y protección (revisión del estudiante en curso)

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
- Todavía no consta su revisión técnica del código y de las pruebas, ni que haya ejecutado la suite.

## 5. Hallazgos sobre el trabajo del agente

### Hallazgo 1 — La propuesta de valores no contemplaba al usuario nunca activado

- **Qué se pidió:** las alternativas para representar el valor anterior y el nuevo con las entidades reales del proyecto.
- **Qué devolvió el agente:** una tabla que representaba la desactivación como `activo: true` → `activo: false`.
- **Qué estaba mal:** un usuario nunca activado ya tiene `Activo = false`. Al desactivarlo, `activo` no cambia, pero `UsuarioAdminService.DesactivarAsync` llena `FechaActivacion`, y eso impide que se active por el flujo público. El registro propuesto habría mostrado una operación sin cambio.
- **Cómo se detectó:** lo detectó el propio agente al releer el código y su propuesta, antes de implementar. No lo detectó el estudiante.
- **Corrección:** propuso registrar `estadoCuenta`, derivado de `Activo` y `FechaActivacion` (decisión A). Corrigió el diseño; todavía no hay código ni prueba de este caso.
