import { pedir } from "@/lib/api/client";
import { transitionReceta, upsertDespensaItem } from "@/functions/recetas.functions";

/** Cambio que propone el asistente. Solo ocurre cuando la persona lo confirma. */
export interface AccionPropuestaDto {
  tipo: string;
  descripcion: string;
  metodo: string;
  ruta: string;
  cuerpo?: Record<string, unknown> | null | undefined;
}

export interface RespuestaAsistenteDto {
  respuesta: string;
  accionesPropuestas: AccionPropuestaDto[];
}

/** Solo el rol Estándar; la API responde 403 al Administrador, 429 al pasar el límite y 503 sin clave del modelo. */
export async function consultarAsistente({
  data,
}: {
  data: { mensaje: string };
}): Promise<RespuestaAsistenteDto> {
  const r = await pedir<RespuestaAsistenteDto>("/asistente/consultar", {
    metodo: "POST",
    cuerpo: { mensaje: data.mensaje },
  });
  return { respuesta: r.respuesta, accionesPropuestas: r.accionesPropuestas ?? [] };
}

const GUID = "[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}";
const RUTA_DESPENSA = new RegExp(`^/despensa/ingredientes/(${GUID})$`);
const RUTA_ENVIAR = new RegExp(`^/recetas/(${GUID})/enviar-a-revision$`);

/**
 * Solo se aplican las dos propuestas que el servidor sabe armar: guardar en la despensa y enviar a revisión.
 * Cualquier otra forma (otro método, otra ruta, un cuerpo raro) se rechaza aquí, aunque la API la autorizaría.
 */
export type AccionAplicable =
  | { tipo: "despensa"; ingredienteId: string; cantidad: number; unidad: string }
  | { tipo: "enviar"; recetaId: string };

export function interpretarAccion(accion: AccionPropuestaDto): AccionAplicable | null {
  if (accion.metodo === "PUT") {
    const ruta = RUTA_DESPENSA.exec(accion.ruta);
    const { cantidad, unidad } = accion.cuerpo ?? {};
    if (
      ruta &&
      typeof cantidad === "number" &&
      Number.isFinite(cantidad) &&
      cantidad > 0 &&
      typeof unidad === "string" &&
      unidad.trim() !== ""
    ) {
      return { tipo: "despensa", ingredienteId: ruta[1]!, cantidad, unidad };
    }
    return null;
  }
  if (accion.metodo === "POST") {
    const ruta = RUTA_ENVIAR.exec(accion.ruta);
    if (ruta && !accion.cuerpo) return { tipo: "enviar", recetaId: ruta[1]! };
  }
  return null;
}

/** Aplica la acción por las mismas funciones y rutas que usa el resto del front; devuelve el mensaje de confirmación. */
export async function aplicarAccionAsistente({
  data,
}: {
  data: AccionPropuestaDto;
}): Promise<string> {
  const aplicable = interpretarAccion(data);
  if (!aplicable) throw new Error("Viktor propuso un cambio que no se puede aplicar desde aquí.");
  if (aplicable.tipo === "despensa") {
    await upsertDespensaItem({
      data: {
        ingredienteId: aplicable.ingredienteId,
        cantidad: aplicable.cantidad,
        unidad: aplicable.unidad,
      },
    });
    return "Listo: tu despensa quedó actualizada.";
  }
  await transitionReceta({ data: { recetaId: aplicable.recetaId, accion: "enviar-a-revision" } });
  return "Listo: la receta se envió a revisión.";
}
