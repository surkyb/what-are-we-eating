import { createFileRoute, useNavigate } from "@tanstack/react-router";
import { useQuery } from "@tanstack/react-query";
import { Search } from "lucide-react";
import { recetasPublicadasQuery } from "@/lib/queries";
import { normalizarTexto } from "@/lib/domain";
import { EmptyPanel, ErrorPanel, LoadingGrid, PageHeader } from "@/components/QueryStates";
import { RecipeGrid } from "@/components/RecipeGrid";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { leerError } from "@/lib/error-message";
import { recordarFiltroRecetas } from "@/lib/navegacion";
import { useExito } from "@/hooks/use-exito";
import { useEffect } from "react";

export const Route = createFileRoute("/_authenticated/recetas/")({
  validateSearch: (
    search: Record<string, unknown>,
  ): { buscar?: string | undefined; categoria?: string | undefined } => {
    const out: { buscar?: string | undefined; categoria?: string | undefined } = {};
    if (typeof search["buscar"] === "string") out.buscar = search["buscar"];
    if (typeof search["categoria"] === "string") out.categoria = search["categoria"];
    return out;
  },
  head: () => ({
    meta: [
      { title: "Explorar recetas — What Are We Eating" },
      { name: "description", content: "Explora recetas publicadas por categoría o ingrediente." },
      { property: "og:title", content: "Explorar recetas — What Are We Eating" },
      { property: "og:description", content: "Catálogo editorial de recetas publicadas." },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: RecetasPage,
});

function RecetasPage() {
  const { buscar = "", categoria = "" } = Route.useSearch();
  const [exito] = useExito();
  useEffect(() => recordarFiltroRecetas({ buscar, categoria }), [buscar, categoria]);
  const navigate = useNavigate({ from: Route.fullPath });
  const { data, isLoading, error, refetch } = useQuery(recetasPublicadasQuery());

  function setFiltro(key: "buscar" | "categoria", valor: string) {
    void navigate({
      replace: true,
      search: (prev) => {
        const next: { buscar?: string; categoria?: string } = {};
        const b = key === "buscar" ? valor : prev.buscar;
        const c = key === "categoria" ? valor : prev.categoria;
        if (b) next.buscar = b;
        if (c) next.categoria = c;
        return next;
      },
    });
  }

  const recetas = data?.recetas ?? [];
  const categorias = data?.categorias ?? [];
  const buscado = normalizarTexto(buscar);
  const visibles = recetas.filter((r) => {
    if (categoria && r.categoriaId !== categoria) return false;
    if (!buscado) return true;
    return [r.nombre, ...r.ingredientes.map((i) => i.nombre)].some((t) =>
      normalizarTexto(t).includes(buscado),
    );
  });

  return (
    <>
      <PageHeader
        eyebrow="Descubre"
        title="Explorar recetas"
        description="Recetas publicadas listas para consultar. Las fotografías son editoriales ilustrativas."
      />

      {exito && (
        <p
          role="status"
          className="mb-6 rounded-2xl border border-success/30 bg-success/10 px-4 py-3 text-sm text-success"
        >
          {exito}
        </p>
      )}

      {isLoading ? (
        <LoadingGrid />
      ) : error ? (
        <ErrorPanel message={leerError(error)} onRetry={() => void refetch()} />
      ) : recetas.length === 0 ? (
        <EmptyPanel
          title="Todavía no hay recetas publicadas"
          description="Cuando un autor envíe una receta a revisión y un Administrador la publique, aparecerá aquí."
        />
      ) : (
        <>
          <div className="glass-surface mb-6 grid gap-4 rounded-3xl p-4 sm:grid-cols-12 sm:p-5">
            <div className="space-y-1.5 sm:col-span-7">
              <Label htmlFor="buscar-recetas">Buscar por nombre o ingrediente</Label>
              <div className="relative">
                <Search
                  className="pointer-events-none absolute top-1/2 left-3.5 size-4 -translate-y-1/2 text-muted-foreground"
                  aria-hidden="true"
                />
                <Input
                  id="buscar-recetas"
                  type="search"
                  placeholder="Ej. pasta, tomate, albahaca…"
                  value={buscar}
                  onChange={(e) => setFiltro("buscar", e.target.value)}
                  className="h-11 rounded-xl bg-card/90 pl-10"
                />
              </div>
            </div>
            <div className="space-y-1.5 sm:col-span-5">
              <Label htmlFor="filtro-categoria">Categoría</Label>
              <select
                id="filtro-categoria"
                value={categoria}
                onChange={(e) => setFiltro("categoria", e.target.value)}
                className="h-11 w-full rounded-xl border border-input bg-card/90 px-3.5 text-sm text-foreground focus-visible:outline-hidden focus-visible:ring-2 focus-visible:ring-ring"
              >
                <option value="">Todas las categorías</option>
                {categorias.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.nombre}
                  </option>
                ))}
              </select>
            </div>
          </div>

          <p role="status" className="mb-4 text-sm font-medium text-muted-foreground">
            {visibles.length === 1 ? "1 receta publicada" : `${visibles.length} recetas publicadas`}
          </p>

          {visibles.length === 0 ? (
            <EmptyPanel
              title="Ninguna receta coincide con tu búsqueda"
              description="Prueba con otro ingrediente o limpia el filtro de categoría."
            />
          ) : (
            <RecipeGrid recetas={visibles} categorias={categorias} />
          )}
        </>
      )}
    </>
  );
}
