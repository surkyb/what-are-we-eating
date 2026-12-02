import { useState } from "react";
import { createFileRoute, Link } from "@tanstack/react-router";
import { useQuery } from "@tanstack/react-query";
import { KeyRound, RefreshCw } from "lucide-react";
import { casiPreparablesQuery, preparablesQuery, profileQuery } from "@/lib/queries";
import { createSolicitudPermiso } from "@/functions/permisos-notificaciones.functions";
import { EmptyPanel, ErrorPanel, LoadingGrid, PageHeader } from "@/components/QueryStates";
import { RecipeGrid } from "@/components/RecipeGrid";
import { Button } from "@/components/ui/button";
import type { MotivoFaltante } from "@/functions/recetas.functions";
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

function textoFaltante(motivo: MotivoFaltante, falta: number, unidad: string) {
  if (motivo === "Ausente") return `no lo tienes (${falta} ${unidad})`;
  if (motivo === "CantidadInsuficiente") return `faltan ${falta} ${unidad}`;
  return `tu despensa usa otra unidad; la receta pide ${falta} ${unidad}`;
}

function PreparablesPage() {
  const { data: perfil } = useQuery(profileQuery());
  const { data, isLoading, error, refetch } = useQuery({
    ...preparablesQuery(),
    enabled: !perfil || perfil.rol === "Estandar",
  });
  const permitido = data?.permitido === true;
  const { data: casi } = useQuery({
    ...casiPreparablesQuery(),
    enabled: permitido && (!perfil || perfil.rol === "Estandar"),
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
      ) : data.recetas.length === 0 && !casi?.length ? (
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
        <>
          {data.recetas.length > 0 ? (
            <RecipeGrid recetas={data.recetas} categorias={data.categorias} />
          ) : (
            <p className="text-sm text-muted-foreground">
              Todavía no puedes preparar ninguna receta completa, pero estas te quedan cerca.
            </p>
          )}
          {casi && casi.length > 0 && (
            <section aria-labelledby="casi-titulo" className="mt-12 space-y-4">
              <div>
                <h2 id="casi-titulo" className="font-editorial text-2xl font-semibold">
                  Casi puedes prepararlas
                </h2>
                <p className="text-sm text-muted-foreground">
                  De la que menos te falta a la que más, con lo que necesitas conseguir.
                </p>
              </div>
              <ul className="grid gap-4 md:grid-cols-2">
                {casi.map(({ receta, faltantes }) => (
                  <li key={receta.id} className="editorial-card rounded-3xl p-5">
                    <Link
                      to="/recetas/$id"
                      params={{ id: receta.id }}
                      className="font-editorial text-lg font-semibold hover:text-primary"
                    >
                      {receta.nombre}
                    </Link>
                    <p className="mt-1 text-xs font-medium text-muted-foreground">
                      {faltantes.length === 1
                        ? "Te falta 1 ingrediente"
                        : `Te faltan ${faltantes.length} ingredientes`}{" "}
                      de {receta.ingredientes.length}
                    </p>
                    <ul className="mt-3 space-y-1.5 text-sm">
                      {faltantes.map((f) => (
                        <li
                          key={f.ingredienteId}
                          className="flex flex-wrap justify-between gap-x-3"
                        >
                          <span className="font-medium">{f.nombre}</span>
                          <span className="text-muted-foreground">
                            {textoFaltante(f.motivo, f.falta, f.unidad)}
                          </span>
                        </li>
                      ))}
                    </ul>
                  </li>
                ))}
              </ul>
            </section>
          )}
        </>
      )}
    </>
  );
}
