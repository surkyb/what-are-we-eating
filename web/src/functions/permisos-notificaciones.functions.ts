import { ApiError, consulta, pedir } from "@/lib/api/client";
import type { EstadoSolicitudPermiso, RolUsuario } from "@/lib/domain";

export interface SolicitudPermisoDto {
  id: string;
  solicitanteId: string;
  solicitanteNombre?: string | undefined;
  permiso: string;
  estado: EstadoSolicitudPermiso;
  fechaCreacion: string;
  resueltaPorId: string | null;
  fechaResolucion: string | null;
  motivoRechazo: string | null;
  fechaAplicacion: string | null;
}

export interface NotificacionDto {
  id: string;
  tipo: string;
  titulo: string;
  mensaje: string;
  leida: boolean;
  fechaCreacion: string;
  fechaLectura: string | null;
}

export interface DirectorioEntradaDto {
  nombre: string;
  rol: RolUsuario;
}

const PERMISO_DIRECTORIO = "directorio.consultar";

export async function createSolicitudPermiso({
  data,
}: {
  data: { permiso: string };
}): Promise<SolicitudPermisoDto> {
  return pedir("/permisos/solicitudes", { metodo: "POST", cuerpo: { permiso: data.permiso } });
}

/** La API las entrega de la más antigua a la más reciente. */
export async function listMisSolicitudes(): Promise<SolicitudPermisoDto[]> {
  return pedir("/permisos/solicitudes/mias");
}

export async function listSolicitudesPendientes(): Promise<SolicitudPermisoDto[]> {
  // La solicitud solo trae el id del solicitante: el nombre sale de la lista de usuarios.
  const [solicitudes, usuarios] = await Promise.all([
    pedir<SolicitudPermisoDto[]>("/permisos/solicitudes"),
    pedir<{ id: string; nombre: string }[]>("/admin/usuarios"),
  ]);
  const nombres = new Map(usuarios.map((u) => [u.id, u.nombre]));
  return solicitudes.map((s) => ({ ...s, solicitanteNombre: nombres.get(s.solicitanteId) }));
}

export async function resolveSolicitudPermiso({
  data,
}: {
  data: { solicitudId: string; accion: "aprobar" | "rechazar"; motivo?: string };
}): Promise<SolicitudPermisoDto> {
  const ruta = `/permisos/solicitudes/${encodeURIComponent(data.solicitudId)}/${data.accion}`;
  return pedir(
    ruta,
    data.accion === "rechazar"
      ? { metodo: "POST", cuerpo: { motivo: data.motivo ?? null } }
      : { metodo: "POST" },
  );
}

export async function listDirectorio() {
  let entradas: DirectorioEntradaDto[];
  try {
    // Quién puede ver el directorio lo decide solo el servidor.
    entradas = await pedir<DirectorioEntradaDto[]>("/directorio");
  } catch (error) {
    if (!(error instanceof ApiError && error.status === 403)) throw error;

    const solicitudes = await listMisSolicitudes();
    const ultima = solicitudes.filter((s) => s.permiso === PERMISO_DIRECTORIO).at(-1);
    return {
      permitido: false as const,
      solicitud: ultima
        ? {
            id: ultima.id,
            permiso: ultima.permiso,
            estado: ultima.estado,
            fechaCreacion: ultima.fechaCreacion,
            motivoRechazo: ultima.motivoRechazo,
          }
        : null,
    };
  }

  return { permitido: true as const, entradas };
}

export async function listNotificaciones({
  data,
}: { data?: { soloNoLeidas?: boolean } } = {}): Promise<NotificacionDto[]> {
  return pedir(`/notificaciones${consulta({ soloNoLeidas: data?.soloNoLeidas })}`);
}

export async function markNotificacionLeida({
  data,
}: {
  data: { id: string };
}): Promise<NotificacionDto> {
  return pedir(`/notificaciones/${encodeURIComponent(data.id)}/leer`, { metodo: "POST" });
}

export async function updatePreferenciasNotificacion({
  data,
}: {
  data: { correoActivo: boolean };
}): Promise<{ correoActivo: boolean }> {
  return pedir("/notificaciones/preferencias", {
    metodo: "PUT",
    cuerpo: { correoActivo: data.correoActivo },
  });
}
