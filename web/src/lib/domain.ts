export type RolUsuario = "Administrador" | "Estandar";

export type EstadoReceta = "Borrador" | "EnRevision" | "Publicada" | "Rechazada" | "Archivada";

export type EstadoSolicitudPermiso = "Pendiente" | "Aprobada" | "Aplicada" | "Rechazada";

export type EstadoCorreo = "Pendiente" | "Enviado" | "Fallido";

export type PermisoCatalogo = "directorio.consultar" | "recetas.consultar-preparables";

export type EntidadAuditada = "SolicitudPermiso" | "Documento" | "Usuario" | "Receta";

export const CATALOGO_PERMISOS: readonly PermisoCatalogo[] = [
  "directorio.consultar",
  "recetas.consultar-preparables",
] as const;

export const ENTIDADES_AUDITADAS: readonly EntidadAuditada[] = [
  "SolicitudPermiso",
  "Documento",
  "Usuario",
  "Receta",
] as const;

export const LONGITUD_MAXIMA_MOTIVO = 500;
export const TAMANO_MAXIMO_DOCUMENTO_BYTES = 10 * 1024 * 1024;
export const UMBRAL_CALOR_C = 27;
export const UMBRAL_FRIO_C = 18;

export const PALABRAS_FRESCAS = [
  "ensalada",
  "fría",
  "frío",
  "fresca",
  "fresco",
  "helado",
  "batida",
  "jugo",
  "bebida",
  "postre",
  "ceviche",
  "gazpacho",
  "smoothie",
] as const;

export const PALABRAS_CALIENTES = [
  "sopa",
  "caldo",
  "guiso",
  "estofado",
  "sancocho",
  "crema",
  "locro",
  "puchero",
  "chocolate",
  "horneado",
  "asado",
] as const;

export const TRANSICIONES_RECETA: Record<EstadoReceta, readonly EstadoReceta[]> = {
  Borrador: ["EnRevision"],
  EnRevision: ["Publicada", "Rechazada"],
  Rechazada: ["Borrador"],
  Publicada: ["Archivada"],
  Archivada: [],
};

const ROL_POR_TRANSICION_RECETA: Record<string, RolUsuario> = {
  "Borrador->EnRevision": "Estandar",
  "EnRevision->Publicada": "Administrador",
  "EnRevision->Rechazada": "Administrador",
  "Rechazada->Borrador": "Estandar",
  "Publicada->Archivada": "Administrador",
};

export type ResultadoValidacionReceta =
  | { ok: true; motivoLimpio: string | null }
  | { ok: false; status: 400 | 403 | 409; mensaje: string };

export function validarTransicionReceta(params: {
  estadoActual: EstadoReceta;
  destino: EstadoReceta;
  actorId: string;
  autorId: string;
  rolActor: RolUsuario;
  nombre: string;
  instrucciones: string;
  cantidadIngredientes: number;
  motivo?: string | null;
}): ResultadoValidacionReceta {
  const permitidas = TRANSICIONES_RECETA[params.estadoActual];
  if (!permitidas.includes(params.destino)) {
    return {
      ok: false,
      status: 409,
      mensaje: "La transición no está permitida desde el estado actual de la receta.",
    };
  }

  const rolRequerido = ROL_POR_TRANSICION_RECETA[`${params.estadoActual}->${params.destino}`];
  if (rolRequerido !== params.rolActor) {
    return { ok: false, status: 403, mensaje: "Su rol no puede ejecutar esta transición." };
  }

  if (params.estadoActual === "Borrador" && params.destino === "EnRevision") {
    if (params.actorId !== params.autorId) {
      return { ok: false, status: 403, mensaje: "Solo el autor de la receta puede hacerlo." };
    }
    if (
      !params.nombre.trim() ||
      !params.instrucciones.trim() ||
      params.cantidadIngredientes === 0
    ) {
      return {
        ok: false,
        status: 409,
        mensaje: "La receta necesita nombre, instrucciones y al menos un ingrediente.",
      };
    }
  }

  if (params.estadoActual === "Rechazada" && params.destino === "Borrador") {
    if (params.actorId !== params.autorId) {
      return { ok: false, status: 403, mensaje: "Solo el autor de la receta puede hacerlo." };
    }
  }

  if (params.estadoActual === "EnRevision" && params.destino === "Rechazada") {
    const motivo = params.motivo?.trim() ?? "";
    if (!motivo) {
      return { ok: false, status: 400, mensaje: "El rechazo requiere un motivo escrito." };
    }
    if (motivo.length > LONGITUD_MAXIMA_MOTIVO) {
      return {
        ok: false,
        status: 400,
        mensaje: `El motivo del rechazo admite como máximo ${LONGITUD_MAXIMA_MOTIVO} caracteres.`,
      };
    }
    return { ok: true, motivoLimpio: motivo };
  }

  return { ok: true, motivoLimpio: null };
}

export type ResultadoValidacionPermiso =
  { ok: true; motivoLimpio: string | null } | { ok: false; status: 400 | 409; mensaje: string };

export function validarResolucionPermiso(params: {
  estadoActual: EstadoSolicitudPermiso;
  accion: "aprobar" | "rechazar";
  adminId: string;
  solicitanteId: string;
  motivo?: string | null;
}): ResultadoValidacionPermiso {
  if (params.adminId === params.solicitanteId) {
    return { ok: false, status: 409, mensaje: "Nadie puede resolver su propia solicitud." };
  }
  if (params.estadoActual !== "Pendiente") {
    return {
      ok: false,
      status: 409,
      mensaje: "La transición no está permitida desde el estado actual de la solicitud.",
    };
  }
  if (params.accion === "rechazar") {
    const motivo = params.motivo?.trim() ?? "";
    if (!motivo) {
      return { ok: false, status: 400, mensaje: "El rechazo requiere un motivo escrito." };
    }
    if (motivo.length > LONGITUD_MAXIMA_MOTIVO) {
      return {
        ok: false,
        status: 400,
        mensaje: `El motivo del rechazo admite como máximo ${LONGITUD_MAXIMA_MOTIVO} caracteres.`,
      };
    }
    return { ok: true, motivoLimpio: motivo };
  }
  return { ok: true, motivoLimpio: null };
}

export function clasificarClima(temperaturaC: number): {
  palabras: readonly string[] | null;
  criterio: string;
} {
  if (temperaturaC >= UMBRAL_CALOR_C) {
    return {
      palabras: PALABRAS_FRESCAS,
      criterio: `Hace calor (>= ${UMBRAL_CALOR_C} °C): se sugieren platos frescos.`,
    };
  }
  if (temperaturaC <= UMBRAL_FRIO_C) {
    return {
      palabras: PALABRAS_CALIENTES,
      criterio: `Hace frío (<= ${UMBRAL_FRIO_C} °C): se sugieren platos calientes.`,
    };
  }
  return {
    palabras: null,
    criterio: "Clima templado: se sugieren todas las recetas publicadas.",
  };
}

export function esRecetaPreparable(
  recetaIngredientes: readonly { ingredienteId: string; cantidad: number; unidad: string }[],
  despensa: ReadonlyMap<string, { cantidadDisponible: number; unidad: string }>,
): boolean {
  if (recetaIngredientes.length === 0) return false;
  return recetaIngredientes.every((ri) => {
    const item = despensa.get(ri.ingredienteId);
    if (!item) return false;
    return (
      item.unidad.trim().toLowerCase() === ri.unidad.trim().toLowerCase() &&
      item.cantidadDisponible >= ri.cantidad
    );
  });
}

export function normalizarTexto(texto: string): string {
  return texto
    .normalize("NFD")
    .replace(/\p{Diacritic}/gu, "")
    .toLowerCase()
    .trim();
}

export function validarPassword(password: string): string | null {
  if (password.length < 8 || password.length > 128) {
    return "La contraseña debe tener entre 8 y 128 caracteres.";
  }
  // Igual que la API: cuenta cualquier letra (también ñ y vocales con tilde) y cualquier dígito.
  if (!/\p{L}/u.test(password) || !/\p{Nd}/u.test(password)) {
    return "La contraseña debe incluir al menos una letra y un número.";
  }
  return null;
}

export function esPermisoValido(permiso: string): permiso is PermisoCatalogo {
  return (CATALOGO_PERMISOS as readonly string[]).includes(permiso);
}

export function etiquetaRol(rol: RolUsuario): string {
  return rol === "Estandar" ? "Estándar" : "Administrador";
}

export function etiquetaEstadoReceta(estado: EstadoReceta): string {
  if (estado === "EnRevision") return "En revisión";
  return estado;
}
