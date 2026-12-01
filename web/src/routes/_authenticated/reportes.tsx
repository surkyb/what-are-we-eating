import { useState, type FormEvent } from "react";
import { createFileRoute } from "@tanstack/react-router";
import { useQuery } from "@tanstack/react-query";
import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from "recharts";
import { getReportes } from "@/functions/admin-docs-reportes.functions";
import { EmptyPanel, ErrorPanel, LoadingList, PageHeader } from "@/components/QueryStates";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { leerError } from "@/lib/error-message";

export const Route = createFileRoute("/_authenticated/reportes")({
  head: () => ({
    meta: [
      { title: "Reportes — What Are We Eating" },
      {
        name: "description",
        content:
          "Agregaciones reales de solicitudes de permiso y aprobación de recetas por categoría.",
      },
      { property: "og:title", content: "Reportes — What Are We Eating" },
      { property: "og:description", content: "Reportes por período y categoría." },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: ReportesPage,
});

function ReportesPage() {
  const [desdeInput, setDesdeInput] = useState("");
  const [hastaInput, setHastaInput] = useState("");
  const [rango, setRango] = useState<{ desde?: string; hasta?: string }>({});

  const { data, isLoading, error, refetch } = useQuery({
    queryKey: ["reportes", rango],
    queryFn: () => getReportes({ data: rango }),
  });

  function aplicarFiltros(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const next: { desde?: string; hasta?: string } = {};
    if (desdeInput.trim()) next.desde = desdeInput.trim();
    if (hastaInput.trim()) next.hasta = hastaInput.trim();
    setRango(next);
  }

  return (
    <>
      <PageHeader
        eyebrow="Analítica real"
        title="Reportes"
        description={
          data?.rol === "Administrador"
            ? "Agregaciones globales de solicitudes de permiso y aprobación de recetas por categoría."
            : "Agregaciones de tus propias solicitudes de permiso y tus recetas por categoría."
        }
      />

      <form
        onSubmit={aplicarFiltros}
        className="glass-surface mb-8 grid gap-4 rounded-3xl p-5 sm:grid-cols-12 sm:items-end"
      >
        <div className="space-y-1.5 sm:col-span-4">
          <Label htmlFor="rep-desde">Desde (inclusivo)</Label>
          <Input
            id="rep-desde"
            type="date"
            value={desdeInput}
            onChange={(e) => setDesdeInput(e.target.value)}
            className="h-11 rounded-xl bg-card/90"
          />
        </div>
        <div className="space-y-1.5 sm:col-span-4">
          <Label htmlFor="rep-hasta">Hasta (inclusivo)</Label>
          <Input
            id="rep-hasta"
            type="date"
            value={hastaInput}
            onChange={(e) => setHastaInput(e.target.value)}
            className="h-11 rounded-xl bg-card/90"
          />
        </div>
        <div className="flex gap-2 sm:col-span-4">
          <Button type="submit" size="lg" className="flex-1">
            Aplicar
          </Button>
          <Button
            type="button"
            variant="glass"
            size="lg"
            onClick={() => {
              setDesdeInput("");
              setHastaInput("");
              setRango({});
            }}
          >
            Limpiar
          </Button>
        </div>
      </form>

      {isLoading ? (
        <LoadingList rows={4} />
      ) : error || !data ? (
        <ErrorPanel message={leerError(error)} onRetry={() => void refetch()} />
      ) : (
        <div className="space-y-8">
          <section className="editorial-card space-y-6 rounded-3xl p-6">
            <div className="flex flex-wrap items-baseline justify-between gap-2">
              <div>
                <h2 className="font-editorial text-2xl font-semibold">
                  Aprobación de recetas por categoría
                </h2>
                <p className="text-sm text-muted-foreground">
                  Total en el período: <strong>{data.recetasPorCategoria.total}</strong>
                </p>
                <p className="mt-1 text-xs text-muted-foreground">
                  El período se aplica a la fecha de creación (días en UTC). Publicadas incluye las
                  archivadas y Rechazadas incluye las que tienen un rechazo registrado aunque hayan
                  cambiado de estado, así que las columnas pueden sumar más que el total.
                </p>
              </div>
            </div>

            {data.recetasPorCategoria.filas.length === 0 ? (
              <EmptyPanel
                title="Sin recetas en el rango seleccionado"
                description="No hay recetas registradas para este período."
              />
            ) : (
              <>
                <div className="h-64 w-full">
                  <ResponsiveContainer width="100%" height="100%">
                    <BarChart data={data.recetasPorCategoria.filas}>
                      <CartesianGrid strokeDasharray="3 3" opacity={0.25} />
                      <XAxis dataKey="categoriaNombre" tick={{ fontSize: 12 }} />
                      <YAxis allowDecimals={false} tick={{ fontSize: 12 }} />
                      <Tooltip />
                      <Bar
                        dataKey="publicadas"
                        name="Publicadas"
                        fill="var(--color-chart-2)"
                        radius={[6, 6, 0, 0]}
                      />
                      <Bar
                        dataKey="enRevision"
                        name="En revisión"
                        fill="var(--color-chart-1)"
                        radius={[6, 6, 0, 0]}
                      />
                      <Bar
                        dataKey="rechazadas"
                        name="Rechazadas"
                        fill="var(--color-chart-5)"
                        radius={[6, 6, 0, 0]}
                      />
                    </BarChart>
                  </ResponsiveContainer>
                </div>

                <div className="overflow-x-auto">
                  <table className="w-full text-left text-sm">
                    <thead className="border-b border-border text-xs uppercase text-muted-foreground">
                      <tr>
                        <th className="py-2.5 pr-4">Categoría</th>
                        <th className="px-3 py-2.5">Total</th>
                        <th className="px-3 py-2.5">Publicadas</th>
                        <th className="px-3 py-2.5">Rechazadas</th>
                        <th className="px-3 py-2.5">En revisión</th>
                        <th className="pl-3 py-2.5">Tasa de aprobación</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-border">
                      {data.recetasPorCategoria.filas.map((f) => (
                        <tr key={f.categoriaId}>
                          <td className="py-2.5 pr-4 font-medium">{f.categoriaNombre}</td>
                          <td className="px-3 py-2.5">{f.total}</td>
                          <td className="px-3 py-2.5">{f.publicadas}</td>
                          <td className="px-3 py-2.5">{f.rechazadas}</td>
                          <td className="px-3 py-2.5">{f.enRevision}</td>
                          <td className="pl-3 py-2.5">
                            {f.tasaAprobacion === null
                              ? "—"
                              : `${(f.tasaAprobacion * 100).toFixed(1)}%`}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </>
            )}
          </section>

          <section className="editorial-card space-y-6 rounded-3xl p-6">
            <div>
              <h2 className="font-editorial text-2xl font-semibold">
                Solicitudes de permiso por período y estado
              </h2>
              <p className="text-sm text-muted-foreground">
                Total en el período: <strong>{data.solicitudes.total}</strong>
              </p>
            </div>

            {data.solicitudes.filas.length === 0 ? (
              <EmptyPanel
                title="Sin solicitudes en el rango seleccionado"
                description="No hay solicitudes de permiso registradas para este período."
              />
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-left text-sm">
                  <thead className="border-b border-border text-xs uppercase text-muted-foreground">
                    <tr>
                      <th className="py-2.5 pr-4">Período</th>
                      <th className="px-3 py-2.5">Estado</th>
                      <th className="pl-3 py-2.5">Cantidad</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-border">
                    {data.solicitudes.filas.map((f, i) => (
                      <tr key={`${f.anio}-${f.mes}-${f.estado}-${i}`}>
                        <td className="py-2.5 pr-4 font-medium">
                          {f.anio}-{String(f.mes).padStart(2, "0")}
                        </td>
                        <td className="px-3 py-2.5">{f.estado}</td>
                        <td className="pl-3 py-2.5 font-semibold">{f.cantidad}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>
        </div>
      )}
    </>
  );
}
