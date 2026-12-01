import { useState, type FormEvent } from "react";
import { createFileRoute, Link } from "@tanstack/react-router";
import { useQuery } from "@tanstack/react-query";
import { profileQuery } from "@/lib/queries";
import { useUsuarios } from "@/hooks/use-usuarios";
import { listAuditoria } from "@/functions/admin-docs-reportes.functions";
import { ENTIDADES_AUDITADAS } from "@/lib/domain";
import { EmptyPanel, ErrorPanel, LoadingList, PageHeader } from "@/components/QueryStates";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { leerError } from "@/lib/error-message";

export const Route = createFileRoute("/_authenticated/auditoria")({
  head: () => ({
    meta: [
      { title: "Auditoría — What Are We Eating" },
      {
        name: "description",
        content: "Historial cronológico inmutable de acciones administrativas y documentos.",
      },
      { property: "og:title", content: "Auditoría — What Are We Eating" },
      { property: "og:description", content: "Registro de auditoría de solo lectura." },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: AuditoriaPage,
});

function AuditoriaPage() {
  const { data: perfil } = useQuery(profileQuery());
  const { usuarios, nombreDe } = useUsuarios(perfil?.rol === "Administrador");
  const [entidad, setEntidad] = useState("");
  const [usuarioId, setUsuarioId] = useState("");
  const [entidadId, setEntidadId] = useState("");
  const [desde, setDesde] = useState("");
  const [hasta, setHasta] = useState("");
  const [filtros, setFiltros] = useState<{
    entidad?: string;
    usuarioId?: string;
    entidadId?: string;
    desde?: string;
    hasta?: string;
  }>({});

  const { data, isLoading, error, refetch } = useQuery({
    queryKey: ["admin", "auditoria", filtros],
    queryFn: () => listAuditoria({ data: filtros }),
    enabled: !perfil || perfil.rol === "Administrador",
  });

  if (perfil && perfil.rol !== "Administrador") {
    return (
      <EmptyPanel
        title="Solo disponible para Administradores"
        description="El historial de auditoría es de solo lectura y exclusivo para Administradores."
        action={
          <Button asChild>
            <Link to="/">Volver al inicio</Link>
          </Button>
        }
      />
    );
  }

  function aplicar(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const next: typeof filtros = {};
    if (entidad) next.entidad = entidad;
    if (usuarioId.trim()) next.usuarioId = usuarioId.trim();
    if (entidadId.trim()) next.entidadId = entidadId.trim();
    if (desde) next.desde = desde;
    if (hasta) next.hasta = hasta;
    setFiltros(next);
  }

  return (
    <>
      <PageHeader
        eyebrow="Trazabilidad inmutable"
        title="Auditoría"
        description="Historial cronológico de solo lectura: quién cambió qué, cuándo y comparación de valores anteriores y nuevos."
      />

      <form
        onSubmit={aplicar}
        className="glass-surface mb-6 grid gap-4 rounded-3xl p-5 sm:grid-cols-12 sm:items-end"
      >
        <div className="space-y-1.5 sm:col-span-3">
          <Label htmlFor="aud-entidad">Entidad</Label>
          <select
            id="aud-entidad"
            value={entidad}
            onChange={(e) => setEntidad(e.target.value)}
            className="h-11 w-full rounded-xl border border-input bg-card/90 px-3 text-sm"
          >
            <option value="">Todas</option>
            {ENTIDADES_AUDITADAS.map((e) => (
              <option key={e} value={e}>
                {e}
              </option>
            ))}
          </select>
        </div>
        <div className="space-y-1.5 sm:col-span-3">
          <Label htmlFor="aud-actor">Quién hizo el cambio</Label>
          <select
            id="aud-actor"
            value={usuarioId}
            onChange={(e) => setUsuarioId(e.target.value)}
            className="h-11 w-full rounded-xl border border-input bg-card/90 px-3 text-sm"
          >
            <option value="">Cualquier persona</option>
            {usuarios.map((u) => (
              <option key={u.id} value={u.id}>
                {u.nombre} ({u.correo})
              </option>
            ))}
          </select>
        </div>
        <div className="space-y-1.5 sm:col-span-3">
          <Label htmlFor="aud-entidad-id">ID de entidad</Label>
          <Input
            id="aud-entidad-id"
            placeholder="Identificador (opcional)"
            value={entidadId}
            onChange={(e) => setEntidadId(e.target.value)}
            className="h-11 rounded-xl bg-card/90"
          />
        </div>
        <div className="space-y-1.5 sm:col-span-3">
          <Label htmlFor="aud-desde">Desde</Label>
          <Input
            id="aud-desde"
            type="date"
            value={desde}
            onChange={(e) => setDesde(e.target.value)}
            className="h-11 rounded-xl bg-card/90"
          />
        </div>
        <div className="space-y-1.5 sm:col-span-3">
          <Label htmlFor="aud-hasta">Hasta</Label>
          <Input
            id="aud-hasta"
            type="date"
            value={hasta}
            onChange={(e) => setHasta(e.target.value)}
            className="h-11 rounded-xl bg-card/90"
          />
        </div>
        <div className="flex gap-2 sm:col-span-9 sm:justify-end">
          <Button type="submit" size="lg">
            Filtrar historial
          </Button>
          <Button
            type="button"
            variant="glass"
            size="lg"
            onClick={() => {
              setEntidad("");
              setUsuarioId("");
              setEntidadId("");
              setDesde("");
              setHasta("");
              setFiltros({});
            }}
          >
            Limpiar
          </Button>
        </div>
      </form>

      {isLoading ? (
        <LoadingList rows={5} />
      ) : error ? (
        <ErrorPanel message={leerError(error)} onRetry={() => void refetch()} />
      ) : (data ?? []).length === 0 ? (
        <EmptyPanel
          title="Sin eventos de auditoría"
          description="No se encontraron registros para los filtros indicados."
        />
      ) : (
        <ul className="space-y-3">
          {(data ?? []).map((r) => (
            <li key={r.id} className="editorial-card space-y-3 rounded-2xl p-5">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <div className="flex flex-wrap items-center gap-2">
                  <span className="rounded-full bg-charcoal px-2.5 py-0.5 text-xs font-semibold text-charcoal-foreground">
                    {r.entidad}
                  </span>
                  <span className="font-semibold text-foreground">{r.accion}</span>
                </div>
                <span className="text-xs text-muted-foreground">
                  {new Date(r.fecha).toLocaleString("es-DO")}
                </span>
              </div>
              <p className="text-xs text-muted-foreground break-all">
                Por:{" "}
                {nombreDe(r.usuarioActorId) ? (
                  <strong className="text-foreground">{nombreDe(r.usuarioActorId)}</strong>
                ) : (
                  <code>{r.usuarioActorId}</code>
                )}{" "}
                · Identificador de la entidad: <code>{r.entidadId}</code>
              </p>
              <div className="grid gap-3 md:grid-cols-2">
                <div className="min-w-0 rounded-xl border border-border bg-background/60 p-3">
                  <p className="text-[11px] font-semibold uppercase text-muted-foreground">
                    Valor anterior
                  </p>
                  <pre className="mt-1 overflow-x-auto text-xs text-foreground">
                    {JSON.stringify(r.valorAnterior, null, 2)}
                  </pre>
                </div>
                <div className="min-w-0 rounded-xl border border-border bg-background/60 p-3">
                  <p className="text-[11px] font-semibold uppercase text-muted-foreground">
                    Valor nuevo
                  </p>
                  <pre className="mt-1 overflow-x-auto text-xs text-foreground">
                    {JSON.stringify(r.valorNuevo, null, 2)}
                  </pre>
                </div>
              </div>
            </li>
          ))}
        </ul>
      )}
    </>
  );
}
