import { useState, type FormEvent } from "react";
import { createFileRoute, Link } from "@tanstack/react-router";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Plus } from "lucide-react";
import { catalogosQuery, profileQuery } from "@/lib/queries";
import {
  createCategoria,
  createIngrediente,
  deleteCategoria,
  deleteIngrediente,
} from "@/functions/recetas.functions";
import { normalizarTexto } from "@/lib/domain";
import { EmptyPanel, ErrorPanel, LoadingList, PageHeader } from "@/components/QueryStates";
import { ConfirmAction } from "@/components/ConfirmAction";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { leerError } from "@/lib/error-message";

export const Route = createFileRoute("/_authenticated/catalogos")({
  head: () => ({
    meta: [
      { title: "Catálogos — What Are We Eating" },
      {
        name: "description",
        content: "Agrega categorías e ingredientes base al catálogo culinario.",
      },
      { property: "og:title", content: "Catálogos — What Are We Eating" },
      { property: "og:description", content: "Administración de categorías e ingredientes." },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: CatalogosPage,
});

function CatalogosPage() {
  const queryClient = useQueryClient();
  const { data: perfil } = useQuery(profileQuery());
  const { data, isLoading, error, refetch } = useQuery(catalogosQuery());
  const [categoria, setCategoria] = useState("");
  const [ingrediente, setIngrediente] = useState("");
  const [unidad, setUnidad] = useState("");
  const [enviando, setEnviando] = useState(false);
  const [aviso, setAviso] = useState("");
  const [formError, setFormError] = useState("");

  if (perfil && perfil.rol !== "Administrador") {
    return (
      <EmptyPanel
        title="Solo disponible para Administradores"
        description="La gestión de catálogos está reservada al rol Administrador."
        action={
          <Button asChild>
            <Link to="/">Volver al inicio</Link>
          </Button>
        }
      />
    );
  }
  if (isLoading) return <LoadingList rows={4} />;
  if (error || !data)
    return <ErrorPanel message={leerError(error)} onRetry={() => void refetch()} />;

  const existe = (nombre: string, lista: { nombre: string }[]) =>
    lista.some((e) => normalizarTexto(e.nombre) === normalizarTexto(nombre));

  async function handleCategoria(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setAviso("");
    setFormError("");
    if (existe(categoria, data!.categorias)) {
      setFormError(`Ya existe «${categoria.trim()}».`);
      return;
    }
    setEnviando(true);
    try {
      const nueva = await createCategoria({ data: { nombre: categoria.trim() } });
      await queryClient.invalidateQueries({ queryKey: ["catalogos"] });
      setCategoria("");
      setAviso(`Se agregó la categoría «${nueva.nombre}».`);
    } catch (err) {
      setFormError(leerError(err));
    } finally {
      setEnviando(false);
    }
  }

  async function handleIngrediente(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setAviso("");
    setFormError("");
    if (existe(ingrediente, data!.ingredientes)) {
      setFormError(`Ya existe «${ingrediente.trim()}».`);
      return;
    }
    setEnviando(true);
    try {
      const nuevo = await createIngrediente({
        data: { nombre: ingrediente.trim(), unidadBase: unidad.trim() || null },
      });
      await queryClient.invalidateQueries({ queryKey: ["catalogos"] });
      setIngrediente("");
      setUnidad("");
      setAviso(`Se agregó el ingrediente «${nuevo.nombre}».`);
    } catch (err) {
      setFormError(leerError(err));
    } finally {
      setEnviando(false);
    }
  }

  async function borrar(accion: () => Promise<void>, exito: string) {
    setAviso("");
    setFormError("");
    try {
      await accion();
      setAviso(exito);
    } catch (err) {
      // El 409 trae el motivo («está en uso») en el mensaje de la API
      setFormError(leerError(err));
    } finally {
      await queryClient.invalidateQueries({ queryKey: ["catalogos"] });
    }
  }

  return (
    <>
      <PageHeader
        eyebrow="Administración"
        title="Catálogos"
        description="Crea categorías e ingredientes para las recetas y despensas. Los elementos agregados no se pueden editar; solo se pueden eliminar si ninguna receta ni despensa los usa."
      />

      {aviso && (
        <p
          role="status"
          className="mb-5 rounded-2xl border border-success/30 bg-success/10 px-4 py-3 text-sm text-success"
        >
          {aviso}
        </p>
      )}
      {formError && (
        <p
          role="alert"
          className="mb-5 rounded-2xl border border-destructive/30 bg-destructive/10 px-4 py-3 text-sm text-destructive"
        >
          {formError}
        </p>
      )}

      <div className="grid gap-8 lg:grid-cols-2">
        <section className="glass-surface space-y-5 rounded-3xl p-6">
          <div>
            <h2 className="font-editorial text-2xl font-semibold">Categorías</h2>
            <p className="mt-1 text-sm text-muted-foreground">
              {data.categorias.length} registradas
            </p>
          </div>
          <form onSubmit={handleCategoria} className="flex flex-col gap-3 sm:flex-row sm:items-end">
            <div className="flex-1 space-y-1.5">
              <Label htmlFor="nueva-categoria">Nombre de la categoría</Label>
              <Input
                id="nueva-categoria"
                required
                maxLength={100}
                value={categoria}
                onChange={(e) => setCategoria(e.target.value)}
                className="h-11 rounded-xl bg-card/90"
              />
            </div>
            <Button type="submit" size="lg" disabled={enviando}>
              <Plus className="size-4" aria-hidden="true" />
              Agregar
            </Button>
          </form>
          <div className="flex flex-wrap gap-2">
            {data.categorias.length === 0 ? (
              <p className="text-sm text-muted-foreground">Todavía no hay categorías.</p>
            ) : (
              data.categorias.map((c) => (
                <span
                  key={c.id}
                  className="inline-flex flex-wrap items-center gap-2 rounded-2xl border border-border bg-card px-3.5 py-1.5 text-sm font-medium text-foreground"
                >
                  {c.nombre}
                  <ConfirmAction
                    label="Eliminar"
                    warning={`¿Eliminar la categoría «${c.nombre}»? Solo se puede si no tiene recetas.`}
                    confirmLabel="Sí, eliminar"
                    variant="destructive"
                    size="sm"
                    onConfirm={() =>
                      borrar(
                        () => deleteCategoria({ data: { id: c.id } }),
                        `Se eliminó la categoría «${c.nombre}».`,
                      )
                    }
                  />
                </span>
              ))
            )}
          </div>
        </section>

        <section className="glass-surface space-y-5 rounded-3xl p-6">
          <div>
            <h2 className="font-editorial text-2xl font-semibold">Ingredientes</h2>
            <p className="mt-1 text-sm text-muted-foreground">
              {data.ingredientes.length} registrados
            </p>
          </div>
          <form onSubmit={handleIngrediente} className="grid gap-3 sm:grid-cols-12 sm:items-end">
            <div className="space-y-1.5 sm:col-span-7">
              <Label htmlFor="nuevo-ing">Nombre del ingrediente</Label>
              <Input
                id="nuevo-ing"
                required
                maxLength={150}
                value={ingrediente}
                onChange={(e) => setIngrediente(e.target.value)}
                className="h-11 rounded-xl bg-card/90"
              />
            </div>
            <div className="space-y-1.5 sm:col-span-5">
              <Label htmlFor="nueva-unidad">Unidad habitual</Label>
              <Input
                id="nueva-unidad"
                required
                maxLength={50}
                placeholder="g, ml, unidad…"
                value={unidad}
                onChange={(e) => setUnidad(e.target.value)}
                className="h-11 rounded-xl bg-card/90"
              />
            </div>
            <div className="sm:col-span-12 sm:flex sm:justify-end">
              <Button type="submit" size="lg" className="w-full sm:w-auto" disabled={enviando}>
                <Plus className="size-4" aria-hidden="true" />
                Agregar ingrediente
              </Button>
            </div>
          </form>
          <div className="flex flex-wrap gap-2">
            {data.ingredientes.length === 0 ? (
              <p className="text-sm text-muted-foreground">Todavía no hay ingredientes.</p>
            ) : (
              data.ingredientes.map((i) => (
                <span
                  key={i.id}
                  className="inline-flex flex-wrap items-center gap-2 rounded-2xl border border-border bg-card px-3.5 py-1.5 text-sm text-foreground"
                >
                  <strong className="font-medium">{i.nombre}</strong>
                  {i.unidadBase && (
                    <span className="ml-1 text-muted-foreground">({i.unidadBase})</span>
                  )}
                  <ConfirmAction
                    label="Eliminar"
                    warning={`¿Eliminar el ingrediente «${i.nombre}»? Solo se puede si ninguna receta ni despensa lo usa.`}
                    confirmLabel="Sí, eliminar"
                    variant="destructive"
                    size="sm"
                    onConfirm={() =>
                      borrar(
                        () => deleteIngrediente({ data: { id: i.id } }),
                        `Se eliminó el ingrediente «${i.nombre}».`,
                      )
                    }
                  />
                </span>
              ))
            )}
          </div>
        </section>
      </div>
    </>
  );
}
