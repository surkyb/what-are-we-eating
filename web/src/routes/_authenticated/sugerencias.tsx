import { useState, type FormEvent } from "react";
import { createFileRoute } from "@tanstack/react-router";
import { CloudSun, MapPin, Thermometer } from "lucide-react";
import { getSugerenciasClima, type SugerenciaRecetasDto } from "@/functions/recetas.functions";
import { EmptyPanel, PageHeader } from "@/components/QueryStates";
import { RecipeGrid } from "@/components/RecipeGrid";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { leerError } from "@/lib/error-message";

export const Route = createFileRoute("/_authenticated/sugerencias")({
  head: () => ({
    meta: [
      { title: "¿Qué cocino hoy? — What Are We Eating" },
      {
        name: "description",
        content: "Recibe sugerencias de recetas publicadas según el clima actual de tu ciudad.",
      },
      { property: "og:title", content: "¿Qué cocino hoy? — What Are We Eating" },
      { property: "og:description", content: "Sugerencias culinarias basadas en el clima." },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: SugerenciasPage,
});

function SugerenciasPage() {
  const [ciudad, setCiudad] = useState("");
  const [sugerencia, setSugerencia] = useState<SugerenciaRecetasDto | null>(null);
  const [consultando, setConsultando] = useState(false);
  const [error, setError] = useState("");

  async function handleSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setError("");
    setSugerencia(null);
    setConsultando(true);
    try {
      const res = await getSugerenciasClima({ data: { ciudad: ciudad.trim() } });
      setSugerencia(res);
    } catch (err) {
      setError(leerError(err, "No fue posible consultar el clima."));
    } finally {
      setConsultando(false);
    }
  }

  return (
    <>
      <PageHeader
        eyebrow="Clima en vivo"
        title="¿Qué cocino hoy?"
        description="Introduce una ciudad para consultar el clima actual y sugerir recetas publicadas. Esta consulta no utiliza tu despensa."
      />

      <form
        onSubmit={handleSubmit}
        className="glass-surface mb-8 flex flex-col gap-4 rounded-3xl p-5 sm:flex-row sm:items-end"
      >
        <div className="flex-1 space-y-1.5">
          <Label htmlFor="ciudad-clima">Ciudad</Label>
          <div className="relative">
            <MapPin
              className="pointer-events-none absolute top-1/2 left-3.5 size-4 -translate-y-1/2 text-muted-foreground"
              aria-hidden="true"
            />
            <Input
              id="ciudad-clima"
              required
              maxLength={100}
              placeholder="Ej. Santo Domingo, Madrid, Bogotá…"
              value={ciudad}
              onChange={(e) => setCiudad(e.target.value)}
              className="h-11 rounded-xl bg-card/90 pl-10"
            />
          </div>
        </div>
        <Button type="submit" size="lg" disabled={consultando}>
          <CloudSun className="size-4" aria-hidden="true" />
          {consultando ? "Consultando…" : "Sugerir recetas"}
        </Button>
      </form>

      {error && (
        <p
          role="alert"
          className="mb-6 rounded-2xl border border-destructive/30 bg-destructive/10 px-4 py-3 text-sm text-destructive"
        >
          {error}
        </p>
      )}

      {sugerencia && (
        <section aria-live="polite" className="space-y-6">
          <div className="rounded-3xl bg-charcoal p-6 text-charcoal-foreground sm:flex sm:items-center sm:justify-between">
            <div>
              <p className="text-xs font-semibold tracking-[0.16em] text-lime uppercase">
                Clima actual
              </p>
              <h2 className="font-editorial mt-1 text-2xl font-semibold sm:text-3xl">
                {sugerencia.clima.ciudad}
                {sugerencia.clima.pais ? `, ${sugerencia.clima.pais}` : ""}
              </h2>
              <p className="mt-1 text-sm text-charcoal-foreground/85">{sugerencia.criterio}</p>
            </div>
            <div className="glass-dark mt-4 inline-flex items-center gap-3 rounded-2xl px-4 py-3 sm:mt-0">
              <Thermometer className="size-5 text-primary" aria-hidden="true" />
              <div>
                <p className="text-2xl font-bold leading-none">
                  {sugerencia.clima.temperaturaC} °C
                </p>
                <p className="mt-1 text-xs capitalize text-charcoal-foreground/80">
                  {sugerencia.clima.descripcion}
                </p>
              </div>
            </div>
          </div>

          {sugerencia.recetas.length === 0 ? (
            <EmptyPanel
              title="Todavía no hay recetas publicadas"
              description="Aún no existen recetas publicadas para recomendar con este clima."
            />
          ) : (
            <RecipeGrid recetas={sugerencia.recetas} />
          )}
        </section>
      )}
    </>
  );
}
