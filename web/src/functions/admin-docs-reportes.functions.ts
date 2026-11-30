import { consulta, descargar, pedir } from "@/lib/api/client";
import type { EntidadAuditada, EstadoCorreo, RolUsuario } from "@/lib/domain";

/** Valor JSON tal como lo guarda el historial de auditoría. */
export type Json =
  string | number | boolean | null | { [clave: string]: Json | undefined } | Json[];

export interface DocumentoDto {
  id: string;
  nombre: string;
  tipo: string;
  tamanoBytes: number;
  fechaSubida: string;
  propietarioId: string;
}

export interface UsuarioAdminDto {
  id: string;
  nombre: string;
  correo: string;
  rol: RolUsuario;
  activo: boolean;
}

export interface CorreoColaDto {
  id: string;
  destinatario: string;
  asunto: string;
  estado: EstadoCorreo;
  intentos: number;
  fechaCreacion: string;
  fechaUltimoIntento: string | null;
  fechaEnvio: string | null;
  ultimoError: string | null;
}

export interface ReporteSolicitudesDto {
  desde: string | null;
  hasta: string | null;
  total: number;
  filas: { anio: number; mes: number; estado: string; cantidad: number }[];
}

export interface ReporteRecetasCategoriaDto {
  desde: string | null;
  hasta: string | null;
  total: number;
  filas: {
    categoriaId: string;
    categoriaNombre: string;
    total: number;
    publicadas: number;
    rechazadas: number;
    enRevision: number;
    tasaAprobacion: number | null;
  }[];
}

export interface RegistroAuditoriaDto {
  id: string;
  usuarioActorId: string;
  accion: string;
  entidad: string;
  entidadId: string;
  fecha: string;
  valorAnterior: Json;
  valorNuevo: Json;
}

export async function listDocumentos(): Promise<DocumentoDto[]> {
  return pedir("/documentos");
}

export async function subirDocumento({ data }: { data: { archivo: File } }): Promise<DocumentoDto> {
  const formulario = new FormData();
  formulario.append("archivo", data.archivo, data.archivo.name);
  return pedir("/documentos", { metodo: "POST", cuerpo: formulario });
}

export async function descargarDocumento({ data }: { data: { id: string } }): Promise<Blob> {
  return descargar(`/documentos/${encodeURIComponent(data.id)}/descargar`);
}

export async function deleteDocumentoLogico({
  data,
}: {
  data: { id: string };
}): Promise<{ mensaje: string }> {
  return pedir(`/documentos/${encodeURIComponent(data.id)}`, { metodo: "DELETE" });
}

export async function listUsuariosAdmin(): Promise<UsuarioAdminDto[]> {
  return pedir("/admin/usuarios");
}

export async function adminUsuarioAccion({
  data,
}: {
  data: {
    usuarioId: string;
    accion: "cambiar-rol" | "desactivar" | "reactivar" | "forzar-restablecimiento";
    rol?: RolUsuario;
  };
}): Promise<{ mensaje: string }> {
  const base = `/admin/usuarios/${encodeURIComponent(data.usuarioId)}`;
  if (data.accion === "cambiar-rol") {
    return pedir(`${base}/rol`, { metodo: "PUT", cuerpo: { rol: data.rol ?? "" } });
  }
  return pedir(`${base}/${data.accion}`, { metodo: "POST" });
}

export async function listCorreosCola({ data }: { data?: { estado?: string } } = {}): Promise<
  CorreoColaDto[]
> {
  return pedir(`/admin/correos${consulta({ estado: data?.estado })}`);
}

/** La API llama `categoria` al nombre de la categoría; las cifras se usan sin recalcular. */
type ReporteRecetasCategoriaApi = Omit<ReporteRecetasCategoriaDto, "filas"> & {
  filas: (Omit<ReporteRecetasCategoriaDto["filas"][number], "categoriaNombre"> & {
    categoria: string;
  })[];
};

export async function getReportes({
  data,
}: { data?: { desde?: string; hasta?: string } } = {}): Promise<{
  solicitudes: ReporteSolicitudesDto;
  recetasPorCategoria: ReporteRecetasCategoriaDto;
  rol: RolUsuario;
}> {
  const rango = consulta({ desde: data?.desde, hasta: data?.hasta });
  const [solicitudes, recetas, yo] = await Promise.all([
    pedir<ReporteSolicitudesDto>(`/reportes/solicitudes-permiso${rango}`),
    pedir<ReporteRecetasCategoriaApi>(`/reportes/recetas-por-categoria${rango}`),
    pedir<{ rol: RolUsuario }>("/auth/me"),
  ]);
  return {
    solicitudes,
    recetasPorCategoria: {
      ...recetas,
      filas: recetas.filas.map(({ categoria, ...fila }) => ({
        ...fila,
        categoriaNombre: categoria,
      })),
    },
    rol: yo.rol,
  };
}

export async function listAuditoria({
  data,
}: {
  data?: {
    usuarioId?: string;
    /** La API admite los valores de `EntidadAuditada`. */
    entidad?: EntidadAuditada | (string & {});
    entidadId?: string;
    desde?: string;
    hasta?: string;
  };
} = {}): Promise<RegistroAuditoriaDto[]> {
  const filtros = consulta({
    usuarioId: data?.usuarioId,
    entidad: data?.entidad,
    entidadId: data?.entidadId,
    desde: data?.desde,
    hasta: data?.hasta,
  });
  return pedir(`/admin/auditoria${filtros}`);
}
