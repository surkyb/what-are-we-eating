/**
 * En producción no existe el proxy de Vite: el propio servidor del front reenvía /api/... a la
 * API .NET, que no configura CORS. En desarrollo el proxy de Vite atiende antes que esto.
 */
const PREFIJO = "/api";

export function direccionEnLaApi(urlDelFront: string, apiUrl: string): string | null {
  const { pathname, search } = new URL(urlDelFront);
  if (!pathname.startsWith(`${PREFIJO}/`)) return null;
  // Se une como texto: con `new URL(ruta, base)`, una ruta «//otro-sitio» cambiaría el servidor.
  return apiUrl.replace(/\/+$/, "") + pathname.slice(PREFIJO.length) + search;
}

export async function reenviarALaApi(request: Request, destino: string): Promise<Response> {
  const cabeceras = new Headers(request.headers);
  for (const nombre of ["host", "connection", "content-length", "accept-encoding"]) {
    cabeceras.delete(nombre);
  }
  const conCuerpo = request.method !== "GET" && request.method !== "HEAD";

  try {
    const respuesta = await fetch(destino, {
      method: request.method,
      headers: cabeceras,
      redirect: "manual",
      ...(conCuerpo ? { body: await request.arrayBuffer() } : {}),
    });
    const salida = new Headers(respuesta.headers);
    // fetch ya entrega el cuerpo descomprimido.
    salida.delete("content-encoding");
    salida.delete("content-length");
    return new Response(respuesta.body, { status: respuesta.status, headers: salida });
  } catch (error) {
    console.error(error);
    return Response.json({ mensaje: "No se pudo conectar con la API." }, { status: 502 });
  }
}
