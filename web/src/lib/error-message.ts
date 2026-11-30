/**
 * Extrae un mensaje legible de errores devueltos por server functions o red.
 */
export function leerError(
  error: unknown,
  fallback = "No fue posible completar la solicitud.",
): string {
  if (!error) return fallback;
  if (typeof error === "string") return error || fallback;
  if (error instanceof Error) {
    const msg = error.message?.trim();
    if (!msg) return fallback;
    if (msg.includes("Failed to fetch") || msg.includes("NetworkError")) {
      return "No se pudo conectar con el servidor. Verifica tu conexión e intenta de nuevo.";
    }
    if (msg.startsWith("Unauthorized")) {
      return "La sesión no es válida. Inicia sesión de nuevo.";
    }
    return msg;
  }
  if (typeof error === "object") {
    const obj = error as { mensaje?: unknown; message?: unknown };
    if (typeof obj.mensaje === "string" && obj.mensaje) return obj.mensaje;
    if (typeof obj.message === "string" && obj.message) return obj.message;
  }
  return fallback;
}
