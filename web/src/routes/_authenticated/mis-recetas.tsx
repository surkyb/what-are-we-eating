import { useState } from "react";
import { createFileRoute, Link } from "@tanstack/react-router";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Copy, Pencil, Plus, RotateCcw, Send } from "lucide-react";
import { misRecetasQuery, profileQuery } from "@/lib/queries";
import { deleteReceta, transitionReceta, type RecetaDto } from "@/functions/recetas.functions";
import { ConfirmAction } from "@/components/ConfirmAction";
import { EmptyPanel, ErrorPanel, LoadingList, PageHeader } from "@/components/QueryStates";
import { RecipeContentBlock } from "@/components/RecipeGrid";
import { EstadoRecetaPill } from "@/components/StatusPill";
import { Button } from "@/components/ui/button";
import { leerError } from "@/lib/error-message";
import { useExito } from "@/hooks/use-exito";

export const Route = createFileRoute("/_authenticated/mis-recetas")({
  head: () => ({
    meta: [
      { title: "Mis recetas — What Are We Eating" },
      { name: "description", content: "Administra el estado editorial de tus recetas." },
      { property: "og:title", content: "Mis recetas — What Are We Eating" },
      {
        property: "og:description",
        content: "Borradores, recetas en revisión, publicadas y rechazadas.",
      },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: MisRecetasPage,
});

function MisRecetasPage() {
  const queryClient = useQueryClient();
  const { data: perfil } = useQuery(profileQuery());
  const { data, isLoading, error, refetch } = useQuery({
    ...misRecetasQuery(),
    enabled: !perfil || perfil.rol === "Estandar",
  });
  const [aviso, setAviso] = useExito();
  const [accionError, setAccionError] = useState("");
  const [procesandoId, setProcesandoId] = useState<string | null>(null);

  if (perfil && perfil.rol !== "Estandar") {
    return (
      <EmptyPanel
        title="Solo disponible para usuarios Estándar"
        description="La creación y envío de recetas pertenece al rol Estándar."
        action={
          <Button asChild>
            <Link to="/">Volver al inicio</Link>
          </Button>
        }
      />
    );
  }

  async function mover(
    receta: RecetaDto,
    accion: "enviar-a-revision" | "retomar",
    confirmacion: string,
  ) {
    setAviso("");
    setAccionError("");
    setProcesandoId(receta.id);
    try {
      await transitionReceta({ data: { recetaId: receta.id, accion } });
      await queryClient.invalidateQueries({ queryKey: ["recetas"] });
      setAviso(confirmacion);
    } catch (err) {
      setAccionError(leerError(err));
      void refetch();
    } finally {
      setProcesandoId(null);
    }
  }

  async function borrar(receta: RecetaDto) {
    setAviso("");
    setAccionError("");
    setProcesandoId(receta.id);
    try {
      await deleteReceta({ data: { recetaId: receta.id } });
      await queryClient.invalidateQueries({ queryKey: ["recetas"] });
      setAviso(`«${receta.nombre}» se borró.`);
    } catch (err) {
      setAccionError(leerError(err));
      void refetch();
    } finally {
      setProcesandoId(null);
    }
  }

  return (
    <>
      <PageHeader
        eyebrow="Autoría"
        title="Mis recetas"
        description="Sigue el ciclo editorial de tus recetas. Mientras una receta sea un borrador puedes editarla; si nunca fue rechazada, también borrarla. Las demás se corrigen copiándolas como receta nueva."
        action={
          <Button asChild>
            <Link to="/recetas/nueva" search={{ copiar: undefined }}>
              <Plus className="size-4" aria-hidden="true" />
              Crear receta
            </Link>
          </Button>
        }
      />

      {aviso && (
        <p
          role="status"
          className="mb-5 rounded-2xl border border-success/30 bg-success/10 px-4 py-3 text-sm text-success"
        >
          {aviso}
        </p>
      )}
      {accionError && (
        <p
          role="alert"
          className="mb-5 rounded-2xl border border-destructive/30 bg-destructive/10 px-4 py-3 text-sm text-destructive"
        >
          {accionError}
        </p>
      )}

      {isLoading ? (
        <LoadingList rows={4} />
      ) : error || !data ? (
        <ErrorPanel message={leerError(error)} onRetry={() => void refetch()} />
      ) : data.recetas.length === 0 ? (
        <EmptyPanel
          title="Todavía no has creado recetas"
          description="Crea tu primer borrador con ingredientes e instrucciones para enviarlo a revisión."
          action={
            <Button asChild>
              <Link to="/recetas/nueva" search={{ copiar: undefined }}>
                Crear mi primera receta
              </Link>
            </Button>
          }
        />
      ) : (
        <ul className="space-y-4">
          {data.recetas.map((receta) => {
            const cat = data.categorias.find((c) => c.id === receta.categoriaId)?.nombre;
            const busy = procesandoId === receta.id;
            return (
              <li key={receta.id} className="editorial-card space-y-4 rounded-3xl p-6">
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div>
                    <div className="flex flex-wrap items-center gap-2">
                      <EstadoRecetaPill estado={receta.estado} />
                      {cat && (
                        <span className="text-xs font-semibold tracking-wider text-primary uppercase">
                          {cat}
                        </span>
                      )}
                    </div>
                    <h2 className="font-editorial mt-2 text-2xl font-semibold text-foreground">
                      {receta.nombre}
                    </h2>
                    {receta.descripcion && (
                      <p className="mt-1 text-sm text-muted-foreground">{receta.descripcion}</p>
                    )}
                  </div>
                </div>

                {receta.motivoRechazo && (
                  <p
                    className={
                      receta.estado === "Rechazada"
                        ? "rounded-xl border border-destructive/30 bg-destructive/10 px-4 py-3 text-sm text-destructive"
                        : "rounded-xl border border-border bg-secondary/70 px-4 py-3 text-sm text-foreground"
                    }
                  >
                    <strong>
                      {receta.estado === "Rechazada"
                        ? "Motivo del rechazo: "
                        : "Último motivo de rechazo: "}
                    </strong>
                    {receta.motivoRechazo}
                  </p>
                )}

                <details className="rounded-2xl border border-border bg-background/50 p-4">
                  <summary className="cursor-pointer py-1 text-sm font-semibold text-foreground pointer-coarse:py-3">
                    Ver ingredientes y preparación
                  </summary>
                  <div className="mt-4">
                    <RecipeContentBlock receta={receta} />
                  </div>
                </details>

                <div className="flex flex-wrap items-center gap-3 pt-1">
                  {receta.estado === "Borrador" && (
                    <Button
                      type="button"
                      disabled={busy}
                      onClick={() =>
                        void mover(
                          receta,
                          "enviar-a-revision",
                          `«${receta.nombre}» se envió a revisión.`,
                        )
                      }
                    >
                      <Send className="size-4" aria-hidden="true" />
                      Enviar a revisión
                    </Button>
                  )}
                  {receta.estado === "Borrador" && (
                    <Button asChild variant="glass">
                      <Link to="/recetas/nueva" search={{ editar: receta.id }}>
                        <Pencil className="size-4" aria-hidden="true" />
                        Editar
                      </Link>
                    </Button>
                  )}
                  {receta.estado === "Rechazada" && (
                    <Button
                      type="button"
                      disabled={busy}
                      onClick={() =>
                        void mover(receta, "retomar", `«${receta.nombre}» volvió a borrador.`)
                      }
                    >
                      <RotateCcw className="size-4" aria-hidden="true" />
                      Volver a borrador
                    </Button>
                  )}
                  <Button asChild variant="glass">
                    <Link to="/recetas/nueva" search={{ copiar: receta.id }}>
                      <Copy className="size-4" aria-hidden="true" />
                      Copiar como receta nueva
                    </Link>
                  </Button>
                  {receta.estado === "Borrador" && !receta.motivoRechazo && (
                    <ConfirmAction
                      label="Borrar"
                      variant="destructive"
                      disabled={busy}
                      warning={`¿Borrar «${receta.nombre}»? No se puede deshacer.`}
                      confirmLabel="Sí, borrar"
                      onConfirm={() => borrar(receta)}
                    />
                  )}
                </div>
              </li>
            );
          })}
        </ul>
      )}
    </>
  );
}
