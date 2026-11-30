import { useState } from "react";
import { createFileRoute, Link } from "@tanstack/react-router";
import { useQuery } from "@tanstack/react-query";
import { KeyRound, RefreshCw } from "lucide-react";
import { preparablesQuery, profileQuery } from "@/lib/queries";
import { createSolicitudPermiso } from "@/functions/permisos-notificaciones.functions";
import { EmptyPanel, ErrorPanel, LoadingGrid, PageHeader } from "@/components/QueryStates";
import { RecipeGrid } from "@/components/RecipeGrid";
import { Button } from "@/components/ui/button";
import { leerError } from "@/lib/error-message";

export const Route = createFileRoute("/_authenticated/preparables")({
  head: () => ({
    meta: [
      { title: "Qué puedo preparar — What Are We Eating" },
      {
        name: "description",
        content: "Recetas publicadas que puedes preparar con tu despensa actual.",
      },
      { property: "og:title", content: "Qué puedo preparar — What Are We Eating" },
      {
        property: "og:description",
        content: "Recetas compatibles con tus ingredientes disponibles.",
      },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: PreparablesPage,
});

function PreparablesPage() {
  const { data: perfil } = useQuery(profileQuery());
  const { data, isLoading, error, refetch } = useQuery({
    ...preparablesQuery(),
    enabled: !perfil || perfil.rol === "Estandar",
  });
  const [solicitando, setSolicitando] = useState(false);
  const [solError, setSolError] = useState("");

  if (perfil && perfil.rol !== "Estandar") {
    return (
      <EmptyPanel
        title="Solo disponible para usuarios Estándar"
        description="Esta consulta compara la despensa personal de usuarios Estándar con recetas publicadas."
        action={
          <Button asChild>
            <Link to="/">Volver al inicio</Link>
          </Button>
        }
      />
    );
  }

  async function solicitarPermiso() {
    setSolError("");
    setSolicitando(true);
    try {
      await createSolicitudPermiso({ data: { permiso: "recetas.consultar-preparables" } });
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
        eyebrow="Cocina"
        title="Qué puedo preparar"
        description="El servidor evalúa las recetas publicadas para las que tienes todos los ingredientes, en cantidad suficiente y con la misma unidad."
        action={
          <Button asChild variant="glass">
            <Link to="/despensa">Revisar mi despensa</Link>
          </Button>
        }
      />

      {isLoading ? (
        <LoadingGrid count={3} />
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
              <p className="text-xs font-medium text-muted-foreground">
                recetas.consultar-preparables
              </p>
            </div>
          </div>
          <p className="text-sm text-muted-foreground">
            Para consultar qué recetas puedes preparar necesitas un permiso aprobado por un
            Administrador.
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
          <div className="flex flex-wrap gap-3 pt-1">
            {data.solicitud?.estado === "Pendiente" ? (
              <Button type="button" variant="glass" onClick={() => void refetch()}>
                <RefreshCw className="size-4" aria-hidden="true" />
                Comprobar de nuevo
              </Button>
            ) : (
              <Button type="button" disabled={solicitando} onClick={solicitarPermiso}>
                {solicitando ? "Enviando solicitud…" : "Solicitar permiso"}
              </Button>
            )}
            <Button asChild variant="tertiary">
              <Link to="/permisos">Ver mis solicitudes</Link>
            </Button>
          </div>
        </div>
      ) : data.recetas.length === 0 ? (
        <EmptyPanel
          title="Aún no puedes preparar ninguna receta publicada"
          description="Actualiza las cantidades de tu despensa o verifica que las unidades coincidan exactamente con las recetas."
          action={
            <Button asChild>
              <Link to="/despensa">Actualizar mi despensa</Link>
            </Button>
          }
        />
      ) : (
        <RecipeGrid recetas={data.recetas} categorias={data.categorias} />
      )}
    </>
  );
}
