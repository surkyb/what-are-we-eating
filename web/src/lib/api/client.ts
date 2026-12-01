/**
 * Cliente HTTP de la API .NET. Es el único punto que habla con el backend.
 * La autorización la decide siempre la API; aquí solo se envía el token.
 *
 * Las llamadas van a `/api/...` y el proxy de Vite quita ese prefijo (la API no configura CORS).
 */

const CLAVE_TOKEN = "waw.token";
const PREFIJO = "/api";

export class ApiError extends Error {
  readonly status: number;
  constructor(status: number, message: string) {
    super(message);
    this.name = "ApiError";
    this.status = status;
  }
}

type EventoSesion = "iniciada" | "cerrada";
const oyentes = new Set<(evento: EventoSesion) => void>();

export function obtenerToken(): string | null {
  if (typeof window === "undefined") return null;
  return window.sessionStorage.getItem(CLAVE_TOKEN);
}

const AVISO_SESION_RECHAZADA =
  "Tu sesión ya no es válida. Inicia sesión de nuevo; lo que no habías guardado no se conservó.";
let sesionRechazada = false;

/** Explica en el ingreso por qué se cerró la sesión, si la cerró un rechazo de la API. */
export function avisoDeSesion(): string | undefined {
  return sesionRechazada ? AVISO_SESION_RECHAZADA : undefined;
}

export function guardarToken(token: string): void {
  sesionRechazada = false;
  window.sessionStorage.setItem(CLAVE_TOKEN, token);
  oyentes.forEach((avisar) => avisar("iniciada"));
}

/** Borra la sesión de este navegador (no llama a la API). */
export function limpiarSesion(): void {
  if (obtenerToken() === null) return;
  window.sessionStorage.removeItem(CLAVE_TOKEN);
  oyentes.forEach((avisar) => avisar("cerrada"));
}

export function alCambiarSesion(oyente: (evento: EventoSesion) => void): () => void {
  oyentes.add(oyente);
  return () => {
    oyentes.delete(oyente);
  };
}

/** Id del usuario según el claim `sub` del token. `/auth/me` no lo devuelve. Solo sirve para la pantalla. */
export function idDeUsuarioActual(): string {
  const carga = obtenerToken()?.split(".")[1];
  if (!carga) return "";
  try {
    const json = atob(carga.replace(/-/g, "+").replace(/_/g, "/"));
    const { sub } = JSON.parse(json) as { sub?: unknown };
    return typeof sub === "string" ? sub : "";
  } catch {
    return "";
  }
}

export interface OpcionesPeticion {
  metodo?: "GET" | "POST" | "PUT" | "DELETE";
  /** Objeto que se envía como JSON, o `FormData` para subir archivos. */
  cuerpo?: unknown;
  /** `false` en las rutas públicas (registro, login, recuperación…). */
  conSesion?: boolean;
}

async function enviar(ruta: string, opciones: OpcionesPeticion): Promise<Response> {
  const { metodo = "GET", cuerpo, conSesion = true } = opciones;
  const cabeceras = new Headers({ Accept: "application/json" });
  const token = conSesion ? obtenerToken() : null;
  if (token) cabeceras.set("Authorization", `Bearer ${token}`);

  let carga: BodyInit | null = null;
  if (cuerpo instanceof FormData) {
    carga = cuerpo;
  } else if (cuerpo !== undefined) {
    cabeceras.set("Content-Type", "application/json");
    carga = JSON.stringify(cuerpo);
  }

  let respuesta: Response;
  try {
    respuesta = await fetch(`${PREFIJO}${ruta}`, {
      method: metodo,
      headers: cabeceras,
      body: carga,
    });
  } catch {
    throw new ApiError(
      0,
      "No se pudo conectar con el servidor. Verifica tu conexión e intenta de nuevo.",
    );
  }

  if (respuesta.ok) return respuesta;

  // Una sesión rechazada solo se cierra si la petición usó el token que sigue guardado.
  if (respuesta.status === 401 && token && token === obtenerToken()) {
    // Al cerrar sesión, un 401 no es algo que haya que explicar.
    sesionRechazada = ruta !== "/auth/logout";
    limpiarSesion();
  }
  throw new ApiError(respuesta.status, await mensajeDeError(respuesta));
}

/** La API usa `{mensaje}` en las rutas y `{status,message}` en el middleware global. */
async function mensajeDeError(respuesta: Response): Promise<string> {
  try {
    const datos = (await respuesta.json()) as { mensaje?: unknown; message?: unknown };
    if (typeof datos.mensaje === "string" && datos.mensaje) return datos.mensaje;
    if (typeof datos.message === "string" && datos.message) return datos.message;
  } catch {
    // La respuesta no trae JSON: se usa el texto según el código.
  }
  switch (respuesta.status) {
    case 401:
      return "La sesión no es válida. Inicia sesión de nuevo.";
    case 403:
      return "No tienes permiso para realizar esta acción.";
    case 404:
      return "No se encontró lo solicitado.";
    case 413:
      return "El archivo supera el tamaño máximo permitido.";
    case 502:
    case 504:
      return "No se pudo conectar con el servidor. Comprueba que la API esté encendida.";
    default:
      return "No fue posible completar la solicitud.";
  }
}

export async function pedir<T>(ruta: string, opciones: OpcionesPeticion = {}): Promise<T> {
  const respuesta = await enviar(ruta, opciones);
  const texto = await respuesta.text();
  if (!texto) return undefined as T;
  try {
    return JSON.parse(texto) as T;
  } catch {
    // Suele pasar cuando falta el proxy y responde la propia web en lugar de la API.
    throw new ApiError(
      respuesta.status,
      "El servidor respondió algo que no se pudo leer. Comprueba la dirección de la API.",
    );
  }
}

export async function descargar(ruta: string): Promise<Blob> {
  return (await enviar(ruta, {})).blob();
}

/** Arma `?a=1&b=2` omitiendo valores vacíos. */
export function consulta(parametros: Record<string, string | boolean | null | undefined>): string {
  const q = new URLSearchParams();
  for (const [clave, valor] of Object.entries(parametros)) {
    const texto = typeof valor === "boolean" ? String(valor) : valor?.trim();
    if (texto) q.set(clave, texto);
  }
  const salida = q.toString();
  return salida ? `?${salida}` : "";
}
