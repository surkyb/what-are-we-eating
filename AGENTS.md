# AGENTS.md — contexto para el agente

Este archivo lo lee el agente antes de tocar el repositorio. Si algo de aquí contradice una instrucción puntual de la conversación, pregunta antes de actuar.

## Propósito del proyecto

**WhatAreWeEating**: sistema de gestión y planificación de recetas (Programación III · ITLA · 2026-C-3). Cada usuario guarda los ingredientes de su despensa y consulta qué recetas puede preparar. Tiene un **Core** transversal (control de acceso, permisos, documentos, notificaciones, reportes), un **módulo de negocio** de recetas con máquina de estados (`Borrador → EnRevision → Publicada/Rechazada → Archivada`, ver `docs/maquina-de-estados.md`) y una **API Web** host. Roles: `Administrador` y `Estandar`.

## Lenguaje y framework

- C# / .NET 10, ASP.NET Core Minimal APIs, Entity Framework Core 10 con SQL Server, JWT con sesión validada en base de datos.
- Pruebas: xUnit sobre base en memoria (sin SQL Server ni API).
- Todo corre en contenedores con Docker Compose.

## Estructura y reglas de dependencia

| Proyecto | Qué contiene |
| :--- | :--- |
| `src/WhatAreWeEating.Core` | Entidades, enums, interfaces y reglas transversales. **No referencia a ningún otro proyecto** (RD-03). |
| `src/WhatAreWeEating.Recetas` | Módulo de negocio. Referencia solo Core. |
| `src/WhatAreWeEating.Infrastructure` | `AppDbContext`, `Configurations/`, `Migrations/`, implementación de los servicios, DI. |
| `src/WhatAreWeEating.Api` | Endpoints, autenticación, Swagger. La autorización por rol vive solo en `Auth/PoliciesCatalogo.cs`. |
| `src/WhatAreWeEating.MailWorker` | Consola independiente que envía por SMTP los correos de la cola y termina. |
| `tests/WhatAreWeEating.Tests` | Suite xUnit. |
| `web/` | Front web (TanStack Start, React). Habla solo con la API por HTTP; sus reglas están en `web/AGENTS.md`. Se comprueba desde `web/` con `npm test`, `npm run lint` y `npx tsc --noEmit -p .`. |

## Cómo correrlo

```bash
cp .env.example .env          # PowerShell: Copy-Item .env.example .env
docker compose up --build     # API en http://localhost:5228, Swagger en /swagger
docker compose --profile correo up --build   # además levanta el MailWorker
```

## Cómo probarlo

```bash
dotnet test WhatAreWeEating.slnx
```

Debe terminar con `Con error: 0`. Ejecútalo antes de dar por terminada cualquier tarea. Compilar: `dotnet build WhatAreWeEating.slnx`.

## Convenciones de código

- Nombres de dominio, mensajes de error y comentarios en **español**; identificadores de infraestructura (`AppDbContext`, `DbSet`) como ya están.
- Una clase de configuración por entidad en `Infrastructure/Configurations/`; todo cambio de modelo trae su migración (`dotnet ef migrations add <Nombre> --project src/WhatAreWeEating.Infrastructure --startup-project src/WhatAreWeEating.Api`).
- Cada endpoint declara su operación con `.RequiereOperacion(PoliciesCatalogo.Operaciones.X)` y cada operación aparece en `RolesPorOperacion`. No se escriben roles sueltos en los endpoints.
- La autorización se decide también en el servidor/servicio, no solo en el endpoint (RD-06). Un usuario nunca accede a datos de otro por un id que adivine.
- Entradas inválidas dan un rechazo controlado (400/403/404/409), nunca un 500 (RD-07). Respuestas de error con `MensajeResponse`.
- Los correos **solo se encolan** en `CorreosEnCola`; jamás se envían dentro de la operación que los origina.
- Las reglas de las entidades (transiciones, condiciones) viven en la entidad, no en los endpoints.
- Cada prueba nueva lleva `// Preparar`, `// Actuar`, `// Verificar`, comprueba un solo comportamiento y su nombre dice cuál.
- Toda comprobación «leer y luego escribir» debe seguir siendo correcta con dos ejecuciones simultáneas: token de concurrencia, índice único o reserva guardada **antes** del efecto externo, y el conflicto se traduce a 409 (nunca 500 ni doble efecto).
- Un token de concurrencia solo sirve si cambia con cada escritura que otro haya podido hacer: un campo que vuelve a su valor anterior (una reserva que se libera) no detecta nada. Se prueba también el orden en que la otra ejecución termina por completo entre la lectura y el guardado, y cada token tiene una prueba que falla si se quita.
- Todo texto de entrada que va a una columna con largo máximo se valida en la entidad con la misma constante que usa su configuración. La base en memoria no valida largos ni índices: que las pruebas pasen no lo demuestra.
- Las fechas se guardan y se devuelven en UTC; la conversión es global (`AppDbContext.ConfigureConventions`), no por endpoint.
- Un reporte sobre decisiones no puede depender solo del estado actual si una transición posterior puede borrar la decisión.
- Un parámetro de valores cerrados (un estado, un tipo) se valida contra la lista de nombres permitidos y se prueba con números y listas separadas por comas: `Enum.TryParse` los acepta. El texto se convierte solo después de encontrarlo en la lista, y la prueba ejecuta el manejador real que recibe el parámetro (hallazgo H7).
- Commits en español, en imperativo, un cambio coherente por commit. Se comitea solo después de ver la suite en verde.

## Restricciones — lo que el agente NO puede hacer

1. **Nunca escribir credenciales, claves, contraseñas ni cadenas de conexión con credenciales** en el código, `appsettings*.json`, `docker-compose.yml`, `Dockerfile`, README, pruebas ni mensajes de commit. Todo secreto llega por variable de entorno (RD-10).
2. **Nunca leer, abrir, imprimir ni modificar el archivo `.env`** (ni `.env.*` salvo `.env.example`). Si necesita una variable nueva, la agrega a `.env.example` con un valor de ejemplo falso.
3. No editar ni borrar migraciones ya existentes en `Migrations/`: solo agregar nuevas.
4. No modificar `PoliciesCatalogo.cs` más que para **agregar** operaciones nuevas; no cambiar el rol de operaciones existentes.
5. No cambiar el comportamiento ni el contrato HTTP de lo construido hasta la Práctica 4 (registro, sesión, recuperación, permisos, recetas, documentos, clima). Las pruebas existentes deben seguir pasando sin debilitarlas.
6. No borrar volúmenes ni datos (`docker compose down -v` queda fuera) ni reescribir el historial de git (`push --force`, `reset --hard`, `rebase`).
7. No agregar dependencias NuGet sin avisar y justificarlo.
8. Los tags `practica-*` no se mueven ni se borran.

## Definición de terminado

Compila sin errores, `dotnet test WhatAreWeEating.slnx` pasa, el README documenta cómo provocar lo nuevo y se cumplen los criterios de `docs/criterios-notificaciones-reportes.md`.

Antes de dar por terminada una funcionalidad se prueba además contra SQL Server en contenedor, provocando: dos peticiones simultáneas sobre el mismo registro, dos procesos de fondo a la vez, entradas más largas que su columna y el historial completo de la máquina de estados antes de leer un reporte. Los criterios que escriba el agente no se usan hasta que el estudiante los revise.
