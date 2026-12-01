import { useState } from "react";
import { createFileRoute, Link, useNavigate } from "@tanstack/react-router";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowLeft } from "lucide-react";
import { profileQuery, recetasPublicadasQuery } from "@/lib/queries";
import { transitionReceta } from "@/functions/recetas.functions";
import { fotoEditorialParaReceta } from "@/lib/editorial-media";
import { ConfirmAction } from "@/components/ConfirmAction";
import { EmptyPanel, ErrorPanel, LoadingList } from "@/components/QueryStates";
import { RecipeContentBlock } from "@/components/RecipeGrid";
import { Button } from "@/components/ui/button";
import { leerError } from "@/lib/error-message";
import { anunciarExito, ultimoFiltroRecetas } from "@/lib/navegacion";

export const Route = createFileRoute("/_authenticated/recetas/$id")({
  head: () => ({
    meta: [
      { title: "Detalle de receta — What Are We Eating" },
      {
        name: "description",
        content: "Ingredientes y preparación paso a paso de la receta publicada.",
      },
      { property: "og:title", content: "Detalle de receta — What Are We Eating" },
      { property: "og:description", content: "Consulta ingredientes, cantidades e instrucciones." },
      { property: "og:type", content: "article" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: DetalleRecetaPage,
});

function DetalleRecetaPage() {
  const { id } = Route.useParams();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const { data: perfil } = useQuery(profileQuery());
  const { data, isLoading, error, refetch } = useQuery(recetasPublicadasQuery());
  const [archivando, setArchivando] = useState(false);
  const [archivarError, setArchivarError] = useState("");

  if (isLoading) return <LoadingList rows={4} />;
  if (error) return <ErrorPanel message={leerError(error)} onRetry={() => void refetch()} />;

  const receta = data?.recetas.find((r) => r.id === id);
  if (!receta) {
    return (
      <EmptyPanel
        title="Receta no disponible"
        description="No se encuentra entre las recetas publicadas."
        action={
          <Button asChild>
            <Link to="/recetas" search={ultimoFiltroRecetas()}>
              Volver a recetas
            </Link>
          </Button>
        }
      />
    );
  }

  const categoria = data?.categorias.find((c) => c.id === receta.categoriaId)?.nombre ?? "";
  const foto = fotoEditorialParaReceta(receta.nombre, categoria, receta.id);

  async function handleArchivar() {
    if (!receta) return;
    setArchivarError("");
    setArchivando(true);
    try {
      await transitionReceta({ data: { recetaId: receta.id, accion: "archivar" } });
      await queryClient.invalidateQueries({ queryKey: ["recetas"] });
      anunciarExito(`«${receta.nombre}» quedó archivada.`);
      await navigate({ to: "/recetas", replace: true, search: ultimoFiltroRecetas() });
    } catch (err) {
      setArchivarError(leerError(err));
      setArchivando(false);
    }
  }

  return (
    <article className="mx-auto max-w-4xl space-y-8">
      <Button asChild variant="glass" size="sm">
        <Link to="/recetas" search={ultimoFiltroRecetas()}>
          <ArrowLeft className="size-4" aria-hidden="true" />
          Volver a recetas
        </Link>
      </Button>

      <div className="editorial-card overflow-hidden rounded-[2rem]">
        <div className="relative aspect-[16/9] overflow-hidden bg-charcoal">
          <img
            src={foto.src}
            width={foto.width}
            height={foto.height}
            alt={`Imagen editorial ilustrativa de ${receta.nombre}`}
            className="h-full w-full object-cover"
          />
          <div className="editorial-hero-scrim absolute inset-0" />
          <div className="absolute inset-x-0 bottom-0 p-6 text-charcoal-foreground sm:p-8">
            {categoria && (
              <span className="glass-dark inline-block rounded-full px-3 py-1 text-xs font-semibold">
                {categoria}
              </span>
            )}
            <h1 className="font-editorial mt-3 text-3xl font-semibold sm:text-5xl">
              {receta.nombre}
            </h1>
          </div>
        </div>

        <div className="space-y-8 p-6 sm:p-8">
          {receta.descripcion && (
            <p className="text-base leading-relaxed text-muted-foreground">{receta.descripcion}</p>
          )}
          <RecipeContentBlock receta={receta} titulo="h2" />
          <p className="text-xs text-muted-foreground">
            Nota visual: la fotografía mostrada es un recurso editorial ilustrativo.
          </p>

          {perfil?.rol === "Administrador" && (
            <section aria-label="Administración" className="border-t border-border pt-6 space-y-3">
              <p className="text-xs font-semibold tracking-[0.14em] text-muted-foreground uppercase">
                Acción de administración
              </p>
              {archivarError && (
                <p
                  role="alert"
                  className="rounded-xl border border-destructive/30 bg-destructive/10 px-3.5 py-2.5 text-sm text-destructive"
                >
                  {archivarError}
                </p>
              )}
              <ConfirmAction
                label="Archivar receta"
                confirmLabel="Sí, archivar"
                variant="destructive"
                disabled={archivando}
                warning="Dejará de verse en el catálogo público y no podrá recuperarse: Archivada es un estado final."
                onConfirm={handleArchivar}
              />
            </section>
          )}
        </div>
      </div>
    </article>
  );
}
