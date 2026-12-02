import { queryOptions } from "@tanstack/react-query";
import { getMyProfile } from "@/functions/auth.functions";
import {
  getDespensa,
  listCasiPreparables,
  listCatalogos,
  listMisRecetas,
  listPreparables,
  listRecetasEnRevision,
  listRecetasPublicadas,
} from "@/functions/recetas.functions";
import {
  listDirectorio,
  listMisSolicitudes,
  listNotificaciones,
  listSolicitudesPendientes,
} from "@/functions/permisos-notificaciones.functions";
import { listDocumentos, listUsuariosAdmin } from "@/functions/admin-docs-reportes.functions";

export const profileQuery = () =>
  queryOptions({
    queryKey: ["me"],
    queryFn: () => getMyProfile(),
    staleTime: 30_000,
    retry: false,
  });

export const catalogosQuery = () =>
  queryOptions({
    queryKey: ["catalogos"],
    queryFn: () => listCatalogos(),
    staleTime: 30_000,
  });

export const recetasPublicadasQuery = () =>
  queryOptions({
    queryKey: ["recetas", "publicadas"],
    queryFn: () => listRecetasPublicadas(),
    staleTime: 15_000,
  });

export const misRecetasQuery = () =>
  queryOptions({
    queryKey: ["recetas", "mias"],
    queryFn: () => listMisRecetas(),
    staleTime: 15_000,
  });

export const recetasEnRevisionQuery = () =>
  queryOptions({
    queryKey: ["recetas", "en-revision"],
    queryFn: () => listRecetasEnRevision(),
    staleTime: 10_000,
  });

export const despensaQuery = () =>
  queryOptions({
    queryKey: ["despensa"],
    queryFn: () => getDespensa(),
    staleTime: 10_000,
  });

export const preparablesQuery = () =>
  queryOptions({
    queryKey: ["recetas", "preparables"],
    queryFn: () => listPreparables(),
    staleTime: 10_000,
  });

export const casiPreparablesQuery = () =>
  queryOptions({
    queryKey: ["recetas", "casi-preparables"],
    queryFn: () => listCasiPreparables(),
    staleTime: 10_000,
  });

export const misSolicitudesQuery = () =>
  queryOptions({
    queryKey: ["permisos", "mias"],
    queryFn: () => listMisSolicitudes(),
    staleTime: 10_000,
  });

export const solicitudesPendientesQuery = () =>
  queryOptions({
    queryKey: ["permisos", "pendientes"],
    queryFn: () => listSolicitudesPendientes(),
    staleTime: 10_000,
  });

export const directorioQuery = () =>
  queryOptions({
    queryKey: ["directorio"],
    queryFn: () => listDirectorio(),
    staleTime: 15_000,
  });

export const notificacionesQuery = (soloNoLeidas = false) =>
  queryOptions({
    queryKey: ["notificaciones", { soloNoLeidas }],
    queryFn: () => listNotificaciones({ data: { soloNoLeidas } }),
    staleTime: 15_000,
  });

export const documentosQuery = () =>
  queryOptions({
    queryKey: ["documentos"],
    queryFn: () => listDocumentos(),
    staleTime: 15_000,
  });

export const usuariosAdminQuery = () =>
  queryOptions({
    queryKey: ["admin", "usuarios"],
    queryFn: () => listUsuariosAdmin(),
    staleTime: 15_000,
  });
