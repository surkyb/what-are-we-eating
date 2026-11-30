import { Link } from "@tanstack/react-router";
import { fotoEditorialParaReceta } from "@/lib/editorial-media";
import type { CategoriaDto, RecetaDto } from "@/functions/recetas.functions";

export function RecipeGrid({
  recetas,
  categorias,
}: {
  recetas: RecetaDto[];
  categorias?: CategoriaDto[];
}) {
  return (
    <ul className="grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
      {recetas.map((receta) => {
        const categoria = categorias?.find((c) => c.id === receta.categoriaId)?.nombre;
        const foto = fotoEditorialParaReceta(receta.nombre, categoria ?? "", receta.id);
        return (
          <li key={receta.id} className="min-w-0">
            <Link
              to="/recetas/$id"
              params={{ id: receta.id }}
              className="editorial-card group flex h-full flex-col overflow-hidden rounded-3xl focus-visible:outline-hidden focus-visible:ring-2 focus-visible:ring-ring"
            >
              <div className="relative aspect-[4/3] overflow-hidden bg-charcoal">
                <img
                  src={foto.src}
                  width={foto.width}
                  height={foto.height}
                  loading="lazy"
                  alt={`Imagen editorial ilustrativa para ${receta.nombre}`}
                  className="h-full w-full object-cover transition-transform duration-500 group-hover:scale-[1.04]"
                />
                {categoria && (
                  <span className="glass-dark absolute top-3 left-3 rounded-full px-3 py-1 text-xs font-semibold">
                    {categoria}
                  </span>
                )}
              </div>
              <div className="flex flex-1 flex-col p-5">
                <h2 className="font-editorial text-xl leading-snug font-semibold text-foreground group-hover:text-primary">
                  {receta.nombre}
                </h2>
                {receta.descripcion && (
                  <p className="mt-2 line-clamp-2 text-sm text-muted-foreground">
                    {receta.descripcion}
                  </p>
                )}
                <div className="mt-auto pt-4 text-xs font-medium text-muted-foreground">
                  {receta.ingredientes.length === 1
                    ? "1 ingrediente"
                    : `${receta.ingredientes.length} ingredientes`}
                </div>
              </div>
            </Link>
          </li>
        );
      })}
    </ul>
  );
}

export function RecipeContentBlock({
  receta,
  titulo: Titulo = "h3",
}: {
  receta: RecetaDto;
  titulo?: "h2" | "h3";
}) {
  return (
    <div className="grid gap-6 md:grid-cols-12">
      <section className="md:col-span-5">
        <Titulo className="font-editorial text-lg font-semibold text-foreground">
          Ingredientes
        </Titulo>
        {receta.ingredientes.length === 0 ? (
          <p className="mt-2 text-sm text-muted-foreground">Sin ingredientes registrados.</p>
        ) : (
          <ul className="mt-3 divide-y divide-border rounded-2xl border border-border bg-background/60">
            {receta.ingredientes.map((ing) => (
              <li
                key={ing.ingredienteId}
                className="flex items-center justify-between gap-3 px-4 py-2.5 text-sm"
              >
                <span className="font-medium text-foreground">{ing.nombre}</span>
                <span className="shrink-0 text-muted-foreground">
                  {ing.cantidad} {ing.unidad}
                </span>
              </li>
            ))}
          </ul>
        )}
      </section>
      <section className="md:col-span-7">
        <Titulo className="font-editorial text-lg font-semibold text-foreground">
          Preparación
        </Titulo>
        <p className="mt-3 whitespace-pre-line text-sm leading-relaxed text-foreground/90">
          {receta.instrucciones}
        </p>
      </section>
    </div>
  );
}
