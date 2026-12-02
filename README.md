# WhatAreWeEating

Sistema de gestión y planificación de recetas — Programación III · ITLA · 2026-C-3.

Permite gestionar y organizar un catálogo de recetas, registrar los ingredientes disponibles en la despensa de cada usuario y determinar qué recetas se pueden preparar con lo que hay disponible. Construido con .NET 10, Entity Framework Core y SQL Server, dividido en un **Core** transversal (control de acceso, permisos, documentos, notificaciones, reportes, auditoría), un **módulo de negocio** de recetas independiente, una **API Web** host y un **front web** (carpeta `web/`).

## Estructura del repositorio

```
WhatAreWeEating.slnx
web/                                # Front web (TanStack Start, React); usa solo la API. Ver web/README.md
docs/                               # Bitácoras, máquina de estados y verificación de requisitos
src/
├── WhatAreWeEating.Api             # Host Web API, autenticación JWT, endpoints, Swagger
├── WhatAreWeEating.Core            # Piezas transversales (no referencia a ningún otro proyecto, RD-03)
├── WhatAreWeEating.Recetas         # Dominio de negocio: recetas, ingredientes, despensa, máquina de estados
├── WhatAreWeEating.Infrastructure  # AppDbContext, Configurations/, Migrations/, servicios, DI
└── WhatAreWeEating.MailWorker      # Consola independiente: envía los correos en cola por SMTP
tests/
└── WhatAreWeEating.Tests           # Pruebas (xUnit): Core, máquina de estados e integración de servicios sobre base en memoria; sin SQL Server ni API
```

Reglas de dependencia: Core no referencia a nadie; Recetas referencia Core; Infrastructure referencia Core y Recetas; Api y MailWorker referencian lo que necesitan.

## Contenedor

Todo el proyecto (front web, API, SQL Server y los archivos de los documentos) corre en contenedores. Lo único que hay que tener instalado es **Docker** (Docker Desktop o Docker Engine con el plugin Compose).

1. **Clonar y preparar la configuración** (único paso previo; `.env` no se versiona):
   ```bash
   git clone https://github.com/surkyb/what-are-we-eating.git WhatAreWeEating
   cd WhatAreWeEating
   cp .env.example .env
   ```
   En PowerShell: `Copy-Item .env.example .env`. El archivo `.env.example` ya trae valores de ejemplo para todas las variables y el proyecto levanta con ellos; para probar el clima real, escribe tu clave en `OPENWEATHER_API_KEY` (ver [API externa](#api-externa)).

2. **Levantar el proyecto** (construye las imágenes, crea la base, aplica las migraciones y siembra el Administrador, sin ningún paso manual):
   ```bash
   docker compose up --build
   ```

3. **Direcciones donde responde:**
   - **La aplicación:** **http://localhost:3000** (el puerto sale de `WEB_PORT` en `.env`; si falta, es 3000).
   - **La API:** **http://localhost:5228** (`APP_PORT`). Comprobación: `http://localhost:5228/` devuelve `status = Healthy`. Swagger está en **http://localhost:5228/swagger**.

   La primera vez, la base tarda en estar lista: si la aplicación muestra «No se pudo conectar con la API», espera unos segundos y reintenta.

4. **Detener el proyecto:**
   ```bash
   docker compose down
   ```
   Sin `-v`, conserva los datos (ver más abajo). **`docker compose down -v` borra los volúmenes y con ellos todos los datos y documentos.**

Solo el front y la API publican un puerto; SQL Server no es accesible desde fuera de la composición y la API lo encuentra por su nombre de servicio (`db`), no por `localhost`. El front reenvía `/api/...` a la API por la red interna (`http://api:8080`), así que la API no necesita CORS.

**Usuario administrador de ejemplo** (sembrado desde `.env`): `admin@whatareweeating.test` con la contraseña de `SEED_ADMIN_PASSWORD` (`Admin12345` en el ejemplo).

### Primer recorrido en la aplicación

Con `SEED_DEMO_DATA=false`, una instalación nueva empieza sin categorías, ingredientes ni recetas. El `.env.example` trae `true`, así que al copiarlo la aplicación arranca con datos de demostración.

**Datos de demostración:** con `SEED_DEMO_DATA=true` (el valor de `.env.example`) en `.env` al hacer `docker compose up`, al arrancar la API carga 5 categorías, 17 ingredientes y 9 recetas publicadas, y escribe en su registro `Siembra: datos de demostración cargados`. Con eso puedes saltarte la creación del catálogo del paso 1 y explorar las recetas, guardar la despensa y probar las sugerencias.

- Solo se cargan si la base **no tiene ninguna categoría, ingrediente ni receta**; si ya tiene datos, no cambia nada.
- Las recetas figuran como de «Cocina de demostración», una cuenta inactiva con la que no se puede iniciar sesión. Aparece en la lista de usuarios y sus recetas cuentan en los reportes del Administrador.
- Pasar la variable a `false` después no borra lo ya cargado.
- **Para empezar sin ellos,** escribe `SEED_DEMO_DATA=false` en `.env` antes del primer `docker compose up`. Las comprobaciones detalladas de más abajo suponen una base **sin** estos datos.

1. En **http://localhost:3000** entra con el Administrador de ejemplo, abre **Catálogos** (está en el menú **Más**, o en el botón ☰ si la ventana es angosta) y crea al menos una categoría y un ingrediente.
2. Cierra la sesión y crea una cuenta en **Crear una cuenta** (nace con rol Estándar).
3. Para activarla sin un servidor de correo, lee el correo de la cola (cambia la dirección por la que registraste):
   ```bash
   docker compose exec -T db sqlcmd -C -S localhost -d WhatAreWeEating -y 0 -Q "SELECT TOP 1 Cuerpo FROM CorreosEnCola WHERE Destinatario='ana@example.com' ORDER BY FechaCreacion DESC"
   ```
   Copia el enlace y ábrelo (responde la API con la confirmación) o pégalo en **http://localhost:3000/activar**. Sirve una sola vez.
4. Entra con esa cuenta, crea una receta y envíala a revisión desde **Mis recetas**.
5. Con el Administrador, publícala o recházala en **Revisión**.

Para recuperar una contraseña, el código sale de la misma consulta y se escribe en **/restablecer**. Las demás funciones, pantalla por pantalla, están en [web/README.md](web/README.md#cómo-provocar-cada-función).

### Los datos sobreviven

| Volumen | Contiene |
| :--- | :--- |
| `archivos-documentos` (montado en `/data/documentos` de la API) | Los archivos subidos (RF-DOC-05). Fuera de la imagen. |
| `datos-db` (montado en `/var/opt/mssql` de SQL Server) | Usuarios, sesiones, solicitudes, recetas y los registros de documentos (RD-09). |

Prueba: sube un documento (ver [Documentos](#documentos)), ejecuta `docker compose down`, vuelve a levantar con `docker compose up`, y el documento sigue en `GET /documentos` y se descarga; el usuario sigue iniciando sesión.

### Activación por correo dentro del contenedor

El registro solo **encola** el correo de activación; el envío real lo hace el MailWorker. Hay dos maneras:

- **Leer el token de la cola** (no necesita SMTP). Desde la carpeta del repositorio, con el proyecto levantado; reemplaza el correo del ejemplo. Funciona igual en bash y en PowerShell:
  ```bash
  docker compose exec -T db sqlcmd -C -S localhost -d WhatAreWeEating -y 0 -Q "SELECT TOP 1 Cuerpo FROM CorreosEnCola WHERE Destinatario='ana@example.com' ORDER BY FechaCreacion DESC"
  ```
  El cuerpo trae el enlace `.../auth/activar?token=<TOKEN>`; úsalo tal cual (ver la sección 1 de «Cómo provocar cada criterio»). El código de recuperación de contraseña sale de la misma consulta.
- **Enviar los correos de verdad:** completa las variables `SMTP_*` de `.env` y levanta con el perfil del worker, que procesa la cola cada 15 segundos:
  ```bash
  docker compose --profile correo up --build
  ```

### Prueba rápida de los seis frentes (contenedor levantado)

Sirve en bash (Git Bash, WSL, macOS o Linux). Todo es contra `http://localhost:5228`; sin `curl`, el mismo recorrido se hace en `http://localhost:5228/swagger` (login, botón **Authorize** y pegar el token). Los correos no se envían (ver «Activación por correo»): el token y el código se leen de la cola con este comando, que se reutiliza abajo cambiando el correo:

```bash
cola() { docker compose exec -T db sqlcmd -C -S localhost -d WhatAreWeEating -y 0 -Q "SELECT TOP 1 Cuerpo FROM CorreosEnCola WHERE Destinatario='$1' ORDER BY FechaCreacion DESC"; }
A=http://localhost:5228; J="Content-Type: application/json"
login() { curl -s $A/auth/login -H "$J" -d "{\"correo\":\"$1\",\"password\":\"$2\"}" | sed 's/.*"token":"\([^"]*\)".*/\1/'; }
```

1. **Registro con activación por correo.** Registra, lee el correo y abre el enlace (o pega el token):
   ```bash
   curl -s $A/auth/registro -H "$J" -d '{"nombre":"Ana","correo":"ana@example.com","password":"Clave12345"}'   # 201
   cola ana@example.com                      # trae http://localhost:5228/auth/activar?token=<TOKEN>
   curl -s "$A/auth/activar?token=<TOKEN>"   # 200: cuenta activa
   ```
2. **Inicio y cierre de sesión:**
   ```bash
   TA=$(login ana@example.com Clave12345)
   curl -s -o /dev/null -w "%{http_code}\n" $A/auth/me -H "Authorization: Bearer $TA"                  # 200
   curl -s -o /dev/null -w "%{http_code}\n" -X POST $A/auth/logout -H "Authorization: Bearer $TA"      # 200
   curl -s -o /dev/null -w "%{http_code}\n" $A/auth/me -H "Authorization: Bearer $TA"                  # 401: la sesión se cerró
   ```
3. **Rechazo a un Estándar en una operación de Administrador:**
   ```bash
   TA=$(login ana@example.com Clave12345)
   curl -s -o /dev/null -w "%{http_code}\n" $A/admin/usuarios -H "Authorization: Bearer $TA"           # 403
   ```
4. **Recuperación de contraseña** (el código es la línea que sigue a «Tu código de recuperación es:» en el cuerpo del correo):
   ```bash
   curl -s $A/auth/recuperar -H "$J" -d '{"correo":"ana@example.com"}'                                  # 200
   cola ana@example.com
   curl -s $A/auth/restablecer -H "$J" -d '{"codigo":"<CODIGO>","passwordNueva":"Nueva12345"}'          # 200
   login ana@example.com Nueva12345 | head -c 20; echo                                                  # la contraseña nueva entra
   ```
5. **Gestión de permisos** (el Administrador sembrado es `admin@whatareweeating.test` / `Admin12345` del ejemplo):
   ```bash
   TA=$(login ana@example.com Nueva12345); TAD=$(login admin@whatareweeating.test Admin12345)
   curl -s $A/permisos/solicitudes -H "$J" -H "Authorization: Bearer $TA" -d '{"permiso":"directorio.consultar"}'   # 201 Pendiente; copie el "id" como <ID>
   curl -s -o /dev/null -w "%{http_code}\n" -X POST $A/permisos/solicitudes/<ID>/aprobar -H "Authorization: Bearer $TAD"   # 200 Aplicada
   curl -s -o /dev/null -w "%{http_code}\n" -X POST $A/permisos/solicitudes/<ID>/aprobar -H "Authorization: Bearer $TAD"   # 409: aprobar dos veces no está en la tabla
   # Rechazar: la nueva solicitud usa el otro permiso (repetir directorio.consultar daría 409 porque Ana ya lo tiene)
   curl -s $A/permisos/solicitudes -H "$J" -H "Authorization: Bearer $TA" -d '{"permiso":"recetas.consultar-preparables"}'   # 201 Pendiente; copie el nuevo "id" como <ID2>
   curl -s -o /dev/null -w "%{http_code}\n" -X POST $A/permisos/solicitudes/<ID2>/rechazar -H "$J" -H "Authorization: Bearer $TAD" -d '{"motivo":"no procede"}'   # 200 Rechazada
   curl -s -o /dev/null -w "%{http_code}\n" -X POST $A/permisos/solicitudes/<ID2>/aprobar -H "Authorization: Bearer $TAD"   # 409: de Rechazada no se sale
   ```
6. **Módulo de negocio (recetas):** una operación válida y la transición prohibida `Borrador → Publicada`:
   ```bash
   CAT=$(curl -s $A/categorias -H "$J" -H "Authorization: Bearer $TAD" -d '{"nombre":"Sopas"}' | sed 's/.*"id":"\([^"]*\)".*/\1/')
   ING=$(curl -s $A/ingredientes -H "$J" -H "Authorization: Bearer $TAD" -d '{"nombre":"Pollo","unidadBase":"g"}' | sed 's/.*"id":"\([^"]*\)".*/\1/')
   R=$(curl -s $A/recetas -H "$J" -H "Authorization: Bearer $TA" -d "{\"nombre\":\"Sopa de pollo\",\"instrucciones\":\"Hervir\",\"categoriaId\":\"$CAT\",\"ingredientes\":[{\"ingredienteId\":\"$ING\",\"cantidad\":200,\"unidad\":\"g\"}]}" | sed 's/.*"id":"\([^"]*\)".*/\1/')
   curl -s -o /dev/null -w "%{http_code}\n" -X POST $A/recetas/$R/publicar -H "Authorization: Bearer $TAD"            # 409: prohibida desde Borrador
   curl -s -o /dev/null -w "%{http_code}\n" -X POST $A/recetas/$R/enviar-a-revision -H "Authorization: Bearer $TA"   # 200: operación válida
   curl -s -o /dev/null -w "%{http_code}\n" -X POST $A/recetas/$R/publicar -H "Authorization: Bearer $TAD"            # 200
   ```

### Documentos

Todas las operaciones exigen sesión (`Authorization: Bearer <token>` de `POST /auth/login`).

| Operación | Requisito | Detalle |
| :--- | :--- | :--- |
| `POST /documentos` (multipart, campo `archivo`) | RF-DOC-01 | 201 con id, nombre, tipo, tamaño, fecha y propietario. Sin archivo o vacío: 400. Más de 10 MB: 413. |
| `GET /documentos` | RF-DOC-02 | Los propios (el Administrador ve los de todos). Nunca los eliminados. |
| `GET /documentos/{id}/descargar` | RF-DOC-03 | Solo el dueño o un Administrador; otro usuario: 403. |
| `DELETE /documentos/{id}` | RF-DOC-04 | Eliminación lógica: deja de listarse (y de descargarse) pero el registro y el archivo siguen en el almacenamiento. |

```bash
curl -X POST http://localhost:5228/documentos -H "Authorization: Bearer $TOKEN" -F "archivo=@menu.pdf"
curl http://localhost:5228/documentos -H "Authorization: Bearer $TOKEN"
curl -OJ http://localhost:5228/documentos/<id>/descargar -H "Authorization: Bearer $TOKEN"
curl -X DELETE http://localhost:5228/documentos/<id> -H "Authorization: Bearer $TOKEN"
```

**En PowerShell** (Windows) escribe `curl.exe`, no `curl` (en PowerShell `curl` es otro comando):

```powershell
$A = "http://localhost:5228"
$TOKEN = (Invoke-RestMethod "$A/auth/login" -Method Post -ContentType 'application/json' -Body '{"correo":"admin@whatareweeating.test","password":"Admin12345"}').token
curl.exe -X POST "$A/documentos" -H "Authorization: Bearer $TOKEN" -F "archivo=@menu.pdf"
Invoke-RestMethod "$A/documentos" -Headers @{ Authorization = "Bearer $TOKEN" }
curl.exe -OJ "$A/documentos/<id>/descargar" -H "Authorization: Bearer $TOKEN"
curl.exe -X DELETE "$A/documentos/<id>" -H "Authorization: Bearer $TOKEN"
```

También puedes usar **Swagger** (`http://localhost:5228/swagger`): `POST /auth/login`, **Authorize** con el token, y `POST /documentos` muestra un selector para el campo `archivo`.

La autorización se decide en `DocumentoService` (servidor), no solo en el endpoint (RD-06). Un archivo ausente o vacío da un 400 controlado (RD-07).

## Límites de las cantidades

Las cantidades de recetas y despensa se guardan en columnas `decimal(10,2)`. La API responde **400** si una cantidad pasa de `99999999.99` o trae más de dos decimales; antes respondía 500 en el primer caso y redondeaba en silencio en el segundo (`0.001` quedaba en `0`).

Para provocarlo, con una sesión iniciada, envía `PUT /despensa/ingredientes/{id}` con `{"cantidad": 1000000000000, "unidad": "g"}` y después con `{"cantidad": 0.001, "unidad": "g"}`: ambas responden 400. En `POST /recetas` se aplica la misma regla a cada ingrediente.

## Otros rechazos controlados

| Caso | Respuesta | Antes | Cómo provocarlo |
| :--- | :--- | :--- | :--- |
| Guardados simultáneos en la despensa que crean el mismo registro | Uno se guarda y los que chocan reciben **409**; basta con repetirlos | 500 | Con un usuario sin ese ingrediente en su despensa, envía a la vez varios `PUT /despensa/ingredientes/{id}` (bloque de abajo). |
| `POST /recetas` con un elemento vacío en la lista de ingredientes | **400** | 500 | Envía `"ingredientes": [null]`. |
| Correo con alguno de estos caracteres: `< > ( ) [ ] , ; : " \` | **400** | Se aceptaba el registro | `POST /auth/registro` con `"correo": "x<otro@example.com>"`. La misma validación se aplica al reenviar la activación, al pedir la recuperación de contraseña y al correo del administrador inicial. |

Para los guardados simultáneos, en PowerShell. Antes asigna a `$TOKEN` el token de una sesión de rol `Estandar` (la despensa no admite al Administrador) y a `$ID` el id de un ingrediente que no esté en esa despensa:

```powershell
$cuerpo = New-TemporaryFile; '{"cantidad": 1, "unidad": "g"}' | Set-Content $cuerpo -Encoding ascii
curl.exe --parallel --parallel-immediate -s -o NUL -w "%{http_code}\n" -X PUT -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" --data-binary "@$cuerpo" "http://localhost:5228/despensa/ingredientes/$($ID)?intento=[1-8]"
```

Que aparezca el 409 depende de que las peticiones coincidan; con el ingrediente ya guardado todas responden 200.

## Notificaciones

Todas las operaciones exigen sesión (`Authorization: Bearer <token>`); sin ella responden 401. Cada notificación se entrega por **dos canales**: dentro del sistema (`GET /notificaciones`) y por **correo**, que solo se **encola** en `CorreosEnCola` (nunca se envía dentro de la operación que la origina, así que la operación termina bien aunque el servidor de correo esté caído). Los criterios comprobables están en [docs/criterios-notificaciones-reportes.md](docs/criterios-notificaciones-reportes.md).

| Operación | Requisito | Detalle |
| :--- | :--- | :--- |
| `GET /notificaciones[?soloNoLeidas=true]` | RF-NOT-04 | Solo las propias, con `leida`. |
| `POST /notificaciones/{id}/leer` | RF-NOT-05 | 200 si es propia; **403** si es de otro usuario; 404 si no existe. |
| `GET` / `PUT /notificaciones/preferencias` | RF-NOT-07 | `{"correoActivo": false}` apaga el correo; la notificación interna se mantiene. Activo por defecto. |
| `GET /admin/correos[?estado=Pendiente\|Enviado\|Fallido]` | RF-NOT-11 | Solo Administrador (Estándar: 403). Estado, intentos, fechas y último error de cada correo. `estado` admite solo esos tres nombres (sin distinguir mayúsculas); cualquier otro valor, incluidos números y listas con comas, responde **400**. |

### Eventos que generan notificaciones

| Evento | Quién la recibe | Requisito |
| :--- | :--- | :--- |
| Un usuario crea una solicitud de permiso | Cada Administrador **activo** (no el solicitante ni ningún Estándar) | RF-NOT-01 |
| Un Administrador aprueba o rechaza la solicitud | El solicitante, con el resultado y, si fue rechazada, el motivo | RF-NOT-02 |
| **Evento del negocio:** una receta pasa a `EnRevision` | Cada Administrador activo | RF-NOT-03 |
| **Evento del negocio:** una receta pasa a `Publicada` o `Rechazada` | Su autor (con el motivo si fue rechazada) | RF-NOT-03 |

Cómo provocarlos, con el contenedor levantado. El bloque no depende de la prueba rápida (usa un usuario propio, `nora@example.com`); solo necesita sus funciones `cola`, `login`, `A` y `J`. Se ejecuta de arriba hacia abajo, en la misma terminal.

**Preparación** (registre y active a Nora):

```bash
curl -s $A/auth/registro -H "$J" -d '{"nombre":"Nora","correo":"nora@example.com","password":"Clave12345"}'
cola nora@example.com                      # copie el token del enlace como <TOKEN>
curl -s "$A/auth/activar?token=<TOKEN>"
```

```bash
TN=$(login nora@example.com Clave12345); TAD=$(login admin@whatareweeating.test Admin12345)
id() { sed 's/^[^{]*{"id":"\([^"]*\)".*/\1/'; }          # primer "id" de la respuesta
encolados() { docker compose exec -T db sqlcmd -C -S localhost -d WhatAreWeEating -h -1 -W -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM CorreosEnCola WHERE Destinatario='nora@example.com'"; }
```

**RF-NOT-01 y 02, solicitudes de permiso:**

```bash
S=$(curl -s $A/permisos/solicitudes -H "$J" -H "Authorization: Bearer $TN" -d '{"permiso":"directorio.consultar"}' | id)
curl -s $A/notificaciones -H "Authorization: Bearer $TAD"        # SolicitudPermisoCreada, "leida":false
curl -s $A/notificaciones -H "Authorization: Bearer $TN"; echo   # []: quien solicita no la recibe
curl -s -X POST $A/permisos/solicitudes/$S/rechazar -H "$J" -H "Authorization: Bearer $TAD" -d '{"motivo":"no procede"}'
curl -s $A/notificaciones -H "Authorization: Bearer $TN"         # SolicitudPermisoRechazada, "...Motivo: no procede"
encolados                                                        # además de la interna, hay correo en cola (RF-NOT-06)
```

Para ver el resultado «aprobada», cree otra solicitud igual y use `POST /permisos/solicitudes/<ID>/aprobar`.

**RF-NOT-04 y 05, leídas y notificaciones ajenas:**

```bash
N=$(curl -s $A/notificaciones -H "Authorization: Bearer $TAD" | id)     # la más reciente del Administrador
curl -s -o /dev/null -w "%{http_code}\n" -X POST $A/notificaciones/$N/leer -H "Authorization: Bearer $TN"    # 403: es de otro usuario
curl -s -o /dev/null -w "%{http_code}\n" -X POST $A/notificaciones/$N/leer -H "Authorization: Bearer $TAD"   # 200
curl -s "$A/notificaciones?soloNoLeidas=true" -H "Authorization: Bearer $TAD"; echo                          # ya no aparece
```

**RF-NOT-03, evento del negocio (recetas):**

```bash
CAT=$(curl -s $A/categorias -H "$J" -H "Authorization: Bearer $TAD" -d '{"nombre":"Guisos"}' | id)
ING=$(curl -s $A/ingredientes -H "$J" -H "Authorization: Bearer $TAD" -d '{"nombre":"Res","unidadBase":"g"}' | id)
receta() { curl -s $A/recetas -H "$J" -H "Authorization: Bearer $TN" -d "{\"nombre\":\"$1\",\"instrucciones\":\"Hervir\",\"categoriaId\":\"$CAT\",\"ingredientes\":[{\"ingredienteId\":\"$ING\",\"cantidad\":200,\"unidad\":\"g\"}]}" | id; }
R=$(receta "Guiso de res")
curl -s -o /dev/null -w "%{http_code}\n" -X POST $A/recetas/$R/enviar-a-revision -H "Authorization: Bearer $TN"   # 200
curl -s "$A/notificaciones?soloNoLeidas=true" -H "Authorization: Bearer $TAD"                                     # RecetaEnRevision
curl -s -o /dev/null -w "%{http_code}\n" -X POST $A/recetas/$R/publicar -H "Authorization: Bearer $TAD"          # 200
curl -s $A/notificaciones -H "Authorization: Bearer $TN"                                                          # RecetaPublicada
```

**RF-NOT-07, correo desactivado:** la notificación interna aparece y el número de correos de Nora no cambia.

```bash
curl -s -X PUT $A/notificaciones/preferencias -H "$J" -H "Authorization: Bearer $TN" -d '{"correoActivo":false}'; echo
encolados                                                        # anote el número
R2=$(receta "Guiso sin sal")
curl -s -o /dev/null -X POST $A/recetas/$R2/enviar-a-revision -H "Authorization: Bearer $TN"
curl -s -o /dev/null -w "%{http_code}\n" -X POST $A/recetas/$R2/rechazar -H "$J" -H "Authorization: Bearer $TAD" -d '{"motivo":"falta sal"}'   # 200
curl -s $A/notificaciones -H "Authorization: Bearer $TN"         # RecetaRechazada, "...Motivo: falta sal"
encolados                                                        # el mismo número: no se encoló correo
```

**Casos límite:** dos decisiones simultáneas sobre la misma receta dan un 200 y un **409**, con una sola notificación al autor; dos solicitudes de permiso iguales a la vez dan 201 y **409**; un motivo de rechazo de más de **500 caracteres** (recetas y permisos) da **400**. Todas las fechas se guardan y se devuelven en UTC, con `Z`.

### Cola de correos y procesador

- **Estados:** `Pendiente`, `Enviado`, `Fallido`. Cada correo guarda `Intentos`, `FechaCreacion`, `FechaUltimoIntento`, `FechaEnvio` y `UltimoError` (sin la contraseña SMTP).
- **Máximo de intentos: 3** (`CorreoEnCola.MaxIntentos`). Un envío que falla suma un intento y deja el motivo; al tercer fallo el correo queda `Fallido` y ya no se reintenta ni se borra.
- **Ejecutar el procesador** (proceso independiente, procesa los `Pendiente` y termina). Cada ejecución cuenta como un intento: si va a hacer la prueba de fallo de más abajo, no ejecute este comando antes, porque ese bloque ya lo llama. Con `SMTP_*` completos en `.env`:
  ```bash
  docker compose --profile correo run --rm --entrypoint dotnet mailworker WhatAreWeEating.MailWorker.dll
  ```
  (o `docker compose --profile correo up --build`, que lo repite cada 15 segundos). Con el servidor de ejemplo `smtp.example.com` del `.env.example` el envío falla, que es justo lo que hace falta para la siguiente prueba.
- **Provocar un fallo de envío:** deje `SMTP_HOST` apuntando a un servidor que no responde (el del ejemplo, o `SMTP_HOST=127.0.0.1` con `SMTP_PORT=2525` y nada escuchando), genere un correo (cualquiera de los eventos de arriba) y ejecute el procesador tres veces (sin el bucle de `--profile correo up` corriendo, que reintentaría solo):
  ```bash
  P="docker compose --profile correo run --rm --entrypoint dotnet mailworker WhatAreWeEating.MailWorker.dll"
  $P                                                                            # 1.ª ejecución
  curl -s "$A/admin/correos?estado=Pendiente" -H "Authorization: Bearer $TAD"   # Intentos 1, UltimoError con el motivo
  $P; $P                                                                        # 2.ª y 3.ª
  curl -s "$A/admin/correos?estado=Fallido"   -H "Authorization: Bearer $TAD"   # Intentos 3, Estado Fallido
  curl -s -o /dev/null -w "%{http_code}\n" $A/admin/correos -H "Authorization: Bearer $TN"   # 403 para un Estándar
  ```
- **Dos procesadores a la vez:** antes de enviar, cada procesador reserva el correo (`ReservadoHasta`) y solo quien guarda la reserva lo envía; el otro lo reporta como `Omitido`. La reserva no se guarda si, desde que leyó el correo, cambiaron la reserva, el estado o los intentos. Si un procesador se cae a mitad de un envío, el correo vuelve a intentarse cuando la reserva vence (5 minutos).
- **Sin duplicados (RF-NOT-12):** con un SMTP que responde, ejecutar el procesador dos veces seguidas envía cada correo una sola vez; la segunda corrida reporta `Enviados=0` y `FechaEnvio` no cambia. Para probarlo sin una cuenta real (Docker Desktop): abra el [Servidor SMTP de prueba local](#servidor-smtp-de-prueba-local) cambiando en su primera línea `[Net.IPAddress]::Loopback` por `[Net.IPAddress]::Any` (así lo alcanza el contenedor), genere una notificación con el correo activo y ejecute dos veces:
  ```bash
  docker compose --profile correo run --rm -e Smtp__Host=host.docker.internal -e Smtp__Port=2525 -e Smtp__EnableSsl=false --entrypoint dotnet mailworker WhatAreWeEating.MailWorker.dll
  ```
- **Credenciales (RF-NOT-13):** solo `Smtp__*` por variables de entorno (`.env` no se versiona); no están en el código ni en el historial.

## Reportes

Ambos usan agregación real en la consulta (`GROUP BY` en SQL Server, no un listado resumido a mano) y respetan el rol: **un Estándar solo agrega sus propios datos; el Administrador, los de todos**. Aceptan `desde` y `hasta` (`yyyy-MM-dd`, ambas inclusivas y opcionales); una fecha inválida o `desde` posterior a `hasta` da 400.

| Reporte | Pregunta que responde | Qué devuelve |
| :--- | :--- | :--- |
| `GET /reportes/solicitudes-permiso` (Core) | ¿Cuántas solicitudes de permiso hay por mes y estado? | Una fila por (año, mes, estado) con `cantidad`, y `total`. |
| `GET /reportes/recetas-por-categoria` (negocio) | **¿Qué categorías producen recetas que el Administrador aprueba y cuáles se rechazan?** | Una fila por categoría: `total`, `publicadas`, `rechazadas`, `enRevision` y `tasaAprobacion` = publicadas / (publicadas + rechazadas) (`null` si aún no hubo decisiones). `publicadas` incluye las `Archivada` (fueron aprobadas antes de archivarse). `rechazadas` incluye toda receta que haya sido rechazada alguna vez, aunque su autor la haya retomado o ya esté publicada (en ese caso cuenta en las dos columnas; varios rechazos de la misma receta cuentan una vez). Filtra por la fecha de creación de la receta. |

Siga primero el bloque de «Notificaciones»: crea los datos con la fecha de hoy. Cada reporte se consulta con dos rangos sobre esos mismos datos: el de hoy los cuenta y uno anterior devuelve `total` 0. Las fechas de los registros se guardan en **UTC**, por eso `HOY` se calcula con `date -u`.

```bash
HOY=$(date -u +%F)
# Core: con rango de hoy y con un rango anterior
curl -s "$A/reportes/solicitudes-permiso?desde=$HOY&hasta=$HOY"             -H "Authorization: Bearer $TAD"; echo
curl -s "$A/reportes/solicitudes-permiso?desde=2026-01-01&hasta=2026-01-31" -H "Authorization: Bearer $TAD"; echo
# Negocio: los mismos dos rangos
curl -s "$A/reportes/recetas-por-categoria?desde=$HOY&hasta=$HOY"             -H "Authorization: Bearer $TAD"; echo
curl -s "$A/reportes/recetas-por-categoria?desde=2026-01-01&hasta=2026-01-31" -H "Authorization: Bearer $TAD"; echo
# Estándar: solo sus datos (compare los totales con los del Administrador)
curl -s "$A/reportes/solicitudes-permiso"   -H "Authorization: Bearer $TN"; echo
curl -s "$A/reportes/recetas-por-categoria" -H "Authorization: Bearer $TN"; echo
```

## Auditoría

El sistema guarda un historial de quién hizo cada operación sensible, sobre qué, cuándo y con qué valores. Cada registro se guarda **junto con el cambio** que describe: si el historial no se puede escribir, la operación no se guarda (esto vale para la base de datos; no para los archivos del disco).

Cada registro tiene `id`, `usuarioActorId`, `accion`, `entidad`, `entidadId`, `fecha` (UTC), `valorAnterior` y `valorNuevo` (JSON con campos elegidos; nunca contraseñas, hashes, códigos, tokens ni claves de almacenamiento).

| Operación | `accion` | `entidad` |
| :--- | :--- | :--- |
| Aprobar una solicitud de permiso (queda `Aplicada`; un solo registro) | `AprobarSolicitud` | `SolicitudPermiso` |
| Rechazar una solicitud | `RechazarSolicitud` | `SolicitudPermiso` |
| Subir un documento | `SubirDocumento` | `Documento` |
| Eliminar un documento | `EliminarDocumento` | `Documento` |
| Cambiar el rol | `CambiarRol` | `Usuario` |
| Desactivar una cuenta | `DesactivarUsuario` | `Usuario` |
| Reactivar una cuenta | `ReactivarUsuario` | `Usuario` |
| Forzar un restablecimiento | `ForzarRestablecimientoPassword` | `Usuario` |
| Completar un restablecimiento con código | `RestablecerPassword` | `Usuario` |
| Publicar una receta | `PublicarReceta` | `Receta` |
| Rechazar una receta | `RechazarReceta` | `Receta` |
| Archivar una receta | `ArchivarReceta` | `Receta` |

En las tres decisiones sobre recetas, `valorAnterior` y `valorNuevo` llevan `Estado` y `MotivoRechazo`; al rechazar, el motivo queda en `valorNuevo`, y si la receta ya había sido rechazada antes, el motivo anterior queda en `valorAnterior`. Quien decide es `usuarioActorId`. Enviar a revisión y retomar los hace el autor y no son decisiones administrativas: no dejan registro. Si dos administradores deciden a la vez sobre la misma receta, solo queda el registro de la decisión que se aplicó (la otra recibe 409).

Una operación rechazada, o que no cambia nada (por ejemplo, desactivar una cuenta ya desactivada), no deja registro. Tampoco lo dejan `POST /auth/recuperar` ni `POST /auth/cambiar-password`.

### Consulta

`GET /admin/auditoria` es solo para el Administrador (sin sesión: 401; Estándar: 403). Devuelve los registros del más reciente al más antiguo. Los filtros son opcionales y se pueden combinar:

| Filtro | Valor |
| :--- | :--- |
| `usuarioId` | Identificador de **quien hizo** la operación |
| `entidad` | `SolicitudPermiso`, `Documento`, `Usuario` o `Receta` |
| `entidadId` | Identificador del elemento afectado |
| `desde`, `hasta` | `yyyy-MM-dd`, en UTC; ambos días incluidos |

Un filtro inválido responde 400 con un mensaje. La API no tiene ninguna ruta para crear, modificar ni borrar registros, y la aplicación rechaza modificarlos o borrarlos desde su acceso a datos. Además, la propia base lo impide (ver [Protección del historial en la base de datos](#protección-del-historial-en-la-base-de-datos)). Quien tenga acceso de administración a SQL Server todavía puede quitar esa protección o vaciar la tabla con `TRUNCATE`.

### Protección del historial en la base de datos

La migración `AuditoriaSoloInsercion` crea en SQL Server el disparador `TR_RegistrosAuditoria_SoloInsercion` sobre `RegistrosAuditoria`. Rechaza todo `UPDATE` y todo `DELETE`, también los que llegan por `ExecuteUpdate`, `ExecuteDelete` o SQL directo con la conexión de la aplicación (`AppDbContext` solo detiene los cambios hechos con `SaveChanges`). Las altas no se afectan. La tabla no tiene llaves foráneas, así que ningún borrado en cascada pasa por el disparador. No cubre `TRUNCATE TABLE` ni a quien pueda ejecutar `DROP TRIGGER`.

Para provocarlo, con el contenedor levantado y al menos un registro en el historial (después de ejecutar el bloque de la sección siguiente):

```powershell
docker compose exec db sqlcmd -C -d WhatAreWeEating -Q "UPDATE RegistrosAuditoria SET Accion = Accion"
docker compose exec db sqlcmd -C -d WhatAreWeEating -Q "DELETE FROM RegistrosAuditoria"
```

Las dos terminan con el error `El historial de auditoría no se puede modificar ni eliminar.` y la tabla queda intacta. La orden `sqlcmd` ya lleva el usuario y la contraseña por las variables que define `docker-compose.yml`.

### Provocar cada evento y consultarlo

Con el proyecto levantado como indica [Contenedor](#contenedor) (`docker compose up --build`), abre PowerShell en la carpeta del repositorio y pega el bloque completo. Pide la contraseña del Administrador (la de `SEED_ADMIN_PASSWORD` en tu `.env`) y una contraseña para los usuarios de prueba (mínimo 8 caracteres, con letra y número). El bloque va entre `. {` y `}` para que PowerShell lo lea completo antes de preguntar (sin eso, las preguntas pueden tomar como respuesta parte del texto pegado); si no empieza solo, pulsa **Enter**. Cada ejecución crea usuarios nuevos, así que se puede repetir. Los correos no se envían: el token y el código se leen de la cola.

```powershell
. {
$api = "http://localhost:5228"
$claveAdmin = Read-Host "Contraseña del Administrador (SEED_ADMIN_PASSWORD)"
$clave = Read-Host "Contraseña para los usuarios de prueba"
$clave2 = "${clave}x1"
function Enviar($metodo, $ruta, $cuerpo = $null, $token = $null) {
    $a = @{ Uri = "$api$ruta"; Method = $metodo; Headers = @{} }
    if ($token) { $a.Headers.Authorization = "Bearer $token" }
    if ($null -ne $cuerpo) {
        $a.ContentType = 'application/json; charset=utf-8'
        $a.Body = [Text.Encoding]::UTF8.GetBytes(($cuerpo | ConvertTo-Json))
    }
    Invoke-RestMethod @a
}
function Entrar($correo, $pass) { (Enviar Post "/auth/login" @{ correo = $correo; password = $pass }).token }
function DeLaCola($correo, $patron) {
    $q = "SET NOCOUNT ON; SELECT TOP 1 Cuerpo FROM CorreosEnCola WHERE Destinatario='$correo' ORDER BY FechaCreacion DESC"
    $texto = (docker compose exec -T db sqlcmd -C -S localhost -d WhatAreWeEating -y 0 -Q $q) -join "`n"
    [regex]::Match($texto, $patron).Groups[1].Value
}
function NuevoUsuario($nombre) {
    $correo = "$nombre$(Get-Random)@example.com"
    Enviar Post "/auth/registro" @{ nombre = $nombre; correo = $correo; password = $clave } | Out-Null
    Enviar Get "/auth/activar?token=$(DeLaCola $correo 'token=([A-Za-z0-9_\-%]+)')" | Out-Null
    $correo
}
$admin = Entrar "admin@whatareweeating.test" $claveAdmin
$ana = NuevoUsuario "ana"; $beto = NuevoUsuario "beto"
$tAna = Entrar $ana $clave; $tBeto = Entrar $beto $clave
$idAna = ((Enviar Get "/admin/usuarios" -token $admin) | Where-Object correo -eq $ana).id
# 1 y 2. Aprobar y rechazar solicitudes
$s1 = Enviar Post "/permisos/solicitudes" @{ permiso = "directorio.consultar" } $tAna
$s2 = Enviar Post "/permisos/solicitudes" @{ permiso = "directorio.consultar" } $tBeto
Enviar Post "/permisos/solicitudes/$($s1.id)/aprobar" -token $admin | Out-Null
Enviar Post "/permisos/solicitudes/$($s2.id)/rechazar" @{ motivo = "No corresponde" } $admin | Out-Null
# 3 y 4. Subir y eliminar un documento
$archivo = Join-Path $env:TEMP "auditoria.txt"; Set-Content $archivo "prueba de auditoria"
$doc = (curl.exe -s -X POST "$api/documentos" -H "Authorization: Bearer $tAna" -F "archivo=@$archivo;type=text/plain") | ConvertFrom-Json
Enviar Delete "/documentos/$($doc.id)" -token $tAna | Out-Null
# 5, 6 y 7. Cambiar rol (y devolverlo), desactivar y reactivar
Enviar Put "/admin/usuarios/$idAna/rol" @{ rol = "Administrador" } $admin | Out-Null
Enviar Put "/admin/usuarios/$idAna/rol" @{ rol = "Estandar" } $admin | Out-Null
Enviar Post "/admin/usuarios/$idAna/desactivar" -token $admin | Out-Null
Enviar Post "/admin/usuarios/$idAna/reactivar" -token $admin | Out-Null
# 8 y 9. Forzar el restablecimiento y completarlo con el código de la cola
Enviar Post "/admin/usuarios/$idAna/forzar-restablecimiento" -token $admin | Out-Null
Enviar Post "/auth/restablecer" @{ codigo = (DeLaCola $ana 'es:\s+(\S{43})'); passwordNueva = $clave2 } | Out-Null
# 10. Restablecimiento iniciado por el propio usuario: pide el código y lo usa
Enviar Post "/auth/recuperar" @{ correo = $ana } | Out-Null
Enviar Post "/auth/restablecer" @{ codigo = (DeLaCola $ana 'es:\s+(\S{43})'); passwordNueva = "${clave}x2" } | Out-Null
# Consultas: todo el historial y cada filtro
function Historial($filtro = "") { Enviar Get "/admin/auditoria$filtro" -token $admin | ForEach-Object { $_ } }
$todo = @(Historial)
$todo | Select-Object fecha, accion, entidad, entidadId | Format-Table -AutoSize | Out-String -Width 200
$idAdmin = ($todo | Where-Object accion -eq "AprobarSolicitud" | Select-Object -First 1).usuarioActorId
$hoy = [DateTime]::UtcNow.ToString("yyyy-MM-dd")
"Por usuario (Administrador): $(@(Historial "?usuarioId=$idAdmin").Count)"
"Por entidad Documento: $(@(Historial "?entidad=Documento").Count)"
"Por elemento (el documento): $(@(Historial "?entidadId=$($doc.id)").Count)"
"Por fechas (hoy, UTC): $(@(Historial "?desde=$hoy&hasta=$hoy").Count)"
"Combinados (Administrador + Usuario + usuario ana): $(@(Historial "?usuarioId=$idAdmin&entidad=Usuario&entidadId=$idAna").Count)"
Historial "?entidadId=$($s1.id)" | ConvertTo-Json -Depth 5
# Los dos restablecimientos de ana: iniciadoPor "Propio" (el más reciente) y "Administrador"
Historial "?entidad=Usuario&entidadId=$idAna" | Where-Object accion -eq "RestablecerPassword" | ConvertTo-Json -Depth 5
# Sin permiso: un Estándar recibe 403
try { Enviar Get "/admin/auditoria" -token $tBeto | Out-Null } catch { "Estandar: $([int]$_.Exception.Response.StatusCode)" }
}
```

Sobre una base recién creada, la tabla muestra 11 registros (uno por operación; el rol se cambia dos veces y la contraseña se restablece dos veces) y las consultas devuelven: por entidad `Documento` 2, por elemento 2, combinados 5 (dos cambios de rol, desactivación, reactivación y forzado). Los dos registros `RestablecerPassword` muestran en `valorNuevo.iniciadoPor` quién inició cada uno: `Propio` (paso 10) y `Administrador` (pasos 8 y 9). Los completa el propio usuario, así que él es el `usuarioActorId`. La última línea es `Estandar: 403`. En una base usada los totales por usuario, entidad y fechas serán mayores.

Para comprobar que el historial **persiste**: ejecuta `docker compose down` (sin `-v`), vuelve a levantar con `docker compose up` y repite `GET /admin/auditoria`.

## API externa

- **API:** [OpenWeatherMap, *Current weather data*](https://openweathermap.org/current) (`https://api.openweathermap.org/data/2.5/weather`). Exige una clave; la gratuita sirve (se activa unos minutos después de crearla).
- **Operación que la usa:** la sección del negocio **«¿Qué comemos hoy según el clima?»**: `GET /recetas/sugeridas?ciudad=<ciudad>` (cualquier usuario con sesión). Responde a la pregunta central del proyecto, qué comer, añadiendo el clima de la ciudad como criterio. Consulta la temperatura actual de la ciudad y, según ella, decide **qué recetas publicadas sugerir**: con calor (>= 27 °C) platos frescos, con frío (<= 18 °C) platos calientes, y con clima templado todas. Las recetas se clasifican por palabras del nombre o de la categoría (ensalada, sopa, caldo, postre...). No es un reenvío de la respuesta: la respuesta de la API solo alimenta una decisión del negocio.
- **Variable de entorno:** `OpenWeather__ApiKey` en la API, que en la composición llega desde `OPENWEATHER_API_KEY` de `.env`. La clave no está en el código, el Dockerfile, el `docker-compose.yml`, la imagen ni el historial; los logs del cliente HTTP están desactivados porque imprimirían la URL con la clave.
- **Rechazos controlados:** ciudad vacía: 400; ciudad inexistente: 404; clave no definida, clave rechazada o API caída o lenta (tiempo máximo 8 s): 503 con un mensaje comprensible. El resto del proyecto sigue funcionando.

Ejemplo de la respuesta de la API (`curl "https://api.openweathermap.org/data/2.5/weather?q=Santo%20Domingo&units=metric&lang=es&appid=<CLAVE>"`):

```json
{
  "coord": {
    "lon": -69.9886,
    "lat": 18.5001
  },
  "weather": [
    {
      "id": 802,
      "main": "Clouds",
      "description": "nubes dispersas",
      "icon": "03n"
    }
  ],
  "base": "stations",
  "main": {
    "temp": 30.06,
    "feels_like": 37.06,
    "temp_min": 29.13,
    "temp_max": 30.8,
    "pressure": 1016,
    "humidity": 79,
    "sea_level": 1016,
    "grnd_level": 1005
  },
  "visibility": 10000,
  "wind": {
    "speed": 2.57,
    "deg": 180
  },
  "clouds": {
    "all": 40
  },
  "dt": 1794348351,
  "sys": {
    "type": 2,
    "id": 2020859,
    "country": "DO",
    "sunrise": 1794307439,
    "sunset": 1794348232
  },
  "timezone": -14400,
  "id": 3492908,
  "name": "Santo Domingo",
  "cod": 200
}
```

Y de nuestra operación (`GET /recetas/sugeridas?ciudad=Santo%20Domingo`):

```json
{
  "clima": {
    "ciudad": "Santo Domingo",
    "pais": "DO",
    "temperaturaC": 30.1,
    "descripcion": "nubes dispersas"
  },
  "criterio": "Hace calor (>= 27 °C): se sugieren platos frescos.",
  "recetas": [
    {
      "id": "a8ce0025-fe35-40d2-a344-b4ae1f833d86",
      "nombre": "Ensalada fresca",
      "descripcion": "Lechuga con limon",
      "instrucciones": "Mezclar y servir fria.",
      "autorId": "2a8b645f-6104-43e3-9fdc-51cee787d4cc",
      "categoriaId": "d49de702-7e72-4b27-975b-0593dffaf8f1",
      "estado": "Publicada",
      "motivoRechazo": null,
      "ingredientes": [
        {
          "ingredienteId": "5be4d142-fa30-4f7f-802d-fff21ed76143",
          "nombre": "Lechuga",
          "cantidad": 150.0,
          "unidad": "g"
        }
      ]
    }
  ]
}
```

## Asistente de cocina

`POST /asistente/consultar` (solo rol Estándar) responde preguntas sobre la despensa y las recetas del propio usuario usando un modelo de Gemini. Cada consulta es independiente: no se guarda historial.

- **Qué lee:** su despensa, las recetas que puede preparar (exige el permiso `recetas.consultar-preparables`), sus recetas con su estado y el catálogo de ingredientes por nombre. El usuario sale siempre de la sesión, nunca de lo que diga el modelo.
- **Qué propone, sin ejecutar:** dejar la cantidad de un ingrediente en la despensa y enviar a revisión una receta propia en `Borrador`. La respuesta trae `accionesPropuestas` con el método, la ruta y el cuerpo; el cambio solo ocurre si el cliente llama a esa ruta, que sigue aplicando su autorización, sus reglas de estado y su auditoría.
- **Datos que salen del sistema:** el mensaje y los datos de despensa y recetas que el modelo pide se envían a Google. En la capa gratuita pueden usarse para mejorar sus productos: no uses datos sensibles.
- **Variables:** `LLM_API_KEY` (clave en <https://aistudio.google.com/apikey>) y `LLM_MODEL` (opcional) en `.env`, que llegan a la API como `Llm__ApiKey` y `Llm__Model`. La clave viaja en una cabecera, no en la URL, y los logs del cliente HTTP están desactivados.
- **Rechazos controlados:** 400 mensaje vacío o de más de 500 caracteres, 401 sin sesión, 403 Administrador, 429 límite del proveedor, 503 sin clave o proveedor caído. Nunca 500 por culpa del proveedor.

Para provocarlo (con la API levantada y una sesión Estándar en `$tokenAna`):

```powershell
$h = @{ Authorization = "Bearer $tokenAna" }
$cuerpo = @{ mensaje = "Tengo 800 g de harina, ¿qué puedo cocinar?" } | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri http://localhost:5228/asistente/consultar -Headers $h -ContentType "application/json; charset=utf-8" -Body ([Text.Encoding]::UTF8.GetBytes($cuerpo))
```

Con la clave de ejemplo de `.env.example` responde 503; con una clave real responde `respuesta` y, si pediste un cambio, `accionesPropuestas`. Las pruebas usan un modelo simulado: `dotnet test WhatAreWeEating.slnx --filter "FullyQualifiedName~Asistente|FullyQualifiedName~Gemini"`.

## Ejecución local sin contenedor (opcional)

Lo que sigue describe la ejecución con el SDK de .NET, útil para depurar. Para correr el proyecto basta con la sección [Contenedor](#contenedor).

## Requisitos previos

| Herramienta | Para qué | Cómo comprobarla |
| :--- | :--- | :--- |
| .NET 10 SDK | Compilar y ejecutar | `dotnet --version` (debe empezar por `10.`) |
| SQL Server (local, Express o contenedor Docker) | Base de datos | Poder conectarse con `sqlcmd -S localhost -E -C -Q "SELECT 1"` |
| `dotnet-ef` | Aplicar migraciones | `dotnet ef --version`; si falta: `dotnet tool install --global dotnet-ef` |
| `sqlcmd` (o SSMS / Azure Data Studio) | Consultar la base en las pruebas | `sqlcmd -?` |
| PowerShell | Ejecutar los ejemplos de este README | `$PSVersionTable.PSVersion` |

Con SQL Server Express la instancia suele llamarse `localhost\SQLEXPRESS`; ajusta `Server=` en la cadena de conexión y `$srv` en los ejemplos.

## Variables de entorno

> **Importante (RD-10):** nunca se escriben contraseñas, claves ni cadenas de conexión con credenciales en el código ni en archivos versionados (`appsettings.json`). Todo se configura con variables de entorno de la sesión o del host. Esta tabla solo describe para qué sirve cada una; **nunca** incluye valores.

| Variable | Obligatoria | La usa | Para qué |
| :--- | :--- | :--- | :--- |
| `ConnectionStrings__Default` | Sí | API, MailWorker, `dotnet ef` | Cadena de conexión a la base SQL Server. |
| `ASPNETCORE_ENVIRONMENT` | No | API | Entorno de ASP.NET Core. En `Development` se habilita Swagger. Si ejecutas con `dotnet run`, el perfil de lanzamiento ya la define. |
| `Jwt__Key` | Sí | API | Clave con la que se firman los JWT de sesión (mínimo 32 caracteres). Si falta o es corta, la API no arranca y el mensaje nombra la variable sin mostrar su valor. |
| `Jwt__Issuer` | No | API | Emisor del JWT. Por defecto `WhatAreWeEating`. |
| `Jwt__Audience` | No | API | Audiencia del JWT. Por defecto `WhatAreWeEating.Api`. |
| `Seed__AdminEmail` | No | API | Correo del primer Administrador, que se crea al arrancar. Si falta, no se siembra nada y se imprime un aviso. Si el correo ya existe, no se modifica. |
| `Seed__AdminName` | No | API | Nombre del administrador sembrado. Por defecto `Administrador`. |
| `Seed__AdminPassword` | No | API | Contraseña del administrador sembrado; debe cumplir la política de contraseñas y nunca se imprime. |
| `App__BaseUrl` | No | API | URL base de la API, usada para armar el enlace de activación de los correos en cola. Por defecto `http://localhost:5228` (nunca se toma el Host del request). |
| `Smtp__Host` | Sí | MailWorker | Servidor SMTP con el que se envían los correos en cola. |
| `Smtp__Port` | Sí | MailWorker | Puerto del servidor SMTP (número entre 1 y 65535). |
| `Smtp__User` | Sí | MailWorker | Usuario con el que el worker se autentica en el servidor SMTP. |
| `Smtp__Password` | Sí | MailWorker | Contraseña (o contraseña de aplicación) de esa cuenta SMTP. Nunca se imprime ni se guarda en `UltimoError`. |
| `Smtp__From` | Sí | MailWorker | Dirección remitente de los correos. |
| `Smtp__EnableSsl` | Sí | MailWorker | `true` o `false`: activa SSL/TLS en la conexión SMTP. |
| `Seed__DatosDemo` | No | API | Con `true`, carga datos de demostración si la base no tiene catálogo ni recetas. En Docker Compose se toma de `SEED_DEMO_DATA` (`.env.example` trae `true`; sin `.env`, el valor por defecto del compose es `false`). |
| `OpenWeather__ApiKey` | No | API | Clave de OpenWeatherMap para `GET /recetas/sugeridas`. Si falta, esa operación responde 503 con un mensaje claro y el resto sigue funcionando. |
| `Llm__ApiKey` | No | API | Clave de Gemini para `POST /asistente/consultar`. Si falta, esa operación responde 503 con un mensaje claro y el resto sigue funcionando. |
| `Llm__Model` | No | API | Modelo de Gemini. Si queda vacío se usa `gemini-3.5-flash-lite`. |
| `Documentos__Ruta` | No | API | Carpeta donde se guardan los archivos de los documentos. En el contenedor es `/data/documentos` (un volumen). |
| `Documentos__TamanoMaximoBytes` | No | API | Tamaño máximo por archivo; por defecto 10 MB. |

## Cómo ejecutar el proyecto

Los comandos se ejecutan desde la raíz del repositorio. Los ejemplos usan PowerShell (Windows).

1. **Clonar y restaurar:**
   ```powershell
   git clone https://github.com/surkyb/what-are-we-eating.git WhatAreWeEating
   cd WhatAreWeEating
   dotnet restore
   ```

2. **Definir las variables de entorno** (solo valen para la ventana de PowerShell donde las escribes):
   ```powershell
   $env:ConnectionStrings__Default = "Server=localhost;Database=WhatAreWeEating;Trusted_Connection=True;TrustServerCertificate=True;"
   $env:App__BaseUrl = "http://localhost:5228"

   # Clave JWT aleatoria de 64 caracteres (genera una distinta para cada entorno)
   $bytes = New-Object byte[] 48; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
   $env:Jwt__Key = [Convert]::ToBase64String($bytes)

   # Primer Administrador (opcional pero necesario para las pruebas de administración)
   $env:Seed__AdminEmail = "admin@whatareweeating.test"
   $env:Seed__AdminPassword = "<contraseña-válida: mínimo 8 caracteres, con letra y número>"
   ```
   Con autenticación SQL en vez de la de Windows: `Server=localhost;Database=WhatAreWeEating;User Id=<usuario>;Password=<contraseña>;TrustServerCertificate=True;`.

   Notas:
   - Cada ventana de PowerShell genera una `Jwt__Key` nueva, así que al reiniciar la API desde otra ventana los tokens emitidos antes dan 401. Los usuarios y sus contraseñas sí sobreviven, porque están en la base. Para conservar también las sesiones, reutiliza la misma `Jwt__Key`.
   - El texto entre `<...>` de `Seed__AdminPassword` es solo un marcador: reemplázalo por una contraseña real que cumpla la política y que coincida con la **contraseña de prueba 1** de la sección «Preparación».

3. **Compilar:**
   ```powershell
   dotnet build
   ```

4. **Aplicar las migraciones** (crea la base si no existe). Hazlo con la API detenida, porque una API en ejecución bloquea los archivos al recompilar:
   ```powershell
   dotnet ef database update --project src/WhatAreWeEating.Infrastructure --startup-project src/WhatAreWeEating.Api
   ```

5. **Ejecutar la API** (el perfil de lanzamiento la deja en `http://localhost:5228`):
   ```powershell
   dotnet run --project src/WhatAreWeEating.Api
   ```
   Al arrancar imprime `Siembra: administrador inicial creado.` la primera vez (o un aviso si faltan variables `Seed__*`). Comprueba que responde: `Invoke-RestMethod http://localhost:5228/` devuelve `status = Healthy`.

6. **Swagger:** abre `http://localhost:5228/swagger`. Para los endpoints protegidos, haz `POST /auth/login`, pulsa **Authorize** y pega solo el token (sin la palabra `Bearer`).

### Ejecutar el MailWorker (envío de correos)

El registro, la recuperación y el forzado de contraseña solo **encolan** correos en `CorreosEnCola`; el envío real lo hace el `MailWorker`, un proceso aparte que se ejecuta una vez, procesa los correos `Pendiente` uno por uno y termina (no se queda en bucle).

En otra ventana de PowerShell, desde la raíz del repositorio:

```powershell
$env:ConnectionStrings__Default = "Server=localhost;Database=WhatAreWeEating;Trusted_Connection=True;TrustServerCertificate=True;"
$env:Smtp__Host = "<servidor-smtp>"
$env:Smtp__Port = "587"
$env:Smtp__User = "<usuario>"
$env:Smtp__Password = "<contraseña-o-contraseña-de-aplicación>"
$env:Smtp__From = "<remitente@dominio>"
$env:Smtp__EnableSsl = "true"
dotnet run --project src/WhatAreWeEating.MailWorker
```

Códigos de salida: `0` terminó de vaciar la cola (aunque algún envío haya fallado), `2` falta o es inválida alguna variable (el mensaje solo nombra la variable, nunca el valor), `1` error inesperado.

Para probar sin un servidor real, ver [Servidor SMTP de prueba local](#servidor-smtp-de-prueba-local) más abajo.

> **Antes de las pruebas:** los ejemplos de «Cómo provocar cada criterio» crean usuarios `@example.com`. Repetir las secciones 1 a 5 sobre la misma base falla por correos duplicados (400); la sección [Limpieza de los datos de prueba](#limpieza-de-los-datos-de-prueba) los borra y permite repetirlas.

---

## Pruebas

Las pruebas (xUnit) ejercitan el Core, la máquina de estados de Receta y los servicios de permisos y de recetas (sobre bases de datos en memoria) directamente: no levantan la API ni necesitan SQL Server, variables de entorno ni conexión. Desde la raíz de un clon limpio del repositorio, un único comando restaura, compila y ejecuta toda la suite:

```powershell
dotnet test WhatAreWeEating.slnx
```

Resultado esperado: todas las pruebas superadas y `Con error: 0`. Las pruebas son independientes entre sí (cada una arma sus propios datos) y pasan en cualquier orden. Las pruebas de la Práctica 5 y de la auditoría marcan las tres fases `// Preparar`, `// Actuar` y `// Verificar`.

**Máquina de estados de Receta** (`tests/WhatAreWeEating.Tests/RecetaTransicionesTests.cs`, solo la entidad `Receta`, sin base de datos):

- **Una prueba por cada fila de las transiciones permitidas** de [docs/maquina-de-estados.md](docs/maquina-de-estados.md): `Borrador → EnRevision`, `EnRevision → Publicada`, `EnRevision → Rechazada` (con el motivo guardado), `Rechazada → Borrador` y `Publicada → Archivada`.
- **La transición prohibida explícita** `Borrador → Publicada` (se rechaza y el estado sigue `Borrador`) y `Archivada → Borrador`. Además, una prueba recorre los 25 pares de estados y comprueba que solo las cinco de la tabla son permitidas.
- **Estado terminal:** desde `Archivada` no se llega a ningún estado (una prueba por cada destino) y la tabla no declara ninguna salida.
- **Condiciones y roles:** quien no es autor no envía ni retoma; sin ingredientes no se envía; un Estándar no publica; rechazar exige motivo.

**Gestión de permisos** (`SolicitudPermisoTests.cs`: reglas de la entidad; `PermisoServiceTests.cs`: servicio): las transiciones válidas y prohibidas de las solicitudes (RF-GP-03, 04, 06, 07), los listados (RF-GP-02), la solicitud `Pendiente` (RF-GP-01) y que al aprobar `TienePermisoAsync` pasa a `true` solo para el solicitante (RF-GP-05). Cada una lleva un comentario `// RF-GP-xx`.

**Integración de recetas con Gestión de permisos** (`RecetasConPermisosIntegracionTests.cs`): usa `PermisoService` y `RecetaService` reales, sin dobles y sin la API. Comprueba las dos caras de la operación `ListarPreparablesAsync`: se rechaza sin solicitar el permiso, con la solicitud pendiente, tras rechazarla y cuando el permiso se aprobó a otro usuario; y se permite (devuelve la receta) después de que un Administrador aprueba la solicitud.

**Pruebas de regresión de la revisión de la Asignación 3** (`Hallazgo1…Tests.cs` a `Hallazgo7…Tests.cs`): una por cada hallazgo corregido (H1 a H7); se ejecutan con el mismo comando. Cada una falla sobre el código anterior a su commit. H1 tiene además `Hallazgo1ReservaSimultaneaTests.cs`, que falla si se quita el token de concurrencia de `ReservadoHasta`, y `Hallazgo1IntentoAjenoTerminadoTests.cs`, que cubre el caso en que el otro procesador termina su intento antes de la reserva. La de H7 ejecuta el manejador real de `GET /admin/correos`, sin servidor ni base de datos; por eso el proyecto de pruebas referencia al de la API. El detalle está en [docs/bitacora-asignacion-3.md](docs/bitacora-asignacion-3.md).

**Auditoría de la Asignación 4** (`Auditoria…Tests.cs`, `ConflictoDeConcurrenciaTests.cs` y `BloqueoSimultaneoTests.cs`): el registro de cada evento con sus siete datos, las operaciones que no dejan registro, que nada se guarde cuando falla el historial, la inmutabilidad, el acceso y los filtros de la consulta, y los cruces entre operaciones simultáneas. Para ejecutar solo estas:

```powershell
dotnet test WhatAreWeEating.slnx --filter "FullyQualifiedName~Auditoria|FullyQualifiedName~ConflictoDeConcurrencia|FullyQualifiedName~BloqueoSimultaneo"
```

Lo que necesita transacciones o guardados atómicos usa SQLite en memoria; tampoco requiere SQL Server. SQLite y la base en memoria no sustituyen a SQL Server: uno de los errores de concurrencia solo apareció al probar contra él (ver [docs/bitacora-asignacion-4.md](docs/bitacora-asignacion-4.md)). La garantía de que nada se guarda si falla el historial no cubre los archivos del disco.

## Defectos

Cada defecto es un cambio pequeño en código de producción, plantado en un commit etiquetado `practica-3-defecto-N` cuyo padre es `practica-3`; el mensaje del commit dice qué archivo y qué línea cambia, y no toca ningún archivo de pruebas. Sobre ese commit, `dotnet test WhatAreWeEating.slnx` falla en las pruebas indicadas. Sobre `practica-3` todas pasan.

1. **Defecto 1** (`TransicionesReceta.cs`, tabla de permitidas): `RecetaTransicionesTests.Transicionar_BorradorAPublicada_Administrador_SeRechazaYSigueEnBorrador` (y `EsTransicionPermitida_BorradorAPublicada_EsFalsa`) — una receta en `Borrador` no puede publicarse sin pasar por revisión; el rechazo no cambia el estado.
2. **Defecto 2** (`TransicionesReceta.cs`, estado terminal): `RecetaTransicionesTests.Transicionar_DesdeArchivadaACualquierEstado_SeRechazaYSigueArchivada` (y `Permitidas_EstadoArchivada_NoTieneNingunaTransicionDeSalida`) — `Archivada` es terminal: de ahí no se sale.
3. **Defecto 3** (`Receta.cs`, condición de `Borrador → EnRevision`): `RecetaTransicionesTests.Transicionar_BorradorAEnRevision_QuienNoEsElAutor_SeRechazaYSigueEnBorrador` — solo el autor, con datos completos, envía su receta a revisión.
4. **Defecto 4** (`RecetaService.cs`, consulta a Gestión de permisos): `RecetasConPermisosIntegracionTests.ListarPreparables_SinSolicitarElPermiso_SeRechaza` (y las otras tres pruebas de rechazo de ese archivo) — la operación se rechaza mientras el permiso no esté aprobado.

## Cómo provocar cada criterio de aceptación

Esta sección se puede seguir de arriba hacia abajo. Cada criterio tiene un ejemplo y el resultado esperado. Los ejemplos se probaron contra la API con el flujo exacto de abajo.

### Preparación

1. **Ventana 1 (API):** sigue los pasos de *Cómo ejecutar el proyecto* con `Seed__AdminEmail = admin@whatareweeating.test` y `Seed__AdminPassword` igual a la **contraseña de prueba 1** que usarás abajo.
2. **Ventana 2 (pruebas):** define las funciones auxiliares (pégalas completas). Pedirá tres contraseñas de prueba distintas, que cumplan la política (mínimo 8 caracteres, con letra y número). La primera debe coincidir con `Seed__AdminPassword`.

```powershell
$api = "http://localhost:5228"; $srv = "localhost"; $db = "WhatAreWeEating"
$pw  = Read-Host "Contraseña de prueba 1 (igual a Seed__AdminPassword)"
$pw2 = Read-Host "Contraseña de prueba 2 (distinta)"
$pw3 = Read-Host "Contraseña de prueba 3 (distinta)"

# Llama a la API y muestra "<código HTTP> <cuerpo>" (también en los errores 4xx/5xx)
function Llamar($m, $ruta, $cuerpo = $null, $token = $null) {
    $h = @{}; if ($token) { $h.Authorization = "Bearer $token" }
    $a = @{ Uri = "$api$ruta"; Method = $m; Headers = $h; UseBasicParsing = $true }
    if ($null -ne $cuerpo) { $a.ContentType = 'application/json'; $a.Body = ($cuerpo | ConvertTo-Json) }
    try { $r = Invoke-WebRequest @a; $s = [int]$r.StatusCode; $c = $r.Content }
    catch {
        $resp = $_.Exception.Response; $s = [int]$resp.StatusCode; $c = $_.ErrorDetails.Message
        if (-not $c -and $resp.PSObject.Methods['GetResponseStream']) {
            $st = $resp.GetResponseStream(); $st.Position = 0; $c = [IO.StreamReader]::new($st).ReadToEnd()
        }
    }
    "$s $c"
}
# Inicia sesión y devuelve el token
function Login($correo, $pass) {
    (Invoke-RestMethod "$api/auth/login" -Method Post -ContentType 'application/json' `
        -Body (@{ correo = $correo; password = $pass } | ConvertTo-Json)).token
}
# Ejecuta una consulta SQL (con autenticación SQL añade -U <usuario> -P <contraseña> y quita -E)
function Sql($q) { (sqlcmd -S $srv -d $db -E -C -h -1 -W -Q "SET NOCOUNT ON; $q") -join "`n" }
# Como no se envían correos reales, el token/código se lee del Cuerpo del correo en cola
function TokenActivacion($correo) {
    (Sql "SELECT TOP 1 SUBSTRING(Cuerpo,CHARINDEX('token=',Cuerpo)+6,43) FROM CorreosEnCola WHERE Destinatario='$correo' AND Asunto LIKE '%ctivaci%' ORDER BY FechaCreacion DESC").Trim()
}
function CodigoRecuperacion($correo) {
    (Sql "SELECT TOP 1 SUBSTRING(Cuerpo,CHARINDEX('es:'+CHAR(10),Cuerpo)+4,43) FROM CorreosEnCola WHERE Destinatario='$correo' AND (Asunto LIKE '%Recuperaci%' OR Asunto LIKE '%Restablecimiento%') ORDER BY FechaCreacion DESC").Trim()
}
function IdUsuario($correo) { (Sql "SELECT CAST(Id AS varchar(36)) FROM Usuarios WHERE Correo='$correo'").Trim() }
```

> Los tokens y códigos nunca se guardan en claro: en la base solo hay su hash SHA-256; el valor en claro únicamente existe en el `Cuerpo` del correo en cola.

Índice de criterios:

| Criterio | Sección |
| :--- | :--- |
| RF-CA-01, 14, 15, 02 | [1. Registro](#1-registro-y-activación) |
| RF-CA-16, 17 | [1. Registro y activación](#1-registro-y-activación) |
| RF-CA-03, 07, 18, 19 | [2. Sesión](#2-sesión-login-me-logout-y-bloqueo) |
| RF-CA-04, 05, 06, 08, 20, 21 | [3. Roles y administración](#3-roles-y-administración-de-usuarios) |
| RF-CA-09, 10, 11, 12, 14, 22 | [4. Contraseñas](#4-recuperación-restablecimiento-y-cambio-de-contraseña) |
| RF-CA-13 | [5. Forzar restablecimiento](#5-forzar-restablecimiento-solo-administrador) |
| RF-NOT-08, 09, 12, 13 | [6. Envío de correos](#6-envío-de-correos-mailworker) |
| RF-NEG-02 a 06, 09, RD-04, RD-07, RD-09 | [7. Módulo de negocio: recetas](#7-módulo-de-negocio-recetas-y-su-máquina-de-estados) |
| RF-GP-01 a 07, RD-09 | [8. Gestión de permisos](#8-gestión-de-permisos) |

### 1. Registro y activación

```powershell
# RF-CA-01 registro válido: 201. Mismo correo otra vez: 400. Nombre vacío o solo espacios: 400. Correo con formato inválido: 400.
Llamar Post '/auth/registro' @{ nombre = 'Ana Perez'; correo = 'ana@example.com'; password = $pw }
Llamar Post '/auth/registro' @{ nombre = 'Ana Perez'; correo = 'ana@example.com'; password = $pw }
Llamar Post '/auth/registro' @{ nombre = '   '; correo = 'x@example.com'; password = $pw }
Llamar Post '/auth/registro' @{ nombre = 'X'; correo = 'hola'; password = $pw }

# RF-CA-14 política de contraseña (mín. 8 caracteres, una letra y un número): 400
Llamar Post '/auth/registro' @{ nombre = 'X'; correo = 'x@example.com'; password = 'abc' }

# RD-07 entradas inválidas: rechazo controlado (400), nunca un error 500
foreach ($c in 'a@..com', 'a@b..com', '.a@b.com', 'a.@b.com', 'a@-b.com', 'a@b-.com') {                 # correos mal formados
    Llamar Post '/auth/registro' @{ nombre = 'X'; correo = $c; password = $pw }
}
Llamar Post '/auth/registro' @{ nombre = 'X'; correo = "a@example.com$([char]0)"; password = $pw }      # carácter de control (NUL) en el correo
Llamar Post '/auth/registro' @{ nombre = "X$([char]0)"; correo = 'x@example.com'; password = $pw }      # carácter de control en el nombre
Llamar Post '/auth/registro' @{ nombre = 'X'; correo = 'x@example.com'; password = ('a1' * 65) }       # contraseña de más de 128 caracteres
try { Invoke-WebRequest "$api/auth/login" -Method Post -ContentType 'application/json' -Body '{' -UseBasicParsing }
catch { [int]$_.Exception.Response.StatusCode }                                                         # JSON roto: 400

# RF-CA-15 una cuenta sin activar no entra aunque la contraseña sea correcta (403) y el correo de activación
# solo queda encolado (Pendiente), nunca se envía dentro de la operación
Llamar Post '/auth/login' @{ correo = 'ana@example.com'; password = $pw }
Sql "SELECT Estado FROM CorreosEnCola WHERE Destinatario='ana@example.com'"

# RF-CA-16 activar con el token del correo: 200. El mismo token otra vez, o uno inventado: 400
$tk = TokenActivacion 'ana@example.com'
Llamar Get "/auth/activar?token=$tk"
Llamar Get "/auth/activar?token=$tk"
Llamar Get "/auth/activar?token=abc"

# RF-CA-17 reenvío de activación: la respuesta es idéntica exista o no el correo, y el token anterior deja de servir
Llamar Post '/auth/registro' @{ nombre = 'Carla'; correo = 'carla@example.com'; password = $pw } | Out-Null
$viejo = TokenActivacion 'carla@example.com'
Llamar Post '/auth/reenviar-activacion' @{ correo = 'carla@example.com' }
Llamar Post '/auth/reenviar-activacion' @{ correo = 'nadie@example.com' }
Llamar Get "/auth/activar?token=$viejo"                  # 400: el token viejo quedó invalidado

# RF-CA-16 token vencido: se fuerza el vencimiento en la base y se intenta activar (400)
$nuevo = TokenActivacion 'carla@example.com'
Sql "UPDATE TokensUnUso SET FechaVencimiento = DATEADD(MINUTE,-1,SYSUTCDATETIME()) WHERE UsuarioId=(SELECT Id FROM Usuarios WHERE Correo='carla@example.com') AND Usado=0" | Out-Null
Llamar Get "/auth/activar?token=$nuevo"

# RF-CA-02 la contraseña se guarda con hash y sal, nunca en claro: Ana y Carla usaron la MISMA contraseña
# y aun así tienen valores almacenados distintos (formato "iteraciones.sal.hash")
Sql "SELECT Correo, LEFT(PasswordHash,7)+'...' AS Formato FROM Usuarios WHERE Correo IN ('ana@example.com','carla@example.com')"   # 100000....
Sql "SELECT COUNT(DISTINCT PasswordHash) AS HashesDistintos, COUNT(*) AS Usuarios FROM Usuarios WHERE Correo IN ('ana@example.com','carla@example.com')"   # 2 y 2
```

### 2. Sesión: login, me, logout y bloqueo

```powershell
# RF-CA-03 correo inexistente y contraseña incorrecta: mismo código (401) y mismo mensaje
Llamar Post '/auth/login' @{ correo = 'nadie@example.com'; password = $pw }
Llamar Post '/auth/login' @{ correo = 'ana@example.com'; password = $pw3 }

# Login correcto: 200 con { token, tipoToken, expira }. La sesión dura 8 horas
$t = Login 'ana@example.com' $pw

# RF-CA-07 usuario autenticado: nombre, correo y rol (nunca hashes). Sin token: 401
Llamar Get '/auth/me' $null $t
Llamar Get '/auth/me'

# RF-CA-18 logout: 200; el mismo token después da 401
Llamar Post '/auth/logout' $null $t
Llamar Get '/auth/me' $null $t

# RF-CA-19 cinco fallos seguidos bloquean 15 minutos: con la contraseña correcta responde 423
Llamar Post '/auth/registro' @{ nombre = 'Beto'; correo = 'beto@example.com'; password = $pw } | Out-Null
Llamar Get "/auth/activar?token=$(TokenActivacion 'beto@example.com')" | Out-Null
1..5 | ForEach-Object { Llamar Post '/auth/login' @{ correo = 'beto@example.com'; password = $pw3 } }
Llamar Post '/auth/login' @{ correo = 'beto@example.com'; password = $pw }          # 423
# Para repetir sin esperar 15 minutos:
Sql "UPDATE Usuarios SET IntentosFallidos = 0, BloqueadoHasta = NULL WHERE Correo = 'beto@example.com'" | Out-Null
```

### 3. Roles y administración de usuarios

El rol que se usa para autorizar se lee de la base de datos en cada petición (RD-06). Qué rol puede ejecutar cada operación está declarado en un solo archivo: `src/WhatAreWeEating.Api/Auth/PoliciesCatalogo.cs` (RF-CA-05).

```powershell
$a = Login 'admin@whatareweeating.test' $pw                 # Administrador sembrado con Seed__*
$t = Login 'ana@example.com' $pw                   # Estándar
$idAna = IdUsuario 'ana@example.com'; $idBeto = IdUsuario 'beto@example.com'; $idAdmin = IdUsuario 'admin@whatareweeating.test'

# RF-CA-05 catálogo único: abre este archivo y lee operación -> rol
Get-Content src/WhatAreWeEating.Api/Auth/PoliciesCatalogo.cs

# RF-CA-06 un Estándar que llama una operación de Administrador recibe 403 (JSON controlado); sin token, 401
Llamar Get '/admin/usuarios' $null $t
Llamar Get '/admin/usuarios'

# RF-CA-06 y RF-CA-20 un Estándar que arma a mano las demás operaciones de Administrador (desactivar, reactivar
# y forzar restablecimiento) también recibe 403 en las tres
Llamar Post "/admin/usuarios/$idBeto/desactivar" $null $t
Llamar Post "/admin/usuarios/$idBeto/reactivar" $null $t
Llamar Post "/admin/usuarios/$idBeto/forzar-restablecimiento" $null $t

# RF-CA-21 listado: solo id, nombre, correo, rol y activo (nunca hashes, sales, tokens ni sesiones)
$lista = Llamar Get '/admin/usuarios' $null $a
(($lista.Substring(4) | ConvertFrom-Json)[0].PSObject.Properties.Name) -join ', '

# RF-CA-04 hay dos roles (Administrador y Estándar) y todo usuario tiene exactamente uno: consulta el rol de cada usuario
Sql "SELECT Correo, Rol FROM Usuarios ORDER BY Correo"
Sql "SELECT COUNT(*) AS UsuariosSinRolValido FROM Usuarios WHERE Rol IS NULL OR Rol NOT IN ('Administrador','Estandar')"     # 0

# RF-CA-08 el cambio de rol está reservado al Administrador: un Estándar no puede cambiar ningún rol, ni el propio (403)
Llamar Put "/admin/usuarios/$idAna/rol" @{ rol = 'Administrador' } $t           # Ana (Estándar) intenta cambiar su propio rol: 403
Llamar Put "/admin/usuarios/$idBeto/rol" @{ rol = 'Administrador' } $t          # y el rol de otro usuario: 403
# El Administrador sí puede cambiarlo (solo "Administrador" o "Estandar"; otro valor: 400)
Llamar Put "/admin/usuarios/$idAna/rol" @{ rol = 'Root' } $a
Llamar Put "/admin/usuarios/$idAna/rol" @{ rol = 'Administrador' } $a
Llamar Get '/admin/usuarios' $null $t               # 200: el MISMO token de Ana ya tiene el rol nuevo (RD-06)
Llamar Put "/admin/usuarios/$idAna/rol" @{ rol = 'Estandar' } $a
Llamar Get '/admin/usuarios' $null $t               # 403 otra vez
# Nota: cambiar el rol de un usuario inexistente devuelve 404 controlado
Llamar Put "/admin/usuarios/$([guid]::NewGuid())/rol" @{ rol = 'Estandar' } $a

# RF-CA-20 un Administrador no puede desactivarse a sí mismo (409). Desactivar a otro revoca sus sesiones
Llamar Post "/admin/usuarios/$idAdmin/desactivar" $null $a
$sb = Login 'beto@example.com' $pw
Llamar Post "/admin/usuarios/$idBeto/desactivar" $null $a        # 200
Llamar Get '/auth/me' $null $sb                                  # 401: su sesión abierta dejó de valer
Llamar Post '/auth/login' @{ correo = 'beto@example.com'; password = $pw }   # 403

# Un desactivado no puede reactivarse por un flujo público: reenviar-activacion responde lo mismo de siempre (200),
# no encola ningún correo y no lo reactiva
$antes = Sql "SELECT COUNT(*) FROM CorreosEnCola WHERE Destinatario='beto@example.com'"
Llamar Post '/auth/reenviar-activacion' @{ correo = 'beto@example.com' }
(Sql "SELECT COUNT(*) FROM CorreosEnCola WHERE Destinatario='beto@example.com'") - $antes    # 0: no se encoló ningún correo
Sql "SELECT Activo FROM Usuarios WHERE Correo='beto@example.com'"                              # 0: sigue desactivado

Llamar Post "/admin/usuarios/$idBeto/reactivar" $null $a         # 200
```

### 4. Recuperación, restablecimiento y cambio de contraseña

```powershell
# RF-CA-09 recuperar: misma respuesta (200 y mismo mensaje) con correo activo, inexistente o sin activar. Formato inválido: 400
Llamar Post '/auth/recuperar' @{ correo = 'ana@example.com' }
Llamar Post '/auth/recuperar' @{ correo = 'nadie@example.com' }
Llamar Post '/auth/recuperar' @{ correo = 'carla@example.com' }
Llamar Post '/auth/recuperar' @{ correo = 'hola' }

# RF-CA-10 solo el correo activo genera un correo Pendiente en la cola (el envío NO ocurre dentro de la operación)
Sql "SELECT Destinatario, Estado FROM CorreosEnCola WHERE Asunto LIKE '%Recuperaci%'"

# RF-CA-10 cada código guarda cuándo se emitió y cuándo vence (30 minutos después)
Sql "SELECT FechaEmision, FechaVencimiento FROM TokensUnUso WHERE Tipo='RecuperacionPassword'"

# RF-CA-10 un código nuevo invalida el anterior; inexistente, usado o vencido: 400 y la contraseña no cambia
$c1 = CodigoRecuperacion 'ana@example.com'
Llamar Post '/auth/recuperar' @{ correo = 'ana@example.com' } | Out-Null
$c2 = CodigoRecuperacion 'ana@example.com'
Llamar Post '/auth/restablecer' @{ codigo = $c1; passwordNueva = $pw2 }          # 400: el primero quedó inválido
Llamar Post '/auth/restablecer' @{ codigo = 'inventado'; passwordNueva = $pw2 }   # 400

# RF-CA-14 contraseña débil: 400 y el código NO se consume
Llamar Post '/auth/restablecer' @{ codigo = $c2; passwordNueva = 'abc' }

# RF-CA-11 y RF-CA-12 restablecer: 200, guarda el nuevo hash, marca el código como usado y revoca TODAS las sesiones
$sesionVieja = Login 'ana@example.com' $pw
Llamar Post '/auth/restablecer' @{ codigo = $c2; passwordNueva = $pw2 }
Llamar Get '/auth/me' $null $sesionVieja                                          # 401
Llamar Post '/auth/login' @{ correo = 'ana@example.com'; password = $pw }         # 401: la contraseña anterior ya no sirve
Llamar Post '/auth/login' @{ correo = 'ana@example.com'; password = $pw2 }        # 200
Llamar Post '/auth/restablecer' @{ codigo = $c2; passwordNueva = $pw3 }           # 400: código ya usado

# RF-CA-10 código vencido: se fuerza el vencimiento y se intenta usar (400)
Llamar Post '/auth/recuperar' @{ correo = 'ana@example.com' } | Out-Null
$c3 = CodigoRecuperacion 'ana@example.com'
Sql "UPDATE TokensUnUso SET FechaVencimiento = DATEADD(MINUTE,-1,SYSUTCDATETIME()) WHERE Tipo='RecuperacionPassword' AND Usado=0 AND UsuarioId=(SELECT Id FROM Usuarios WHERE Correo='ana@example.com')" | Out-Null
Llamar Post '/auth/restablecer' @{ codigo = $c3; passwordNueva = $pw3 }

# RF-CA-22 cambiar contraseña con sesión: sin sesión 401; contraseña actual incorrecta 400 y nada cambia
$s1 = Login 'ana@example.com' $pw2; $s2 = Login 'ana@example.com' $pw2
Llamar Post '/auth/cambiar-password' @{ passwordActual = $pw2; passwordNueva = $pw3 }
Llamar Post '/auth/cambiar-password' @{ passwordActual = $pw3; passwordNueva = $pw3 } $s1
Llamar Post '/auth/cambiar-password' @{ passwordActual = $pw2; passwordNueva = 'abc' } $s1         # RF-CA-14: 400

# RF-CA-12 cambio correcto: 200 y se revocan TODAS las sesiones, incluida la actual
Llamar Post '/auth/cambiar-password' @{ passwordActual = $pw2; passwordNueva = $pw3 } $s1
Llamar Get '/auth/me' $null $s1                                                  # 401
Llamar Get '/auth/me' $null $s2                                                  # 401
Llamar Post '/auth/login' @{ correo = 'ana@example.com'; password = $pw3 }       # 200
```

### 5. Forzar restablecimiento (solo Administrador)

```powershell
# RF-CA-13 el Administrador invalida la contraseña de un usuario: revoca sus sesiones y le encola un código
$sf = Login 'ana@example.com' $pw3
Llamar Post "/admin/usuarios/$idAna/forzar-restablecimiento" $null $sf                       # 403 (Estándar)
Llamar Post "/admin/usuarios/$([guid]::NewGuid())/forzar-restablecimiento" $null $a          # 404
Llamar Post "/admin/usuarios/$idAdmin/forzar-restablecimiento" $null $a                      # 409 (a sí mismo)
Llamar Post "/admin/usuarios/$idAna/forzar-restablecimiento" $null $a                        # 200
Llamar Get '/auth/me' $null $sf                                                              # 401
Llamar Post '/auth/login' @{ correo = 'ana@example.com'; password = $pw3 }                   # 401: ya no puede entrar con su contraseña
Sql "SELECT TOP 1 Estado FROM CorreosEnCola WHERE Destinatario='ana@example.com' AND Asunto LIKE '%Restablecimiento%'"   # Pendiente
Llamar Post '/auth/restablecer' @{ codigo = (CodigoRecuperacion 'ana@example.com'); passwordNueva = $pw }   # 200
```

### 6. Envío de correos (MailWorker)

Hasta aquí los correos solo estaban en cola. Ahora los envía el worker.

#### Pruebas del worker con el SMTP apagado

En la ventana de pruebas (la misma donde definiste las funciones auxiliares), desde la raíz del repositorio (no pipes la salida a `Select -First`, porque cortaría el worker a medias). Todavía no abras el servidor SMTP de prueba:

```powershell
$env:ConnectionStrings__Default = "Server=localhost;Database=WhatAreWeEating;Trusted_Connection=True;TrustServerCertificate=True;"
$env:Smtp__Host = "127.0.0.1"; $env:Smtp__Port = "2525"; $env:Smtp__User = "usuario"
$env:Smtp__Password = "no-importa"; $env:Smtp__From = "no-reply@example.com"; $env:Smtp__EnableSsl = "false"

# RF-NOT-08 el SMTP caído no rompe la operación: los registros, recuperaciones y forzados de las secciones anteriores
# terminaron bien y sus correos están encolados como Pendiente
Sql "SELECT COUNT(*) AS Pendientes FROM CorreosEnCola WHERE Estado='Pendiente'"
# Con el SMTP caído el worker no puede enviar: el correo sigue Pendiente, suma un intento y guarda el motivo
# (sin contraseña ni traza). Tras 3 intentos fallidos queda Fallido (ver la sección «Notificaciones»)
dotnet run --project src/WhatAreWeEating.MailWorker
Sql "SELECT TOP 3 Destinatario, Estado, Intentos, LEFT(UltimoError,70) FROM CorreosEnCola WHERE Estado='Pendiente'"
```

#### Servidor SMTP de prueba local

Si no tienes un servidor SMTP real, abre **otra ventana de PowerShell**, pega esto y déjala abierta (se detiene con `Ctrl+C`). Acepta cualquier mensaje y no entrega nada a nadie:

```powershell
$l = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 2525); $l.Start()
while ($true) {
    $c = $l.AcceptTcpClient(); $s = $c.GetStream()
    $r = [IO.StreamReader]::new($s); $w = [IO.StreamWriter]::new($s); $w.AutoFlush = $true
    $w.NewLine = "`r`n"   # SMTP exige CRLF; en Linux y Mac el final de línea por defecto es otro
    $w.WriteLine('220 smtp-falso'); $datos = $false
    while (($linea = $r.ReadLine()) -ne $null) {
        if ($datos) { if ($linea -eq '.') { $datos = $false; $w.WriteLine('250 ok') }; continue }
        $u = $linea.ToUpper()
        if ($u.StartsWith('EHLO')) { $w.WriteLine('250 smtp-falso') }
        elseif ($u.StartsWith('DATA')) { $w.WriteLine('354 adelante'); $datos = $true }
        elseif ($u.StartsWith('QUIT')) { $w.WriteLine('221 adios'); break }
        else { $w.WriteLine('250 ok') }
    }
    $c.Close()
}
```

#### Pruebas del worker con el SMTP encendido

Con el servidor de prueba abierto, vuelve a la ventana de pruebas (conserva las variables `Smtp__*` definidas arriba):

```powershell
# RF-NOT-09 el proceso independiente toma los pendientes y los envía (una línea por correo) y termina al vaciar la cola
dotnet run --project src/WhatAreWeEating.MailWorker
Sql "SELECT COUNT(*) AS Pendientes FROM CorreosEnCola WHERE Estado='Pendiente'"      # 0
Sql "SELECT TOP 3 Destinatario, Estado, FechaEnvio FROM CorreosEnCola WHERE Estado='Enviado'"

# RF-NOT-12 un correo Enviado no se reenvía: una segunda ejecución no envía nada (Enviados=0)
dotnet run --project src/WhatAreWeEating.MailWorker

# RF-NOT-13 las credenciales SMTP se leen solo de variables de entorno: sin Smtp__* el worker termina con código 2
# y nombra las variables que faltan, sin valores
Remove-Item Env:Smtp__*; dotnet run --project src/WhatAreWeEating.MailWorker; $LASTEXITCODE
```

Con un SMTP real (por ejemplo Gmail, `smtp.gmail.com`, puerto `587`, `Smtp__EnableSsl = true` y una contraseña de aplicación) los mensajes llegan a las bandejas reales; usa correos tuyos.

### 7. Módulo de negocio: recetas y su máquina de estados

Una receta tiene un autor (Estándar) y pasa por una revisión del Administrador antes de publicarse. Estados en `src/WhatAreWeEating.Recetas/Enums/EstadoReceta.cs`, transiciones en `src/WhatAreWeEating.Recetas/Estados/TransicionesReceta.cs` y la tabla explicada en [docs/maquina-de-estados.md](docs/maquina-de-estados.md). La regla (tabla, rol y condición) se resuelve en un solo punto, `Receta.Transicionar`, y no comparte enums ni código con la máquina de permisos del Core (RF-NEG-09). Qué rol ejecuta cada operación está en `PoliciesCatalogo.cs` (RF-NEG-06): sin sesión responde 401 y con otro rol, 403.

Funcionalidades separables (RF-NEG-02), cada una con su método en `IRecetaService` y su endpoint:

| # | Funcionalidad | Endpoint | Rol |
| :--- | :--- | :--- | :--- |
| 1 | Crear receta (nace en `Borrador`) | `POST /recetas` | Estándar |
| 2 | Enviar a revisión | `POST /recetas/{id}/enviar-a-revision` | Estándar autor |
| 3 | Publicar | `POST /recetas/{id}/publicar` | Administrador |
| 4 | Rechazar con motivo | `POST /recetas/{id}/rechazar` | Administrador |
| 5 | Retomar una rechazada | `POST /recetas/{id}/retomar` | Estándar autor |
| 6 | Archivar (definitivo) | `POST /recetas/{id}/archivar` | Administrador |
| 7 | Consultar por estado | `GET /recetas/publicadas`, `/en-revision`, `/mias` | Estándar y Administrador / Administrador / Estándar |
| 8 | Guardar y ver la despensa | `PUT /despensa/ingredientes/{id}`, `GET /despensa` | Estándar |
| 9 | Recetas que se pueden preparar con la despensa | `GET /recetas/preparables` | Estándar con el permiso `recetas.consultar-preparables` |
| 10 | Editar el contenido de un borrador propio | `PUT /recetas/{id}` | Estándar autor |
| 11 | Borrar un borrador propio que nunca fue rechazado | `DELETE /recetas/{id}` | Estándar autor |
| 12 | Quitar un ingrediente de la despensa | `DELETE /despensa/ingredientes/{id}` | Estándar |
| 13 | Recetas casi preparables, con lo que falta de cada una | `GET /recetas/casi-preparables` | Estándar con el permiso `recetas.consultar-preparables` |

Para apoyar la creación, el Administrador da de alta categorías (`POST /categorias`) e ingredientes (`POST /ingredientes`); los lista cualquiera de los dos roles (sin sesión, 401). Solo el Administrador también los borra (`DELETE /categorias/{id}`, `DELETE /ingredientes/{id}`), con las reglas de [Borrar categorías e ingredientes](#borrar-categorías-e-ingredientes); no se pueden editar.

`GET /recetas/casi-preparables` devuelve las recetas publicadas que aún no se pueden preparar, de la que menos ingredientes falta a la que más. Cada una trae `faltantes`: `nombre`, `falta` (cantidad que falta, en la unidad de la receta), `unidad` y `motivo` (`Ausente`, `CantidadInsuficiente` o `UnidadDistinta`; en este último `falta` es la cantidad completa que pide la receta, porque no se convierten unidades). Las ya preparables no aparecen y se exige el mismo permiso.

La funcionalidad 9 usa Gestión de permisos: el Estándar solicita `recetas.consultar-preparables`, un Administrador lo aprueba y solo entonces puede ejecutarla. `RecetaService.ListarPreparablesAsync` consulta `IPermisoService.TienePermisoAsync` en cada llamada (RD-06). Requiere haber seguido las secciones 1 a 3: usa a Ana y a Beto (Estándar, activos) y al Administrador sembrado. Los ejemplos se pueden repetir tras la [limpieza](#limpieza-de-los-datos-de-prueba).

```powershell
$a  = Login 'admin@whatareweeating.test' $pw
$ta = Login 'ana@example.com' $pw
$tb = Login 'beto@example.com' $pw

# RF-NEG-06 sin sesión: 401. Un Estándar que llama una operación de Administrador: 403
Llamar Get '/recetas/publicadas'
Llamar Post '/categorias' @{ nombre = 'Prueba Postres' } $ta

# Catálogo de apoyo (Administrador): una categoría y dos ingredientes
$cat  = ((Llamar Post '/categorias' @{ nombre = 'Prueba Postres' } $a).Substring(4) | ConvertFrom-Json).id
$harina = ((Llamar Post '/ingredientes' @{ nombre = 'Prueba Harina'; unidadBase = 'g' } $a).Substring(4) | ConvertFrom-Json).id
$huevo  = ((Llamar Post '/ingredientes' @{ nombre = 'Prueba Huevo'; unidadBase = 'unidad' } $a).Substring(4) | ConvertFrom-Json).id

# RF-NEG-02 (1) Ana crea una receta: 201 y estado "Borrador". El Administrador no crea recetas: 403
$cuerpo = @{ nombre = 'Prueba Bizcocho'; instrucciones = 'Mezclar y hornear.'; categoriaId = $cat
             ingredientes = @(@{ ingredienteId = $harina; cantidad = 300 }, @{ ingredienteId = $huevo; cantidad = 3 }) }
$r = Llamar Post '/recetas' $cuerpo $ta; $r
$id = ($r.Substring(4) | ConvertFrom-Json).id
Llamar Post '/recetas' $cuerpo $a
# RD-07 entrada inválida: 400 (nombre vacío, cantidad negativa); cuerpo roto o con tipos incorrectos: 400, nunca 500
Llamar Post '/recetas' @{ nombre = '  '; instrucciones = 'x'; categoriaId = $cat } $ta
Llamar Post '/recetas' @{ nombre = 'X'; instrucciones = 'x'; categoriaId = $cat; ingredientes = @(@{ ingredienteId = $harina; cantidad = -1 }) } $ta
Llamar Post '/recetas' @{ nombre = 5 } $ta

# RF-NEG-04 transición prohibida: una receta en Borrador no se publica (Borrador -> Publicada). 409 y sigue en Borrador
Llamar Post "/recetas/$id/publicar" $null $a
Llamar Get '/recetas/mias' $null $ta
# Condición: solo el autor la envía. Beto (Estándar, no autor): 403 y sigue en Borrador
Llamar Post "/recetas/$id/enviar-a-revision" $null $tb
# Un Administrador tampoco: 403 (la ruta es del rol Estándar)
Llamar Post "/recetas/$id/enviar-a-revision" $null $a

# (2) Ana envía a revisión: 200 "EnRevision". Enviarla otra vez: 409 (EnRevision -> EnRevision no existe)
Llamar Post "/recetas/$id/enviar-a-revision" $null $ta
Llamar Post "/recetas/$id/enviar-a-revision" $null $ta
# (7) El Administrador ve las que esperan revisión; un Estándar no: 403. Aún no hay publicadas visibles
Llamar Get '/recetas/en-revision' $null $a
Llamar Get '/recetas/en-revision' $null $ta
Llamar Get '/recetas/publicadas' $null $tb

# (4) Rechazar exige motivo: sin motivo 400 y sigue EnRevision. Con motivo: 200 "Rechazada" y el motivo guardado
Llamar Post "/recetas/$id/rechazar" @{ motivo = '  ' } $a
Llamar Post "/recetas/$id/rechazar" @{ motivo = 'Faltan las cantidades de azucar' } $a
# Un Estándar no revisa: 403
Llamar Post "/recetas/$id/publicar" $null $ta
# (5) Beto no puede retomar la receta de Ana: 403. Ana sí: 200 y vuelve a "Borrador"
Llamar Post "/recetas/$id/retomar" $null $tb
Llamar Post "/recetas/$id/retomar" $null $ta

# (3) Ciclo completo: Ana la reenvía y el Administrador la publica: 200 "Publicada"; ahora todos la ven
Llamar Post "/recetas/$id/enviar-a-revision" $null $ta
Llamar Post "/recetas/$id/publicar" $null $a
Llamar Get '/recetas/publicadas' $null $tb

# RF-NEG-05 estado terminal: (6) el Administrador archiva (200) y de Archivada no se sale.
# Publicar, retomar o archivar otra vez: 409 y sigue "Archivada"
Llamar Post "/recetas/$id/archivar" $null $a
Llamar Post "/recetas/$id/publicar" $null $a
Llamar Post "/recetas/$id/archivar" $null $a
Llamar Get '/recetas/mias' $null $ta
```

La despensa y la funcionalidad que pide permiso (se crea otra receta publicada para tener qué preparar):

```powershell
# (1)(2)(3) otra receta de Ana, publicada
$cuerpo.nombre = 'Prueba Panqueque'
$id2 = ((Llamar Post '/recetas' $cuerpo $ta).Substring(4) | ConvertFrom-Json).id
Llamar Post "/recetas/$id2/enviar-a-revision" $null $ta | Out-Null
Llamar Post "/recetas/$id2/publicar" $null $a | Out-Null

# (8) Beto guarda su despensa: 200. Cantidad negativa o ingrediente inexistente: 400
Llamar Put "/despensa/ingredientes/$harina" @{ cantidad = 500; unidad = 'g' } $tb
Llamar Put "/despensa/ingredientes/$huevo" @{ cantidad = 6 } $tb
Llamar Put "/despensa/ingredientes/$huevo" @{ cantidad = -1 } $tb
Llamar Put "/despensa/ingredientes/$([guid]::NewGuid())" @{ cantidad = 1; unidad = 'g' } $tb
Llamar Get '/despensa' $null $tb

# (9) Sin el permiso concedido: 403 aunque tenga sesión y rol
Llamar Get '/recetas/preparables' $null $tb
# Beto lo solicita: 201 "Pendiente". Mientras no se apruebe, sigue en 403
$r = Llamar Post '/permisos/solicitudes' @{ permiso = 'recetas.consultar-preparables' } $tb; $r
$idSol = ($r.Substring(4) | ConvertFrom-Json).id
Llamar Get '/recetas/preparables' $null $tb
# El Administrador aprueba: 200 "Aplicada". Ahora sí: 200 con "Prueba Panqueque" (Beto tiene 500 g de harina y 6 huevos)
Llamar Post "/permisos/solicitudes/$idSol/aprobar" $null $a
Llamar Get '/recetas/preparables' $null $tb
# Si Beto baja la harina a 100 g ya no le alcanza: 200 con lista vacía
Llamar Put "/despensa/ingredientes/$harina" @{ cantidad = 100; unidad = 'g' } $tb | Out-Null
Llamar Get '/recetas/preparables' $null $tb

# RD-09 los datos del negocio están en la base y sobreviven a reiniciar la API
Sql "SELECT Nombre, Estado, MotivoRechazo FROM Recetas WHERE Nombre LIKE 'Prueba %' ORDER BY Nombre"
```

Tras detener y volver a lanzar la API, `Llamar Get '/recetas/mias' $null $ta` (con un token nuevo) sigue mostrando las dos recetas y sus estados.

#### Editar y borrar recetas, quitar de la despensa (funcionalidades 10 a 12)

Reglas (viven en `Receta.PuedeEditar` y `Receta.PuedeBorrar`, no en los endpoints):

| Operación | Quién | Cuándo | Si no se cumple |
| :--- | :--- | :--- | :--- |
| `PUT /recetas/{id}` (reemplaza nombre, descripción, instrucciones, categoría e ingredientes con las mismas validaciones que crear) | Solo el autor | Solo en `Borrador` (una rechazada se retoma primero) | 403 no es el autor · 404 no existe · 409 no está en `Borrador` · 400 datos inválidos |
| `DELETE /recetas/{id}` (204 sin cuerpo) | Solo el autor | Solo en `Borrador` **que nunca fue rechazada** | 403 · 404 · 409 (otro estado, o ya tuvo un rechazo) |
| `DELETE /despensa/ingredientes/{id}` (204 sin cuerpo) | Solo el dueño de esa despensa | Con cualquier cantidad, incluso agotado | 404 si ese ingrediente no está en **su** despensa (el id de otro usuario no encuentra nada) |

Una receta con motivo de rechazo no se borra porque el reporte de aprobación cuenta ese rechazo (RF-REP-02): borrarla borraría la decisión. Las demás se corrigen editando el borrador o copiándolas como receta nueva. Si dos peticiones chocan (por ejemplo, editar o borrar a la vez que se envía a revisión), gana una y la otra recibe 409 o 404, sin errores 500 ni cambios a medias; `Recetas.MotivoRechazo` es un token de concurrencia además de `Estado` porque, tras enviar, rechazar y retomar, el estado vuelve a `Borrador` y solo el motivo delata el cambio.

Para provocarlo, con Ana y Beto de las secciones anteriores y `$ta`, `$tb`, `$a`, `$cat`, `$harina` ya definidos (en la sección 7):

```powershell
$cuerpo = @{ nombre = 'Prueba Pan'; instrucciones = 'Hornear.'; categoriaId = $cat; ingredientes = @(@{ ingredienteId = $harina; cantidad = 100; unidad = 'g' }) }
$idPan = ((Llamar Post '/recetas' $cuerpo $ta).Substring(4) | ConvertFrom-Json).id

# Editar: 200 con el contenido nuevo. Beto (no es el autor): 403. El Administrador (rol): 403. Inexistente: 404
$cuerpo.nombre = 'Prueba Pan integral'; $cuerpo.ingredientes[0].cantidad = 250
Llamar Put "/recetas/$idPan" $cuerpo $ta
Llamar Put "/recetas/$idPan" $cuerpo $tb
Llamar Put "/recetas/$idPan" $cuerpo $a
Llamar Put "/recetas/$([guid]::NewGuid())" $cuerpo $ta
# Nombre de 201 caracteres: 400 (no 500)
$largo = $cuerpo.Clone(); $largo.nombre = 'a' * 201
Llamar Put "/recetas/$idPan" $largo $ta

# Borrar: Beto 403; el autor 204; otra vez 404
Llamar Delete "/recetas/$idPan" $null $tb
Llamar Delete "/recetas/$idPan" $null $ta
Llamar Delete "/recetas/$idPan" $null $ta

# Fuera de Borrador no se edita ni se borra: 409. Rechazada y retomada se edita (200) pero no se borra (409)
$idRev = ((Llamar Post '/recetas' $cuerpo $ta).Substring(4) | ConvertFrom-Json).id
Llamar Post "/recetas/$idRev/enviar-a-revision" $null $ta | Out-Null
Llamar Put "/recetas/$idRev" $cuerpo $ta
Llamar Delete "/recetas/$idRev" $null $ta
Llamar Post "/recetas/$idRev/rechazar" @{ motivo = 'falta sal' } $a | Out-Null
Llamar Post "/recetas/$idRev/retomar" $null $ta | Out-Null
Llamar Put "/recetas/$idRev" $cuerpo $ta
Llamar Delete "/recetas/$idRev" $null $ta

# Despensa: Beto la tiene (sección anterior). Ana no: 404. Beto quita su harina: 204; otra vez: 404
Llamar Delete "/despensa/ingredientes/$harina" $null $ta
Llamar Delete "/despensa/ingredientes/$harina" $null $tb
Llamar Delete "/despensa/ingredientes/$harina" $null $tb
Llamar Get '/despensa' $null $tb
```

En la web: «Mis recetas» muestra **Editar** y **Borrar** (con confirmación) en los borradores, y **Borrar** solo si nunca fueron rechazados; «Mi despensa» muestra **Quitar** en cada ingrediente. Pruebas: `dotnet test WhatAreWeEating.slnx --filter "FullyQualifiedName~RecetaEditarBorrar|FullyQualifiedName~DespensaQuitar"` y `npm test` en `web/`.

#### Borrar categorías e ingredientes

Solo el Administrador (operaciones `recetas.categorias.borrar` y `recetas.ingredientes.borrar` en `PoliciesCatalogo`). No se pueden editar. Un elemento se borra solo si nadie lo usa:

| Operación | Cuándo se puede | Respuesta |
| :--- | :--- | :--- |
| `DELETE /categorias/{id}` | Ninguna receta (de cualquier estado) la usa | 204 sin cuerpo · 404 no existe · 409 tiene recetas · 403 si no es Administrador |
| `DELETE /ingredientes/{id}` | Ninguna receta ni despensa lo usa | 204 sin cuerpo · 404 no existe · 409 está en una receta o despensa · 403 si no es Administrador |

Las claves foráneas son `Restrict`: la base misma impide borrar algo en uso. `RecetaService` comprueba el uso antes de borrar y, si otra petición lo toma entre la comprobación y el guardado (por ejemplo, alguien crea una receta con esa categoría), traduce el rechazo de la clave foránea a 409; si la otra petición lo borró primero, a 404. En el otro sentido, crear o editar una receta (o guardar en la despensa) con un elemento que se borró justo antes de guardar responde 400 «ya no existe», nunca 500. El borrado no se registra en la auditoría: sumar `Categoria` e `Ingrediente` a las entidades filtrables cambiaría el contrato del historial (hoy `?entidad=Categoria` responde 400).

Con `$a` (Administrador), `$ta` (Estándar) y `$cat`, `$harina` de la sección 7, donde `$cat` ya tiene la receta de Ana si no la borró:

```powershell
# Estándar: 403. Sin token: 401
Llamar Delete "/categorias/$cat" $null $ta
Llamar Delete "/ingredientes/$harina" $null $ta

# En uso: 409 con el motivo («tiene recetas asociadas» / «está en recetas o en la despensa de algún usuario»)
$idPan = ((Llamar Post '/recetas' @{ nombre = 'Prueba Pan'; instrucciones = 'Hornear.'; categoriaId = $cat; ingredientes = @(@{ ingredienteId = $harina; cantidad = 100; unidad = 'g' }) } $ta).Substring(4) | ConvertFrom-Json).id
Llamar Delete "/categorias/$cat" $null $a
Llamar Delete "/ingredientes/$harina" $null $a

# Libres: se crean y se borran, 204; la segunda vez, 404. Un id inventado: 404
$libre = ((Llamar Post '/categorias' @{ nombre = 'Prueba Libre' } $a).Substring(4) | ConvertFrom-Json).id
Llamar Delete "/categorias/$libre" $null $a
Llamar Delete "/categorias/$libre" $null $a
$sal = ((Llamar Post '/ingredientes' @{ nombre = 'Prueba Sal'; unidadBase = 'g' } $a).Substring(4) | ConvertFrom-Json).id
Llamar Delete "/ingredientes/$sal" $null $a
Llamar Delete "/ingredientes/$([guid]::NewGuid())" $null $a

# Al borrar la receta, la categoría y el ingrediente quedan libres: 204
Llamar Delete "/recetas/$idPan" $null $ta
Llamar Delete "/categorias/$cat" $null $a
```

Con `curl`: `curl -X DELETE http://localhost:5228/categorias/<id> -H "Authorization: Bearer $TAD"` (el mismo patrón para `/ingredientes/<id>`; `-i` muestra el código). En la web, «Catálogos» muestra **Eliminar** (con confirmación) en cada categoría e ingrediente y el mensaje del 409 si está en uso. Pruebas: `dotnet test WhatAreWeEating.slnx --filter "FullyQualifiedName~CatalogosBorrar"` y `npm test` en `web/`.

### 8. Gestión de permisos

Un usuario solicita un permiso del catálogo (`src/WhatAreWeEating.Core/Permisos/CatalogoPermisos.cs`; hoy existen dos: `directorio.consultar`, que habilita `GET /directorio`, y `recetas.consultar-preparables`, que habilita `GET /recetas/preparables`). Un Administrador lo aprueba o lo rechaza. Estados en `src/WhatAreWeEating.Core/Enums/EstadoSolicitudPermiso.cs` y transiciones en `src/WhatAreWeEating.Core/Permisos/TransicionesSolicitudPermiso.cs` (único punto donde se declaran, RD-04):

| Desde | Hacia |
| :--- | :--- |
| Pendiente | Aprobada, Rechazada |
| Aprobada | Aplicada |
| Aplicada, Rechazada | (terminales: ninguna) |

Requiere haber seguido las secciones 1 a 3: usa a Ana y a Beto (Estándar, activos) y al Administrador sembrado. La autorización está en `PoliciesCatalogo.cs` y se verifica en el servidor en cada petición (RD-06). Las respuestas de solicitud muestran `estado`, `resueltaPorId`, `fechaResolucion`, `motivoRechazo` y `fechaAplicacion`.

> **Aprobar y aplicar ocurren en la misma operación (RF-GP-05).** La solicitud pasa por `Aprobada` y termina en `Aplicada` antes de que la API responda, por eso la respuesta de aprobar muestra `estado: "Aplicada"`. El quién y el cuándo de la aprobación (RF-GP-03) son `resueltaPorId` y `fechaResolucion`; el cuándo de la aplicación es `fechaAplicacion`.

```powershell
$a  = Login 'admin@whatareweeating.test' $pw
$ta = Login 'ana@example.com' $pw
$tb = Login 'beto@example.com' $pw

# Sin el permiso, la acción que habilita está cerrada: 403
Llamar Get '/directorio' $null $ta

# RF-GP-01 un Estándar crea una solicitud: 201 y estado "Pendiente"
$r = Llamar Post '/permisos/solicitudes' @{ permiso = 'directorio.consultar' } $ta; $r
$idAna = ($r.Substring(4) | ConvertFrom-Json).id
# Una segunda solicitud igual mientras hay una pendiente: 409. Un permiso que no existe: 400
Llamar Post '/permisos/solicitudes' @{ permiso = 'directorio.consultar' } $ta
Llamar Post '/permisos/solicitudes' @{ permiso = 'inventado' } $ta

# RF-GP-02 el Administrador ve las pendientes de todos (200, aparece la de Ana). Un Estándar no puede: 403
Llamar Get '/permisos/solicitudes' $null $a
Llamar Get '/permisos/solicitudes' $null $ta
# Cada usuario solo ve las suyas: Beto no ve la de Ana (200 con lista vacía)
Llamar Get '/permisos/solicitudes/mias' $null $tb

# Un Estándar tampoco puede resolver solicitudes ajenas: 403
Llamar Post "/permisos/solicitudes/$idAna/aprobar" $null $tb

# RF-GP-07 nadie resuelve su propia solicitud: el Administrador crea la suya e intenta aprobarla y rechazarla (409 las dos)
$r = Llamar Post '/permisos/solicitudes' @{ permiso = 'directorio.consultar' } $a
$idAdmin = ($r.Substring(4) | ConvertFrom-Json).id
Llamar Post "/permisos/solicitudes/$idAdmin/aprobar" $null $a
Llamar Post "/permisos/solicitudes/$idAdmin/rechazar" @{ motivo = 'x' } $a

# RF-GP-04 rechazar sin motivo escrito no se completa: 400 (la solicitud sigue Pendiente)
Llamar Post "/permisos/solicitudes/$idAna/rechazar" @{ motivo = '   ' } $a
Llamar Post "/permisos/solicitudes/$idAna/rechazar" @{} $a
# RD-07 cuerpo roto o con tipos incorrectos: 400, nunca 500
Llamar Post "/permisos/solicitudes/$idAna/rechazar" @{ motivo = 5 } $a

# RF-GP-04 rechazar con motivo: 200, "Rechazada", con el motivo y quién resolvió. Beto solicita y se la rechazan
$r = Llamar Post '/permisos/solicitudes' @{ permiso = 'directorio.consultar' } $tb
$idBeto = ($r.Substring(4) | ConvertFrom-Json).id
Llamar Post "/permisos/solicitudes/$idBeto/rechazar" @{ motivo = 'No lo necesita' } $a
# RF-GP-06 de Rechazada no se sale: aprobarla da 409 y la solicitud sigue "Rechazada"
Llamar Post "/permisos/solicitudes/$idBeto/aprobar" $null $a
Llamar Get '/permisos/solicitudes/mias' $null $tb
Llamar Get '/directorio' $null $tb                               # 403: Beto no recibió el permiso

# RF-GP-03 y RF-GP-05 el Administrador aprueba la de Ana: 200, estado "Aplicada" (aprobada y aplicada en la misma operación),
# con resueltaPorId (quién) y fechaResolucion (cuándo)
Llamar Post "/permisos/solicitudes/$idAna/aprobar" $null $a
# RF-GP-06 aprobar dos veces la misma solicitud: 409 y nada cambia
Llamar Post "/permisos/solicitudes/$idAna/aprobar" $null $a
# RF-GP-05 sin ningún paso manual adicional, Ana ya ejecuta la acción que pidió: 200 con el directorio
Llamar Get '/directorio' $null $ta

# Una solicitud que no existe: 404
Llamar Post "/permisos/solicitudes/$([guid]::NewGuid())/aprobar" $null $a

# RD-09 las solicitudes están en la base y sobreviven a reiniciar la API
Sql "SELECT Estado, MotivoRechazo FROM SolicitudesPermiso ORDER BY FechaCreacion"
Sql "SELECT COUNT(*) FROM PermisosConcedidos WHERE Permiso = 'directorio.consultar'"    # 1: el permiso de Ana (aunque hayas hecho antes la sección 7)
```

Para comprobar el reinicio, detén la API (Ctrl+C en la ventana 1), vuelve a lanzarla con `dotnet run --project src/WhatAreWeEating.Api` y repite `Llamar Get '/permisos/solicitudes/mias' $null $ta` con un token nuevo (`$ta = Login 'ana@example.com' $pw`): las solicitudes de Ana siguen ahí y `Llamar Get '/directorio' $null $ta` sigue dando 200.

### Limpieza de los datos de prueba

Borra solo lo creado por estos ejemplos (usuarios `@example.com` y las recetas, despensas, categorías e ingredientes de prueba, cuyos nombres empiezan por `Prueba `; el Administrador sembrado usa otro dominio y no se borra), en este orden por las claves foráneas:

```powershell
$in = "(SELECT Id FROM Usuarios WHERE Correo LIKE '%@example.com')"
Sql "DELETE FROM DespensaIngredientes WHERE DespensaId IN (SELECT Id FROM Despensas WHERE UsuarioId IN $in); DELETE FROM Despensas WHERE UsuarioId IN $in; DELETE FROM RecetaIngredientes WHERE RecetaId IN (SELECT Id FROM Recetas WHERE AutorId IN $in); DELETE FROM Recetas WHERE AutorId IN $in; DELETE FROM Ingredientes WHERE Nombre LIKE 'Prueba %'; DELETE FROM Categorias WHERE Nombre LIKE 'Prueba %'" | Out-Null
Sql "DELETE FROM PermisosConcedidos WHERE UsuarioId IN $in OR SolicitudId IN (SELECT Id FROM SolicitudesPermiso WHERE SolicitanteId IN $in OR ResueltaPorId IN $in); DELETE FROM SolicitudesPermiso WHERE SolicitanteId IN $in OR ResueltaPorId IN $in" | Out-Null
Sql "DELETE FROM Sesiones WHERE UsuarioId IN $in; DELETE FROM TokensUnUso WHERE UsuarioId IN $in; DELETE FROM CorreosEnCola WHERE Destinatario LIKE '%@example.com'; DELETE FROM Usuarios WHERE Correo LIKE '%@example.com'" | Out-Null
```

Si tu base ya tiene usuarios reales con correos `@example.com`, no ejecutes esta limpieza tal cual.

### Errores inesperados no se filtran (RD-08)

`ErrorHandlingMiddleware` va primero en la tubería de la API. Un fallo que ninguna regla previó responde `500` con un mensaje genérico en JSON, sin textos de la excepción, trazas, SQL ni datos de conexión, también en `Development`; el detalle queda solo en el registro del servidor. Un cuerpo JSON roto o con tipos incorrectos responde `400`.

Para provocarlo con la pila levantada, detén la base y llama a una ruta que la necesite:

```powershell
docker compose stop db
curl.exe -i -X POST http://localhost:5228/auth/login -H "Content-Type: application/json" --data-raw '{\"correo\":\"a@example.com\",\"password\":\"x\"}'
curl.exe -i -X POST http://localhost:5228/auth/login -H "Content-Type: application/json" --data-raw '{rota'
docker compose start db
```

Se espera `500` con «Ha ocurrido un error inesperado…» y luego `400` con «La solicitud no es válida…». La prueba automática está en `ErrorHandlingMiddlewareTests`.

---

## Diseño de componentes

### Diagrama de componentes

```mermaid
flowchart TB

    subgraph CORE["CORE"]
        direction LR

        ACC["Control de acceso"]
        PERM["Gestión de permisos"]
        DOC["Manejador de documentos"]
    end

    REC["Gestión de recetas"]

    subgraph CORE2["CORE"]
        direction LR

        NOTI["Notificaciones"]
        REP["Reportes"]
        AUD["Auditoría"]
    end

    REC -->|"quién es y qué rol"| ACC
    REC -->|"gestionar documentos"| DOC
    REC -->|"notificar resultado de revisión"| NOTI
    REC -->|"solicitar información agregada"| REP
    REC -.->|"registrar evento"| AUD

    PERM -->|"avisa al solicitante"| NOTI
```

Todas las flechas van del módulo de negocio hacia el Core, nunca al revés: si se elimina `Negocio`, el Core sigue construyéndose y ejecutándose (RD-03). La relación con Auditoría se dibuja punteada porque esa pieza solo registra eventos, no orquesta ninguna operación.

### Interfaces del Core

**Control de acceso** — decide quién es el usuario, qué rol tiene, y si puede ejecutar la operación que está pidiendo.
- `Registrar(nombre, correo, contraseña)`
- `IniciarSesion(correo, contraseña) → credencial`
- `ObtenerUsuarioAutenticado(credencial) → usuario, rol`
- `CambiarRol(usuarioId, nuevoRol)` — solo Administrador
- `IniciarRecuperacion(correo)` / `RestablecerContraseña(código, nueva)`
- `ForzarRestablecimiento(usuarioId)` — solo Administrador
- `Autorizar(credencial, rolRequerido) → permitido/rechazado`

**Gestión de permisos** — gobierna el ciclo de vida de una solicitud de permiso (Pendiente → Aprobada/Rechazada → Aplicada), sin saber nada de recetas ni de auditoría.
- `CrearSolicitud(solicitanteId, permisoSolicitado)`
- `ListarPendientes(solicitanteId?)`
- `Aprobar(solicitudId, aprobadorId)`
- `Rechazar(solicitudId, aprobadorId, motivo)`

**Manejador de documentos** — guarda, lista y da de baja lógica archivos asociados a cualquier entidad del sistema, sin saber qué representa cada archivo.
- `Subir(archivo, usuarioId) → documentoId`
- `Listar(usuarioId)`
- `Descargar(documentoId, usuarioId)`
- `EliminarLogico(documentoId, usuarioId)`

**Notificaciones** — entrega un mensaje a un usuario por los canales disponibles (interno + correo) y administra la cola de envío.
- `Notificar(destinatarioId, tipo, mensaje)`
- `ListarPropias(usuarioId) → notificaciones`
- `MarcarLeida(notificacionId, usuarioId)`
- `DesactivarCanalCorreo(usuarioId)`
- `ProcesarCola()` — proceso independiente que envía lo pendiente

**Reportes** — responde preguntas agregadas sobre el Core y sobre el negocio, filtradas por rol y por rango de fechas; nunca devuelve listados crudos.
- `ReporteCore(tipo, rango, solicitante) → datos agregados`
- `ReporteNegocio(tipo, rango, solicitante) → datos agregados`

**Auditoría** — deja constancia inmutable de quién hizo qué, cuándo y con qué valores; de solo escritura desde afuera, de solo lectura filtrada hacia el Administrador.
- `Registrar(usuarioId, acción, entidad, entidadId, valorAnterior, valorNuevo)`
- `Consultar(usuarioId?, entidad?, rango) → registros` — solo Administrador

### Modelo de entidades del negocio

```mermaid
erDiagram
    CATEGORIA ||--o{ RECETA : clasifica
    RECETA ||--o{ RECETA_INGREDIENTE : contiene
    INGREDIENTE ||--o{ RECETA_INGREDIENTE : "se usa en"
    DESPENSA ||--o{ DESPENSA_INGREDIENTE : contiene
    INGREDIENTE ||--o{ DESPENSA_INGREDIENTE : "disponible en"

    CATEGORIA {
        Guid id
        string nombre
    }
    RECETA {
        Guid id
        string nombre
        string descripcion
        string instrucciones
        Guid autorId
        string estado
        string motivoRechazo
        Guid categoriaId
    }
    INGREDIENTE {
        Guid id
        string nombre
    }
    DESPENSA {
        Guid id
        Guid usuarioId
    }
    RECETA_INGREDIENTE {
        Guid recetaId
        Guid ingredienteId
        decimal cantidad
        string unidad
    }
    DESPENSA_INGREDIENTE {
        Guid despensaId
        Guid ingredienteId
        decimal cantidadDisponible
        string unidad
    }
```

`RecetaIngrediente` y `DespensaIngrediente` son entidades propias, no solo llaves foráneas cruzadas: cada una guarda `cantidad`/`unidad`, dato que la funcionalidad de "qué recetas puedo preparar" necesita para comparar disponibilidad contra requerimiento (RF-NEG-01). `Despensa.usuarioId` referencia a `Usuario` del Core sin dibujar esa entidad aquí — el negocio conoce el id, pero no es dueño de esa entidad (RD-03 aplicado al modelo de datos).