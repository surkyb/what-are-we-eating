import { useRef, useState, type FormEvent } from "react";
import { createFileRoute, Link } from "@tanstack/react-router";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { ArrowRight, Package } from "lucide-react";
import { despensaQuery, profileQuery } from "@/lib/queries";
import {
  removeDespensaItem,
  upsertDespensaItem,
  type ElementoDespensaDto,
} from "@/functions/recetas.functions";
import { ConfirmAction } from "@/components/ConfirmAction";
import { EDITORIAL_PHOTOS } from "@/lib/editorial-media";
import { EmptyPanel, ErrorPanel, LoadingList, PageHeader } from "@/components/QueryStates";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { leerError } from "@/lib/error-message";

export const Route = createFileRoute("/_authenticated/despensa")({
  head: () => ({
    meta: [
      { title: "Mi despensa — What Are We Eating" },
      { name: "description", content: "Administra los ingredientes disponibles en casa." },
      { property: "og:title", content: "Mi despensa — What Are We Eating" },
      { property: "og:description", content: "Controla cantidades y unidades de tu despensa." },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: DespensaPage,
});

function DespensaPage() {
  const queryClient = useQueryClient();
  const { data: perfil } = useQuery(profileQuery());
  const { data, isLoading, error, refetch } = useQuery({
    ...despensaQuery(),
    enabled: !perfil || perfil.rol === "Estandar",
  });
  const [ingredienteId, setIngredienteId] = useState("");
  const [cantidad, setCantidad] = useState("");
  const [unidad, setUnidad] = useState("");
  const [enviando, setEnviando] = useState(false);
  const [aviso, setAviso] = useState("");
  const [formError, setFormError] = useState("");
  const cantidadRef = useRef<HTMLInputElement>(null);

  if (perfil && perfil.rol !== "Estandar") {
    return (
      <EmptyPanel
        title="Solo disponible para usuarios Estándar"
        description="La gestión de despensa personal corresponde al rol Estándar."
        action={
          <Button asChild>
            <Link to="/">Volver al inicio</Link>
          </Button>
        }
      />
    );
  }
  if (isLoading) return <LoadingList rows={5} />;
  if (error || !data)
    return <ErrorPanel message={leerError(error)} onRetry={() => void refetch()} />;

  const { elementos, ingredientes } = data;

  function elegir(id: string) {
    const existente = elementos.find((e) => e.ingredienteId === id);
    setIngredienteId(id);
    setCantidad(existente ? String(existente.cantidadDisponible) : "");
    setUnidad(existente?.unidad ?? ingredientes.find((i) => i.id === id)?.unidadBase ?? "");
    setAviso("");
    setFormError("");
  }

  async function guardar(
    id: string,
    valor: number,
    medida: string,
    msgFn: (e: ElementoDespensaDto) => string,
  ) {
    setAviso("");
    setFormError("");
    setEnviando(true);
    try {
      const guardado = await upsertDespensaItem({
        data: { ingredienteId: id, cantidad: valor, unidad: medida },
      });
      await queryClient.invalidateQueries({ queryKey: ["despensa"] });
      await queryClient.invalidateQueries({ queryKey: ["recetas", "preparables"] });
      setAviso(msgFn(guardado));
      setIngredienteId("");
      setCantidad("");
      setUnidad("");
    } catch (err) {
      setFormError(leerError(err));
    } finally {
      setEnviando(false);
    }
  }

  async function quitar(el: ElementoDespensaDto) {
    setAviso("");
    setFormError("");
    setEnviando(true);
    try {
      await removeDespensaItem({ data: { ingredienteId: el.ingredienteId } });
      await queryClient.invalidateQueries({ queryKey: ["despensa"] });
      await queryClient.invalidateQueries({ queryKey: ["recetas", "preparables"] });
      setAviso(`${el.nombre} se quitó de tu despensa.`);
      if (ingredienteId === el.ingredienteId) {
        setIngredienteId("");
        setCantidad("");
        setUnidad("");
      }
    } catch (err) {
      setFormError(leerError(err));
      void refetch();
    } finally {
      setEnviando(false);
    }
  }

  function handleSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    void guardar(
      ingredienteId,
      Number(cantidad),
      unidad,
      (item) => `Guardado: ${item.nombre}, ${item.cantidadDisponible} ${item.unidad}.`,
    );
  }

  return (
    <>
      <PageHeader
        eyebrow="Organiza"
        title="Mi despensa"
        description="Registra lo que tienes disponible en casa. Usa la misma unidad que las recetas: no se realizan conversiones automáticas."
        action={
          <Button asChild variant="glass">
            <Link to="/preparables">
              Ver qué puedo preparar
              <ArrowRight className="size-4" aria-hidden="true" />
            </Link>
          </Button>
        }
      />

      <div className="mb-8 grid gap-6 lg:grid-cols-12">
        <div className="relative hidden overflow-hidden rounded-3xl bg-charcoal lg:col-span-4 lg:block">
          <img
            src={EDITORIAL_PHOTOS.pantry.src}
            width={EDITORIAL_PHOTOS.pantry.width}
            height={EDITORIAL_PHOTOS.pantry.height}
            loading="lazy"
            alt="Ingredientes frescos y especias de despensa sobre lino claro y madera"
            className="h-full w-full object-cover"
          />
          <div className="editorial-hero-scrim absolute inset-0" />
          <div className="absolute inset-x-0 bottom-0 p-5 text-charcoal-foreground">
            <p className="text-xs font-semibold tracking-[0.14em] text-lime uppercase">Nota</p>
            <p className="mt-1 text-xs leading-relaxed text-charcoal-foreground/85">
              Si se terminó un ingrediente, márcalo como agotado (cantidad 0) para volver a
              reponerlo después; si ya no lo vas a usar, quítalo de la despensa.
            </p>
          </div>
        </div>

        <div className="glass-surface rounded-3xl p-5 sm:p-6 lg:col-span-8">
          {ingredientes.length === 0 ? (
            <p className="text-sm text-muted-foreground">
              Todavía no hay ingredientes en el catálogo. Los crea un Administrador.
            </p>
          ) : (
            <form onSubmit={handleSubmit} className="grid gap-4 sm:grid-cols-12 sm:items-end">
              <div className="space-y-1.5 sm:col-span-5">
                <Label htmlFor="despensa-ing">Ingrediente</Label>
                <select
                  id="despensa-ing"
                  required
                  value={ingredienteId}
                  onChange={(e) => elegir(e.target.value)}
                  className="h-11 w-full rounded-xl border border-input bg-card/90 px-3.5 text-sm text-foreground"
                >
                  <option value="">Elige un ingrediente</option>
                  {ingredientes.map((i) => (
                    <option key={i.id} value={i.id}>
                      {i.nombre}
                    </option>
                  ))}
                </select>
              </div>
              <div className="space-y-1.5 sm:col-span-3">
                <Label htmlFor="despensa-cant">Cantidad</Label>
                <Input
                  ref={cantidadRef}
                  id="despensa-cant"
                  type="number"
                  inputMode="decimal"
                  required
                  min="0"
                  max="99999999.99"
                  step="0.01"
                  value={cantidad}
                  onChange={(e) => setCantidad(e.target.value)}
                  className="h-11 rounded-xl bg-card/90"
                />
              </div>
              <div className="space-y-1.5 sm:col-span-2">
                <Label htmlFor="despensa-uni">Unidad</Label>
                <Input
                  id="despensa-uni"
                  required
                  maxLength={50}
                  value={unidad}
                  onChange={(e) => setUnidad(e.target.value)}
                  className="h-11 rounded-xl bg-card/90"
                />
              </div>
              <div className="sm:col-span-2">
                <Button type="submit" size="lg" className="w-full" disabled={enviando}>
                  {enviando ? "…" : "Guardar"}
                </Button>
              </div>
            </form>
          )}
          {formError && (
            <p
              role="alert"
              className="mt-4 rounded-xl border border-destructive/30 bg-destructive/10 px-3.5 py-2.5 text-sm text-destructive"
            >
              {formError}
            </p>
          )}
          {aviso && (
            <p
              role="status"
              className="mt-4 rounded-xl border border-success/30 bg-success/10 px-3.5 py-2.5 text-sm text-success"
            >
              {aviso}
            </p>
          )}
        </div>
      </div>

      {elementos.length === 0 ? (
        <EmptyPanel
          title="Tu despensa está vacía"
          description="Agrega arriba los ingredientes que tienes disponibles para empezar."
        />
      ) : (
        <ul className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
          {elementos.map((el) => (
            <li
              key={el.ingredienteId}
              className="editorial-card flex flex-col justify-between gap-4 rounded-2xl p-4"
            >
              <div className="flex items-start justify-between gap-3">
                <div className="flex items-center gap-2.5">
                  <span className="flex size-9 shrink-0 items-center justify-center rounded-xl bg-secondary text-foreground">
                    <Package className="size-4" aria-hidden="true" />
                  </span>
                  <div>
                    <p className="font-semibold text-foreground">{el.nombre}</p>
                    <p className="text-sm text-muted-foreground">
                      {el.cantidadDisponible === 0
                        ? "Agotado"
                        : `${el.cantidadDisponible} ${el.unidad}`}
                    </p>
                  </div>
                </div>
                {el.cantidadDisponible === 0 && (
                  <span className="rounded-full border border-destructive/25 bg-destructive/10 px-2.5 py-0.5 text-xs font-semibold text-destructive">
                    Agotado
                  </span>
                )}
              </div>
              <div className="flex flex-wrap gap-2">
                <Button
                  type="button"
                  variant="glass"
                  size="sm"
                  onClick={() => {
                    elegir(el.ingredienteId);
                    cantidadRef.current?.focus();
                  }}
                >
                  Editar
                </Button>
                {el.cantidadDisponible > 0 && (
                  <Button
                    type="button"
                    variant="tertiary"
                    size="sm"
                    disabled={enviando}
                    onClick={() =>
                      void guardar(
                        el.ingredienteId,
                        0,
                        el.unidad,
                        (e) => `${e.nombre} quedó agotado.`,
                      )
                    }
                  >
                    Marcar agotado
                  </Button>
                )}
                <ConfirmAction
                  label="Quitar"
                  size="sm"
                  variant="destructive"
                  disabled={enviando}
                  warning={`¿Quitar ${el.nombre} de tu despensa?`}
                  confirmLabel="Sí, quitar"
                  onConfirm={() => quitar(el)}
                />
              </div>
            </li>
          ))}
        </ul>
      )}
    </>
  );
}
