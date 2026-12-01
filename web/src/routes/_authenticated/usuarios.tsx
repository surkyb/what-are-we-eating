import { useState } from "react";
import { createFileRoute, Link } from "@tanstack/react-router";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Search } from "lucide-react";
import { profileQuery, usuariosAdminQuery } from "@/lib/queries";
import {
  adminUsuarioAccion,
  type UsuarioAdminDto,
} from "@/functions/admin-docs-reportes.functions";
import { normalizarTexto, type RolUsuario } from "@/lib/domain";
import { ConfirmAction } from "@/components/ConfirmAction";
import { EmptyPanel, ErrorPanel, LoadingList, PageHeader } from "@/components/QueryStates";
import { RolPill } from "@/components/StatusPill";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { leerError } from "@/lib/error-message";

export const Route = createFileRoute("/_authenticated/usuarios")({
  head: () => ({
    meta: [
      { title: "Usuarios — What Are We Eating" },
      { name: "description", content: "Administración de usuarios, roles y estado de cuentas." },
      { property: "og:title", content: "Usuarios — What Are We Eating" },
      { property: "og:description", content: "Panel de administración de usuarios." },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: UsuariosPage,
});

function UsuariosPage() {
  const queryClient = useQueryClient();
  const { data: perfil } = useQuery(profileQuery());
  const { data, isLoading, error, refetch } = useQuery({
    ...usuariosAdminQuery(),
    enabled: !perfil || perfil.rol === "Administrador",
  });
  const [buscar, setBuscar] = useState("");
  const [filtroRol, setFiltroRol] = useState<"" | RolUsuario>("");
  const [filtroEstado, setFiltroEstado] = useState<"" | "activo" | "inactivo">("");
  const [aviso, setAviso] = useState("");
  const [errMsg, setErrMsg] = useState("");
  const [busyId, setBusyId] = useState<string | null>(null);

  if (perfil && perfil.rol !== "Administrador") {
    return (
      <EmptyPanel
        title="Solo disponible para Administradores"
        description="La gestión de usuarios está restringida al rol Administrador."
        action={
          <Button asChild>
            <Link to="/">Volver al inicio</Link>
          </Button>
        }
      />
    );
  }

  async function ejecutar(
    usuario: UsuarioAdminDto,
    accion: "cambiar-rol" | "desactivar" | "reactivar" | "forzar-restablecimiento",
    rol?: RolUsuario,
  ) {
    setAviso("");
    setErrMsg("");
    setBusyId(usuario.id);
    try {
      const res = await adminUsuarioAccion({
        data: rol ? { usuarioId: usuario.id, accion, rol } : { usuarioId: usuario.id, accion },
      });
      await queryClient.invalidateQueries({ queryKey: ["admin", "usuarios"] });
      setAviso(res.mensaje);
    } catch (err) {
      setErrMsg(leerError(err));
    } finally {
      setBusyId(null);
    }
  }

  const q = normalizarTexto(buscar);
  const visibles = (data ?? []).filter((u) => {
    if (filtroRol && u.rol !== filtroRol) return false;
    if (filtroEstado === "activo" && !u.activo) return false;
    if (filtroEstado === "inactivo" && u.activo) return false;
    if (!q) return true;
    return normalizarTexto(`${u.nombre} ${u.correo}`).includes(q);
  });

  return (
    <>
      <PageHeader
        eyebrow="Administración"
        title="Usuarios"
        description="Gestiona roles, activación y restablecimientos forzados. Ningún administrador puede modificar su propio rol ni desactivarse a sí mismo."
      />

      {aviso && (
        <p
          role="status"
          className="mb-5 rounded-2xl border border-success/30 bg-success/10 px-4 py-3 text-sm text-success"
        >
          {aviso}
        </p>
      )}
      {errMsg && (
        <p
          role="alert"
          className="mb-5 rounded-2xl border border-destructive/30 bg-destructive/10 px-4 py-3 text-sm text-destructive"
        >
          {errMsg}
        </p>
      )}

      <div className="glass-surface mb-6 grid gap-4 rounded-3xl p-4 sm:grid-cols-12">
        <div className="space-y-1.5 sm:col-span-6">
          <Label htmlFor="buscar-usr">Buscar por nombre o correo</Label>
          <div className="relative">
            <Search
              className="pointer-events-none absolute top-1/2 left-3.5 size-4 -translate-y-1/2 text-muted-foreground"
              aria-hidden="true"
            />
            <Input
              id="buscar-usr"
              type="search"
              value={buscar}
              onChange={(e) => setBuscar(e.target.value)}
              className="h-11 rounded-xl bg-card/90 pl-10"
            />
          </div>
        </div>
        <div className="space-y-1.5 sm:col-span-3">
          <Label htmlFor="filtro-rol">Rol</Label>
          <select
            id="filtro-rol"
            value={filtroRol}
            onChange={(e) => setFiltroRol(e.target.value as "" | RolUsuario)}
            className="h-11 w-full rounded-xl border border-input bg-card/90 px-3 text-sm"
          >
            <option value="">Todos</option>
            <option value="Administrador">Administrador</option>
            <option value="Estandar">Estándar</option>
          </select>
        </div>
        <div className="space-y-1.5 sm:col-span-3">
          <Label htmlFor="filtro-est">Estado</Label>
          <select
            id="filtro-est"
            value={filtroEstado}
            onChange={(e) => setFiltroEstado(e.target.value as "" | "activo" | "inactivo")}
            className="h-11 w-full rounded-xl border border-input bg-card/90 px-3 text-sm"
          >
            <option value="">Todos</option>
            <option value="activo">Activos</option>
            <option value="inactivo">Inactivos</option>
          </select>
        </div>
      </div>

      {isLoading ? (
        <LoadingList rows={5} />
      ) : error ? (
        <ErrorPanel message={leerError(error)} onRetry={() => void refetch()} />
      ) : visibles.length === 0 ? (
        <EmptyPanel
          title="No hay usuarios que coincidan"
          description="Prueba ajustando los filtros de búsqueda, rol o estado."
        />
      ) : (
        <ul className="space-y-3">
          {visibles.map((u) => {
            const esYo = u.id === perfil?.id;
            const busy = busyId === u.id;
            const otroRol: RolUsuario = u.rol === "Administrador" ? "Estandar" : "Administrador";
            return (
              <li key={u.id} className="editorial-card space-y-4 rounded-3xl p-5">
                <div className="flex flex-wrap items-center justify-between gap-3">
                  <div>
                    <div className="flex flex-wrap items-center gap-2">
                      <p className="font-semibold text-foreground">{u.nombre}</p>
                      <RolPill rol={u.rol} />
                      <span
                        className={
                          u.activo
                            ? "rounded-full bg-success/14 px-2.5 py-0.5 text-xs font-semibold text-success"
                            : "rounded-full bg-destructive/12 px-2.5 py-0.5 text-xs font-semibold text-destructive"
                        }
                      >
                        {u.activo ? "Activo" : "Inactivo"}
                      </span>
                      {esYo && (
                        <span className="rounded-full bg-lime px-2.5 py-0.5 text-xs font-semibold text-lime-foreground">
                          Tú
                        </span>
                      )}
                    </div>
                    <p className="mt-1 text-sm text-muted-foreground">{u.correo}</p>
                  </div>
                </div>

                {!esYo && (
                  <div className="flex flex-wrap gap-2.5 border-t border-border pt-3">
                    <ConfirmAction
                      size="sm"
                      variant="glass"
                      disabled={busy}
                      label={`Cambiar a ${otroRol === "Estandar" ? "Estándar" : "Administrador"}`}
                      confirmLabel="Confirmar cambio"
                      warning={`El rol de ${u.nombre} cambiará a ${otroRol === "Estandar" ? "Estándar" : "Administrador"}.`}
                      onConfirm={() => ejecutar(u, "cambiar-rol", otroRol)}
                    />
                    {u.activo ? (
                      <>
                        <ConfirmAction
                          size="sm"
                          variant="destructive"
                          disabled={busy}
                          label="Desactivar"
                          confirmLabel="Sí, desactivar"
                          warning={`Se revocarán las sesiones activas de ${u.nombre} y no podrá ingresar hasta reactivarlo.`}
                          onConfirm={() => ejecutar(u, "desactivar")}
                        />
                        <ConfirmAction
                          size="sm"
                          variant="glass"
                          disabled={busy}
                          label="Forzar restablecimiento"
                          confirmLabel="Sí, forzar"
                          warning={`Se invalidará la contraseña actual de ${u.nombre}, se cerrarán sus sesiones y se encolará un correo con un código de recuperación (vence en 30 minutos). El correo sale cuando se ejecuta el procesador de correos.`}
                          onConfirm={() => ejecutar(u, "forzar-restablecimiento")}
                        />
                      </>
                    ) : (
                      <ConfirmAction
                        size="sm"
                        variant="default"
                        disabled={busy}
                        label="Reactivar"
                        confirmLabel="Sí, reactivar"
                        warning={`La cuenta de ${u.nombre} quedará activa y podrá iniciar sesión.`}
                        onConfirm={() => ejecutar(u, "reactivar")}
                      />
                    )}
                  </div>
                )}
              </li>
            );
          })}
        </ul>
      )}
    </>
  );
}
