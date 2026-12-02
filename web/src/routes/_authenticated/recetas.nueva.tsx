import { useRef, useState, type FormEvent } from "react";
import { createFileRoute, Link, useNavigate } from "@tanstack/react-router";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Plus, Trash2 } from "lucide-react";
import { catalogosQuery, misRecetasQuery, profileQuery } from "@/lib/queries";
import {
  createReceta,
  updateReceta,
  type CategoriaDto,
  type IngredienteDto,
  type RecetaDto,
} from "@/functions/recetas.functions";
import { EmptyPanel, ErrorPanel, LoadingList, PageHeader } from "@/components/QueryStates";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import { leerError } from "@/lib/error-message";
import { anunciarExito } from "@/lib/navegacion";

export const Route = createFileRoute("/_authenticated/recetas/nueva")({
  validateSearch: (
    search: Record<string, unknown>,
  ): { copiar?: string | undefined; editar?: string | undefined } => {
    const out: { copiar?: string | undefined; editar?: string | undefined } = {};
    if (typeof search["copiar"] === "string") out.copiar = search["copiar"];
    if (typeof search["editar"] === "string") out.editar = search["editar"];
    return out;
  },
  head: () => ({
    meta: [
      { title: "Nueva receta — What Are We Eating" },
      { name: "description", content: "Crea un nuevo borrador de receta culinaria." },
      { property: "og:title", content: "Nueva receta — What Are We Eating" },
      {
        property: "og:description",
        content: "Registra nombre, categoría, ingredientes e instrucciones.",
      },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: NuevaRecetaPage,
});

function NuevaRecetaPage() {
  const { copiar, editar } = Route.useSearch();
  const { data: perfil } = useQuery(profileQuery());
  const { data: catalogos, isLoading, error, refetch } = useQuery(catalogosQuery());
  const { data: mias, isLoading: cargandoMias } = useQuery({
    ...misRecetasQuery(),
    enabled: Boolean(copiar ?? editar) && perfil?.rol === "Estandar",
  });

  if (perfil && perfil.rol !== "Estandar") {
    return (
      <EmptyPanel
        title="Solo disponible para usuarios Estándar"
        description="La autoría de recetas está reservada para cuentas con rol Estándar."
        action={
          <Button asChild>
            <Link to="/">Volver al inicio</Link>
          </Button>
        }
      />
    );
  }
  if (isLoading) return <LoadingList rows={5} />;
  if (error || !catalogos)
    return <ErrorPanel message={leerError(error)} onRetry={() => void refetch()} />;
  if (catalogos.categorias.length === 0 || catalogos.ingredientes.length === 0) {
    return (
      <EmptyPanel
        title="Catálogos incompletos"
        description="Todavía faltan categorías o ingredientes en el catálogo. Los crea un Administrador."
        action={
          <Button asChild variant="glass">
            <Link to="/mis-recetas">Volver a mis recetas</Link>
          </Button>
        }
      />
    );
  }

  if (editar && cargandoMias) return <LoadingList rows={5} />;
  const base = mias?.recetas.find((r) => r.id === (editar ?? copiar));
  if (editar && (!base || base.estado !== "Borrador")) {
    return (
      <EmptyPanel
        title="Esta receta no se puede editar"
        description="Solo puedes editar tus recetas que están en Borrador. Si fue rechazada, primero vuelve a borrador; si está en revisión o publicada, cópiala como receta nueva."
        action={
          <Button asChild variant="glass">
            <Link to="/mis-recetas">Volver a mis recetas</Link>
          </Button>
        }
      />
    );
  }
  return (
    <FormularioReceta
      key={`${editar ? "editar" : "nueva"}-${base?.id ?? ""}`}
      categorias={catalogos.categorias}
      ingredientes={catalogos.ingredientes}
      base={base}
      editando={Boolean(editar)}
    />
  );
}

interface LineaIngrediente {
  clave: number;
  ingredienteId: string;
  cantidad: string;
  unidad: string;
}

function FormularioReceta({
  categorias,
  ingredientes,
  base,
  editando,
}: {
  categorias: CategoriaDto[];
  ingredientes: IngredienteDto[];
  base: RecetaDto | undefined;
  editando: boolean;
}) {
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [nombre, setNombre] = useState(base?.nombre ?? "");
  const [descripcion, setDescripcion] = useState(base?.descripcion ?? "");
  const [categoriaId, setCategoriaId] = useState(base?.categoriaId ?? "");
  const [instrucciones, setInstrucciones] = useState(base?.instrucciones ?? "");
  const [lineas, setLineas] = useState<LineaIngrediente[]>(() =>
    base?.ingredientes.length
      ? base.ingredientes.map((i, idx) => ({
          clave: idx,
          ingredienteId: i.ingredienteId,
          cantidad: String(i.cantidad),
          unidad: i.unidad,
        }))
      : [{ clave: 0, ingredienteId: "", cantidad: "", unidad: "" }],
  );
  const nextKey = useRef(lineas.length);
  const [enviando, setEnviando] = useState(false);
  const [error, setError] = useState("");

  const actualizarLinea = (clave: number, patch: Partial<LineaIngrediente>) =>
    setLineas((prev) => prev.map((l) => (l.clave === clave ? { ...l, ...patch } : l)));

  async function handleSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setError("");
    setEnviando(true);
    try {
      const contenido = {
        nombre,
        descripcion,
        instrucciones,
        categoriaId,
        ingredientes: lineas.map((l) => ({
          ingredienteId: l.ingredienteId,
          cantidad: Number(l.cantidad),
          unidad: l.unidad,
        })),
      };
      const guardada =
        editando && base
          ? await updateReceta({ data: { recetaId: base.id, ...contenido } })
          : await createReceta({ data: contenido });
      await queryClient.invalidateQueries({ queryKey: ["recetas"] });
      anunciarExito(
        editando
          ? `«${guardada.nombre}» se actualizó.`
          : `«${guardada.nombre}» se guardó como borrador.`,
      );
      await navigate({ to: "/mis-recetas" });
    } catch (err) {
      setError(leerError(err));
    } finally {
      setEnviando(false);
    }
  }

  return (
    <div className="mx-auto max-w-3xl">
      <PageHeader
        eyebrow="Autoría"
        title={editando ? "Editar receta" : base ? "Copiar como receta nueva" : "Nueva receta"}
        description={
          editando
            ? "Puedes cambiar tu borrador hasta que lo envíes a revisión. Al guardar, se reemplazan todos sus campos."
            : "Las recetas nuevas nacen en estado Borrador. Puedes editarlas o borrarlas mientras sigan en Borrador."
        }
      />

      <form onSubmit={handleSubmit} className="glass-surface space-y-6 rounded-3xl p-6 sm:p-8">
        <div className="grid gap-5 sm:grid-cols-2">
          <div className="space-y-1.5 sm:col-span-2">
            <Label htmlFor="receta-nombre">Nombre</Label>
            <Input
              id="receta-nombre"
              required
              maxLength={200}
              value={nombre}
              onChange={(e) => setNombre(e.target.value)}
              className="h-11 rounded-xl bg-card/90"
            />
          </div>
          <div className="space-y-1.5 sm:col-span-2">
            <Label htmlFor="receta-desc">Descripción (opcional)</Label>
            <Textarea
              id="receta-desc"
              rows={2}
              value={descripcion}
              onChange={(e) => setDescripcion(e.target.value)}
              className="rounded-xl bg-card/90"
            />
          </div>
          <div className="space-y-1.5 sm:col-span-2">
            <Label htmlFor="receta-cat">Categoría</Label>
            <select
              id="receta-cat"
              required
              value={categoriaId}
              onChange={(e) => setCategoriaId(e.target.value)}
              className="h-11 w-full rounded-xl border border-input bg-card/90 px-3.5 text-sm text-foreground focus-visible:outline-hidden focus-visible:ring-2 focus-visible:ring-ring"
            >
              <option value="">Elige una categoría</option>
              {categorias.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.nombre}
                </option>
              ))}
            </select>
          </div>
        </div>

        <fieldset className="space-y-4 rounded-2xl border border-border bg-background/50 p-4 sm:p-5">
          <legend className="px-1 text-sm font-semibold text-foreground">
            Ingredientes (mínimo 1, sin duplicados)
          </legend>
          {lineas.map((linea, idx) => (
            <div key={linea.clave} className="grid gap-3 sm:grid-cols-12 sm:items-end">
              <div className="space-y-1 sm:col-span-5">
                <Label htmlFor={`ing-${linea.clave}`}>Ingrediente {idx + 1}</Label>
                <select
                  id={`ing-${linea.clave}`}
                  required
                  value={linea.ingredienteId}
                  onChange={(e) =>
                    actualizarLinea(linea.clave, {
                      ingredienteId: e.target.value,
                      unidad: ingredientes.find((i) => i.id === e.target.value)?.unidadBase ?? "",
                    })
                  }
                  className="h-10 w-full rounded-xl border border-input bg-card px-3 text-sm text-foreground"
                >
                  <option value="">Elige uno</option>
                  {ingredientes.map((i) => (
                    <option
                      key={i.id}
                      value={i.id}
                      disabled={lineas.some(
                        (l) => l.clave !== linea.clave && l.ingredienteId === i.id,
                      )}
                    >
                      {i.nombre}
                    </option>
                  ))}
                </select>
              </div>
              <div className="space-y-1 sm:col-span-3">
                <Label htmlFor={`cant-${linea.clave}`}>Cantidad</Label>
                <Input
                  id={`cant-${linea.clave}`}
                  type="number"
                  inputMode="decimal"
                  required
                  min="0.01"
                  max="99999999.99"
                  step="0.01"
                  value={linea.cantidad}
                  onChange={(e) => actualizarLinea(linea.clave, { cantidad: e.target.value })}
                  className="h-10 rounded-xl bg-card"
                />
              </div>
              <div className="space-y-1 sm:col-span-3">
                <Label htmlFor={`uni-${linea.clave}`}>Unidad</Label>
                <Input
                  id={`uni-${linea.clave}`}
                  required
                  maxLength={50}
                  value={linea.unidad}
                  onChange={(e) => actualizarLinea(linea.clave, { unidad: e.target.value })}
                  className="h-10 rounded-xl bg-card"
                />
              </div>
              <div className="sm:col-span-1">
                {lineas.length > 1 && (
                  <Button
                    type="button"
                    variant="glass"
                    size="icon"
                    aria-label={`Quitar ingrediente ${idx + 1}`}
                    onClick={() => setLineas((prev) => prev.filter((l) => l.clave !== linea.clave))}
                  >
                    <Trash2 className="size-4" aria-hidden="true" />
                  </Button>
                )}
              </div>
            </div>
          ))}
          <Button
            type="button"
            variant="glass"
            size="sm"
            onClick={() =>
              setLineas((prev) => [
                ...prev,
                { clave: nextKey.current++, ingredienteId: "", cantidad: "", unidad: "" },
              ])
            }
          >
            <Plus className="size-4" aria-hidden="true" />
            Agregar ingrediente
          </Button>
        </fieldset>

        <div className="space-y-1.5">
          <Label htmlFor="receta-inst">Preparación</Label>
          <Textarea
            id="receta-inst"
            rows={7}
            required
            value={instrucciones}
            onChange={(e) => setInstrucciones(e.target.value)}
            className="rounded-xl bg-card/90"
          />
        </div>

        {error && (
          <p
            role="alert"
            className="rounded-xl border border-destructive/30 bg-destructive/10 px-3.5 py-2.5 text-sm text-destructive"
          >
            {error}
          </p>
        )}

        <div className="flex flex-wrap items-center gap-3">
          <Button type="submit" size="lg" disabled={enviando}>
            {enviando ? "Guardando…" : editando ? "Guardar cambios" : "Guardar borrador"}
          </Button>
          <Button asChild variant="glass" size="lg">
            <Link to="/mis-recetas">Cancelar</Link>
          </Button>
        </div>
      </form>
    </div>
  );
}
