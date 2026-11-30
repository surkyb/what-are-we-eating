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
- Commits en español, en imperativo, un cambio coherente por commit.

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
