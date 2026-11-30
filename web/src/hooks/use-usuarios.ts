import { useQuery } from "@tanstack/react-query";
import { usuariosAdminQuery } from "@/lib/queries";

/**
 * La API devuelve identificadores. Solo el Administrador puede consultar los usuarios, así que
 * solo en ese caso se pueden mostrar nombres.
 */
export function useUsuarios(esAdministrador: boolean) {
  const { data } = useQuery({ ...usuariosAdminQuery(), enabled: esAdministrador });
  const porId = new Map((data ?? []).map((u) => [u.id, u]));
  return {
    usuarios: data ?? [],
    nombreDe: (id: string) => porId.get(id)?.nombre ?? null,
  };
}
