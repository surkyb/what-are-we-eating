# What Are We Eating — front

TanStack Start, React, TypeScript y Tailwind CSS. Usa la **API .NET** de este repositorio. El diseño inicial se
generó con Lovable.

## Cómo correrlo

Para usar la aplicación completa basta con `docker compose up --build` desde la raíz del repositorio: el front queda
en `http://localhost:3000` (ver el [README principal](../README.md#contenedor)).

## Desarrollo del front

Hace falta Node.js 24. Con la API levantada (`docker compose up --build db api` en la raíz), en esta carpeta:

```bash
npm ci
npm run dev
```

Abre la dirección que indica Vite (normalmente `http://localhost:8080`).

Si la API usa otra dirección, define `API_URL` antes de `npm run dev`. En PowerShell:

```powershell
$env:API_URL = "http://localhost:5245"; npm run dev
```

El front llama a `/api/...` y el proxy quita ese prefijo, porque la API no configura CORS: en desarrollo
lo hace Vite y en producción el propio servidor del front (`src/lib/proxy-api.ts`). El token de sesión se
guarda en `sessionStorage`.

## Compilación para producción sin Docker

```bash
npm run build:node
npm start
```

Queda en `http://localhost:3000`. `PORT` cambia el puerto y `API_URL` la dirección de la API; las dos se
leen al arrancar, no al compilar. `web/Dockerfile` hace estos mismos pasos.

## Comprobar

```bash
npx tsc --noEmit -p .
npm test
npm run lint
npm run build:node
```

## Cuentas y correos

- El Administrador es el que la API crea con `SEED_ADMIN_EMAIL` y `SEED_ADMIN_PASSWORD` (ver el
  [README principal](../README.md)). Las cuentas registradas desde el front nacen como Estándar.
- La API solo **encola** los correos. Para que se envíen hace falta el procesador de correos con un servidor
  SMTP. Sin él, el enlace de activación y el código de recuperación se consultan en la tabla
  `CorreosEnCola`, como explica el README principal.
- El enlace de activación apunta a la API. Se puede abrir directamente o pegarlo en `/activar` (sirve una
  sola vez). El código de recuperación se escribe en `/restablecer`.

## Cómo provocar cada función

| Pantalla | Rol | Qué probar |
| :--- | :--- | :--- |
| `/registro`, `/activar`, `/recuperar`, `/restablecer` | público | Crear, activar y recuperar una cuenta |
| `/catalogos` | Administrador | Crear una categoría y un ingrediente |
| `/recetas/nueva`, `/mis-recetas` | Estándar | Crear un borrador y enviarlo a revisión |
| `/revision` | Administrador | Publicar, o rechazar con motivo |
| `/despensa`, `/preparables` | Estándar | Guardar ingredientes; pedir el permiso y ver qué se puede preparar |
| `/permisos` | ambos | Pedir un permiso; el Administrador aprueba o rechaza (no el suyo) |
| `/directorio` | ambos | Requiere el permiso `directorio.consultar` |
| `/notificaciones` | ambos | Marcar como leída y cambiar la preferencia de correo |
| `/documentos` | ambos | Subir, descargar y eliminar (máximo 10 MB) |
| `/usuarios`, `/correos`, `/auditoria` | Administrador | Gestionar cuentas, ver la cola y el historial |
| `/reportes` | ambos | Filtrar por fechas; el Estándar solo ve lo suyo |
| `/sugerencias` | ambos | Requiere `OPENWEATHER_API_KEY` válida en la API; sin ella, muestra el rechazo |

## Cómo provocar los casos de error

| Caso | Cómo | Qué se ve |
| :--- | :--- | :--- |
| La API no responde con la sesión abierta | Detener la API y recargar | «No pudimos abrir tu sesión», con «Reintentar» y «Salir en este equipo» |
| La sesión ya no sirve | Desactivar la cuenta desde otra sesión y navegar | Vuelve a `/ingresar` con el aviso, y al entrar regresa a la pantalla pedida |
| Cantidad que no cabe | En una receta o en la despensa, escribir `1000000000000` o `0.001` | La API la rechaza con 400 y se muestra el motivo |
| Rechazar sin querer | En `/revision` o `/permisos`, escribir el motivo y pulsar «Rechazar» | Pide confirmar antes de enviar; Escape cancela |

## Viktor, el asistente de cocina

La persona con rol Estándar ve el botón **Viktor** abajo a la derecha en todas las pantallas; el Administrador no (la API le responde 403). La interfaz está en `src/components/viktor/` y la conexión con la API en `src/functions/asistente.functions.ts`.

- Cada mensaje llama a `POST /asistente/consultar`; la API no guarda historial, así que cada consulta es independiente.
- Si la API propone un cambio, aparece con un botón **Aplicar**. Hasta pulsarlo no se guarda nada. Solo se aplican dos formas exactas: guardar una cantidad en la despensa (`PUT /despensa/ingredientes/{id}`) y enviar una receta a revisión (`POST /recetas/{id}/enviar-a-revision`); cualquier otra propuesta se rechaza en el front.
- Los errores de la API se muestran tal cual: límite de consultas (429) o servicio no disponible por falta de clave (503).
- Para provocarlo sin una clave de Gemini, las pruebas (`src/test/viktor.test.tsx`) simulan las respuestas. Con la API del asistente levantada y una clave real, entra con una cuenta Estándar, abre Viktor y pide «déjame 200 g de arroz en la despensa».
