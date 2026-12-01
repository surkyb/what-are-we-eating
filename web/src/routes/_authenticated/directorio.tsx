import { useState } from "react";
import { createFileRoute, Link } from "@tanstack/react-router";
import { useQuery } from "@tanstack/react-query";
import { BookUser, KeyRound, RefreshCw } from "lucide-react";
import { directorioQuery } from "@/lib/queries";
import { createSolicitudPermiso } from "@/functions/permisos-notificaciones.functions";
import { EmptyPanel, ErrorPanel, LoadingList, PageHeader } from "@/components/QueryStates";
import { RolPill } from "@/components/StatusPill";
import { Button } from "@/components/ui/button";
import { leerError } from "@/lib/error-message";

export const Route = createFileRoute("/_authenticated/directorio")({
  head: () => ({
    meta: [
      { title: "Directorio — What Are We Eating" },
      {
        name: "description",
        content: "Nombres y roles de usuarios activos (requiere permiso directorio.consultar).",
      },
      { property: "og:title", content: "Directorio — What Are We Eating" },
      { property: "og:description", content: "Directorio de usuarios activos." },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: DirectorioPage,
});

function DirectorioPage() {
  const { data, isLoading, error, refetch } = useQuery(directorioQuery());
  const [solicitando, setSolicitando] = useState(false);
  const [solError, setSolError] = useState("");

  async function solicitar() {
    setSolError("");
    setSolicitando(true);
    try {
      await createSolicitudPermiso({ data: { permiso: "directorio.consultar" } });
      await refetch();
    } catch (err) {
      setSolError(leerError(err));
    } finally {
      setSolicitando(false);
    }
  }

  return (
    <>
      <PageHeader
        eyebrow="Comunidad"
        title="Directorio"
        description="Listado de solo lectura con nombres y roles de usuarios activos. Requiere el permiso directorio.consultar."
      />

      {isLoading ? (
        <LoadingList rows={4} />
      ) : error || !data ? (
        <ErrorPanel message={leerError(error)} onRetry={() => void refetch()} />
      ) : !data.permitido ? (
        <div className="glass-surface mx-auto max-w-xl space-y-4 rounded-3xl p-6 sm:p-8">
          <div className="flex items-center gap-3">
            <span className="flex size-11 items-center justify-center rounded-2xl bg-primary/14 text-primary">
              <KeyRound className="size-5" aria-hidden="true" />
            </span>
            <div>
              <h2 className="font-editorial text-2xl font-semibold">Permiso requerido</h2>
              <p className="text-xs font-medium text-muted-foreground">directorio.consultar</p>
            </div>
          </div>
          <p className="text-sm text-muted-foreground">
            Necesitas el permiso <code>directorio.consultar</code> aprobado por un Administrador
            para ver el directorio.
          </p>
          {data.solicitud?.estado === "Pendiente" && (
            <p
              role="status"
              className="rounded-xl border border-primary/25 bg-primary/10 px-4 py-3 text-sm text-foreground"
            >
              Tu solicitud del {new Date(data.solicitud.fechaCreacion).toLocaleDateString("es-DO")}{" "}
              está pendiente de revisión.
            </p>
          )}
          {data.solicitud?.estado === "Rechazada" && (
            <p className="rounded-xl border border-destructive/30 bg-destructive/10 px-4 py-3 text-sm text-destructive">
              Tu última solicitud fue rechazada. Motivo: {data.solicitud.motivoRechazo}
            </p>
          )}
          {solError && (
            <p
              role="alert"
              className="rounded-xl border border-destructive/30 bg-destructive/10 px-4 py-3 text-sm text-destructive"
            >
              {solError}
            </p>
          )}
          <div className="flex flex-wrap gap-3">
            {data.solicitud?.estado === "Pendiente" ? (
              <Button type="button" variant="glass" onClick={() => void refetch()}>
                <RefreshCw className="size-4" aria-hidden="true" />
                Comprobar de nuevo
              </Button>
            ) : (
              <Button type="button" disabled={solicitando} onClick={solicitar}>
                {solicitando ? "Enviando…" : "Solicitar permiso"}
              </Button>
            )}
            <Button asChild variant="tertiary">
              <Link to="/permisos">Ver solicitudes</Link>
            </Button>
          </div>
        </div>
      ) : data.entradas.length === 0 ? (
        <EmptyPanel
          title="Directorio vacío"
          description="No se encontraron usuarios activos en este momento."
        />
      ) : (
        <ul className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
          {data.entradas.map((u, idx) => (
            <li
              key={`${u.nombre}-${idx}`}
              className="editorial-card flex items-center justify-between gap-3 rounded-2xl p-4"
            >
              <div className="flex items-center gap-3 min-w-0">
                <span className="flex size-9 shrink-0 items-center justify-center rounded-xl bg-secondary text-foreground">
                  <BookUser className="size-4" aria-hidden="true" />
                </span>
                <span className="truncate font-semibold text-foreground">{u.nombre}</span>
              </div>
              <RolPill rol={u.rol} />
            </li>
          ))}
        </ul>
      )}
    </>
  );
}
