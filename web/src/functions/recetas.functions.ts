import { ApiError, consulta, pedir } from "@/lib/api/client";
import type { EstadoReceta, EstadoSolicitudPermiso } from "@/lib/domain";

export interface CategoriaDto {
  id: string;
  nombre: string;
}

export interface IngredienteDto {
  id: string;
  nombre: string;
  unidadBase: string | null;
}

export interface IngredienteRecetaDto {
  ingredienteId: string;
  nombre: string;
  cantidad: number;
  unidad: string;
}

export interface RecetaDto {
  id: string;
  nombre: string;
  descripcion: string | null;
  instrucciones: string;
  autorId: string;
  categoriaId: string;
  estado: EstadoReceta;
  motivoRechazo: string | null;
  ingredientes: IngredienteRecetaDto[];
}

export interface ElementoDespensaDto {
  ingredienteId: string;
  nombre: string;
  cantidadDisponible: number;
  unidad: string;
}

export interface ClimaDto {
  ciudad: string;
  pais: string;
  temperaturaC: number;
  descripcion: string;
}

export interface SugerenciaRecetasDto {
  clima: ClimaDto;
  criterio: string;
  recetas: RecetaDto[];
}

export type MotivoFaltante = "Ausente" | "CantidadInsuficiente" | "UnidadDistinta";

export interface IngredienteFaltanteDto {
  ingredienteId: string;
  nombre: string;
  falta: number;
  unidad: string;
  motivo: MotivoFaltante;
}

export interface RecetaCasiPreparableDto {
  receta: RecetaDto;
  faltantes: IngredienteFaltanteDto[];
}

const PERMISO_PREPARABLES = "recetas.consultar-preparables";

interface SolicitudPreparablesDto {
  id: string;
  permiso: string;
  estado: EstadoSolicitudPermiso;
  fechaCreacion: string;
  motivoRechazo: string | null;
}

/** `/categorias` e `/ingredientes` comparten esta forma; en las categorías `unidadBase` llega en null. */
async function pedirCategorias(): Promise<CategoriaDto[]> {
  const categorias = await pedir<CategoriaDto[]>("/categorias");
  return categorias.map(({ id, nombre }) => ({ id, nombre }));
}

function pedirIngredientes(): Promise<IngredienteDto[]> {
  return pedir<IngredienteDto[]>("/ingredientes");
}

async function recetasConCategorias(ruta: string) {
  const [recetas, categorias] = await Promise.all([pedir<RecetaDto[]>(ruta), pedirCategorias()]);
  return { recetas, categorias };
}

export async function listCatalogos() {
  const [categorias, ingredientes] = await Promise.all([pedirCategorias(), pedirIngredientes()]);
  return { categorias, ingredientes };
}

export async function createCategoria({
  data,
}: {
  data: { nombre: string };
}): Promise<CategoriaDto> {
  const { id, nombre } = await pedir<CategoriaDto>("/categorias", {
    metodo: "POST",
    cuerpo: { nombre: data.nombre },
  });
  return { id, nombre };
}

export async function createIngrediente({
  data,
}: {
  data: { nombre: string; unidadBase?: string | null };
}): Promise<IngredienteDto> {
  return pedir<IngredienteDto>("/ingredientes", {
    metodo: "POST",
    cuerpo: { nombre: data.nombre, unidadBase: data.unidadBase ?? null },
  });
}

/** Solo el Administrador; la API responde 409 con el motivo si la categoría tiene recetas. */
export async function deleteCategoria({ data }: { data: { id: string } }): Promise<void> {
  await pedir<void>(`/categorias/${encodeURIComponent(data.id)}`, { metodo: "DELETE" });
}

/** Solo el Administrador; la API responde 409 con el motivo si está en recetas o despensas. */
export async function deleteIngrediente({ data }: { data: { id: string } }): Promise<void> {
  await pedir<void>(`/ingredientes/${encodeURIComponent(data.id)}`, { metodo: "DELETE" });
}

export async function listRecetasPublicadas() {
  return recetasConCategorias("/recetas/publicadas");
}

export async function listMisRecetas() {
  return recetasConCategorias("/recetas/mias");
}

export async function listRecetasEnRevision() {
  return recetasConCategorias("/recetas/en-revision");
}

export async function createReceta({
  data,
}: {
  data: {
    nombre: string;
    descripcion?: string | null;
    instrucciones: string;
    categoriaId: string;
    ingredientes: { ingredienteId: string; cantidad: number; unidad: string }[];
  };
}): Promise<RecetaDto> {
  return pedir<RecetaDto>("/recetas", { metodo: "POST", cuerpo: data });
}

/** Reemplaza el contenido de un borrador propio (nombre, descripción, instrucciones, categoría e ingredientes). */
export async function updateReceta({
  data,
}: {
  data: {
    recetaId: string;
    nombre: string;
    descripcion?: string | null;
    instrucciones: string;
    categoriaId: string;
    ingredientes: { ingredienteId: string; cantidad: number; unidad: string }[];
  };
}): Promise<RecetaDto> {
  const { recetaId, ...cuerpo } = data;
  return pedir<RecetaDto>(`/recetas/${encodeURIComponent(recetaId)}`, { metodo: "PUT", cuerpo });
}

/** Borra un borrador propio que nunca fue rechazado; la API responde 204. */
export async function deleteReceta({ data }: { data: { recetaId: string } }): Promise<void> {
  await pedir<void>(`/recetas/${encodeURIComponent(data.recetaId)}`, { metodo: "DELETE" });
}

export async function transitionReceta({
  data,
}: {
  data: {
    recetaId: string;
    accion: "enviar-a-revision" | "retomar" | "publicar" | "rechazar" | "archivar";
    motivo?: string;
  };
}): Promise<RecetaDto> {
  const ruta = `/recetas/${encodeURIComponent(data.recetaId)}/${data.accion}`;
  return pedir<RecetaDto>(
    ruta,
    data.accion === "rechazar"
      ? { metodo: "POST", cuerpo: { motivo: data.motivo ?? null } }
      : { metodo: "POST" },
  );
}

export async function getDespensa() {
  const [elementos, ingredientes] = await Promise.all([
    pedir<ElementoDespensaDto[]>("/despensa"),
    pedirIngredientes(),
  ]);
  return { elementos, ingredientes };
}

export async function upsertDespensaItem({
  data,
}: {
  data: { ingredienteId: string; cantidad: number; unidad: string };
}): Promise<ElementoDespensaDto> {
  return pedir<ElementoDespensaDto>(
    `/despensa/ingredientes/${encodeURIComponent(data.ingredienteId)}`,
    {
      metodo: "PUT",
      cuerpo: { cantidad: data.cantidad, unidad: data.unidad },
    },
  );
}

/** Quita el ingrediente de la despensa del usuario; la API responde 204. */
export async function removeDespensaItem({
  data,
}: {
  data: { ingredienteId: string };
}): Promise<void> {
  await pedir<void>(`/despensa/ingredientes/${encodeURIComponent(data.ingredienteId)}`, {
    metodo: "DELETE",
  });
}

export async function listPreparables() {
  let recetas: RecetaDto[];
  try {
    // La lista la calcula solo el servidor.
    recetas = await pedir<RecetaDto[]>("/recetas/preparables");
  } catch (error) {
    if (!(error instanceof ApiError && error.status === 403)) throw error;

    // La API entrega las solicitudes propias de la más antigua a la más reciente.
    const solicitudes = await pedir<SolicitudPreparablesDto[]>("/permisos/solicitudes/mias");
    return {
      permitido: false as const,
      solicitud: solicitudes.filter((s) => s.permiso === PERMISO_PREPARABLES).at(-1) ?? null,
    };
  }

  return { permitido: true as const, recetas, categorias: await pedirCategorias() };
}

/** Recetas que aún no se pueden preparar, de la que menos falta a la que más; la lista la calcula el servidor. */
export async function listCasiPreparables(): Promise<RecetaCasiPreparableDto[]> {
  try {
    return await pedir<RecetaCasiPreparableDto[]>("/recetas/casi-preparables");
  } catch (error) {
    // Sin el permiso la pantalla ya muestra la solicitud; aquí simplemente no hay sección.
    if (error instanceof ApiError && error.status === 403) return [];
    throw error;
  }
}

export async function getSugerenciasClima({
  data,
}: {
  data: { ciudad: string };
}): Promise<SugerenciaRecetasDto> {
  return pedir<SugerenciaRecetasDto>(`/recetas/sugeridas${consulta({ ciudad: data.ciudad })}`);
}
