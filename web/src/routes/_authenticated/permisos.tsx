import { useState, useId } from "react";
import { createFileRoute } from "@tanstack/react-router";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Check, KeyRound } from "lucide-react";
import { misSolicitudesQuery, profileQuery, solicitudesPendientesQuery } from "@/lib/queries";
import {
  createSolicitudPermiso,
  resolveSolicitudPermiso,
  type SolicitudPermisoDto,
} from "@/functions/permisos-notificaciones.functions";
import { CATALOGO_PERMISOS, LONGITUD_MAXIMA_MOTIVO } from "@/lib/domain";
import { ConfirmAction } from "@/components/ConfirmAction";
import { EmptyPanel, ErrorPanel, LoadingList, PageHeader } from "@/components/QueryStates";
import { EstadoSolicitudPill } from "@/components/StatusPill";
import { Button } from "@/components/ui/button";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import { leerError } from "@/lib/error-message";

export const Route = createFileRoute("/_authenticated/permisos")({
  head: () => ({
    meta: [
      { title: "Solicitudes de permisos — What Are We Eating" },
      {
        name: "description",
        content: "Solicita o resuelve permisos especiales dentro del sistema.",
      },
      { property: "og:title", content: "Solicitudes de permisos — What Are We Eating" },
      {
        property: "og:description",
        content: "Gestión de permisos de directorio y recetas preparables.",
      },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: PermisosPage,
});

const DESCRIPCION_PERMISO: Record<string, string> = {
  "recetas.consultar-preparables":
    "Habilita la consulta de recetas que puedes preparar según tu despensa.",
  "directorio.consultar": "Habilita el acceso al directorio de usuarios activos (nombres y roles).",
};

function PermisosPage() {
  const queryClient = useQueryClient();
  const { data: perfil } = useQuery(profileQuery());
  const isAdmin = perfil?.rol === "Administrador";

  const miasQ = useQuery(misSolicitudesQuery());
  const pendientesQ = useQuery({
    ...solicitudesPendientesQuery(),
    enabled: Boolean(isAdmin),
  });

  const [aviso, setAviso] = useState("");
  const [errorMsg, setErrorMsg] = useState("");
  const [busyKey, setBusyKey] = useState<string | null>(null);

  async function solicitar(permiso: string) {
    setAviso("");
    setErrorMsg("");
    setBusyKey(permiso);
    try {
      await createSolicitudPermiso({ data: { permiso } });
      await queryClient.invalidateQueries({ queryKey: ["permisos"] });
      setAviso(`Solicitud enviada para «${permiso}».`);
    } catch (err) {
      setErrorMsg(leerError(err));
    } finally {
      setBusyKey(null);
    }
  }

  async function resolver(
    sol: SolicitudPermisoDto,
    accion: "aprobar" | "rechazar",
    motivo?: string,
  ) {
    setAviso("");
    setErrorMsg("");
    setBusyKey(sol.id);
    try {
      await resolveSolicitudPermiso({
        data: motivo ? { solicitudId: sol.id, accion, motivo } : { solicitudId: sol.id, accion },
      });
      await queryClient.invalidateQueries({ queryKey: ["permisos"] });
      await queryClient.invalidateQueries({ queryKey: ["directorio"] });
      setAviso(
        accion === "aprobar"
          ? `Permiso «${sol.permiso}» aprobado y aplicado automáticamente.`
          : `Solicitud de «${sol.permiso}» rechazada.`,
      );
    } catch (err) {
      setErrorMsg(leerError(err));
    } finally {
      setBusyKey(null);
    }
  }

  return (
    <>
      <PageHeader
        eyebrow="Autorización"
        title={isAdmin ? "Solicitudes de permisos" : "Mis solicitudes de permisos"}
        description={
          isAdmin
            ? "Aprueba o rechaza solicitudes pendientes. Ningún administrador puede resolver su propia solicitud."
            : "Solicita acceso a funcionalidades protegidas y consulta el estado de tus solicitudes."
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
      {errorMsg && (
        <p
          role="alert"
          className="mb-5 rounded-2xl border border-destructive/30 bg-destructive/10 px-4 py-3 text-sm text-destructive"
        >
          {errorMsg}
        </p>
      )}

      {isAdmin && (
        <section className="mb-10 space-y-4">
          <h2 className="font-editorial text-2xl font-semibold">Pendientes de resolución</h2>
          {pendientesQ.isLoading ? (
            <LoadingList rows={3} />
          ) : pendientesQ.error ? (
            <ErrorPanel
              message={leerError(pendientesQ.error)}
              onRetry={() => void pendientesQ.refetch()}
            />
          ) : (pendientesQ.data ?? []).length === 0 ? (
            <EmptyPanel
              title="Sin solicitudes pendientes"
              description="No hay solicitudes de permiso esperando decisión en este momento."
            />
          ) : (
            <ul className="space-y-4">
              {(pendientesQ.data ?? []).map((sol) => {
                const esPropia = sol.solicitanteId === perfil?.id;
                const busy = busyKey === sol.id;
                return (
                  <li key={sol.id} className="editorial-card space-y-4 rounded-3xl p-6">
                    <div className="flex flex-wrap items-center justify-between gap-3">
                      <div>
                        <div className="flex flex-wrap items-center gap-2">
                          <EstadoSolicitudPill estado={sol.estado} />
                          <code className="rounded-lg bg-secondary px-2 py-0.5 text-xs font-semibold">
                            {sol.permiso}
                          </code>
                        </div>
                        <p className="mt-2 text-sm font-medium text-foreground">
                          Solicitante: {sol.solicitanteNombre ?? sol.solicitanteId}
                        </p>
                        <p className="text-xs text-muted-foreground">
                          Creada el {new Date(sol.fechaCreacion).toLocaleString("es-DO")}
                        </p>
                      </div>
                    </div>

                    {esPropia ? (
                      <p className="rounded-xl border border-border bg-secondary/70 px-3.5 py-2.5 text-xs text-muted-foreground">
                        Esta solicitud es tuya: otro Administrador debe resolverla (auto-resolución
                        bloqueada).
                      </p>
                    ) : (
                      <div className="space-y-3 border-t border-border pt-4">
                        <ConfirmAction
                          label="Aprobar y aplicar"
                          confirmLabel="Sí, aprobar"
                          disabled={busy}
                          warning="El permiso se concederá y aplicará inmediatamente al solicitante."
                          onConfirm={() => resolver(sol, "aprobar")}
                        />
                        <RechazoPermisoForm
                          disabled={busy}
                          onRechazar={(motivo) => void resolver(sol, "rechazar", motivo)}
                        />
                      </div>
                    )}
                  </li>
                );
              })}
            </ul>
          )}
        </section>
      )}

      <section className="space-y-6">
        <div className="grid gap-4 md:grid-cols-2">
          {CATALOGO_PERMISOS.map((permiso) => {
            const misDeEste = (miasQ.data ?? []).filter((s) => s.permiso === permiso);
            const yaAplicado = misDeEste.some((s) => s.estado === "Aplicada");
            const pendiente = misDeEste.some((s) => s.estado === "Pendiente");
            return (
              <div
                key={permiso}
                className="glass-surface flex flex-col justify-between gap-4 rounded-3xl p-5"
              >
                <div>
                  <div className="flex items-center gap-2">
                    <KeyRound className="size-4 text-primary" aria-hidden="true" />
                    <code className="text-xs font-semibold text-foreground">{permiso}</code>
                  </div>
                  <p className="mt-2 text-sm text-muted-foreground">
                    {DESCRIPCION_PERMISO[permiso]}
                  </p>
                </div>
                <div>
                  {yaAplicado ? (
                    <span className="inline-flex items-center gap-1.5 rounded-full bg-success/14 px-3 py-1 text-xs font-semibold text-success">
                      <Check className="size-3.5" aria-hidden="true" />
                      Permiso concedido
                    </span>
                  ) : pendiente ? (
                    <EstadoSolicitudPill estado="Pendiente" />
                  ) : (
                    <Button
                      type="button"
                      size="sm"
                      disabled={busyKey === permiso}
                      onClick={() => void solicitar(permiso)}
                    >
                      {busyKey === permiso ? "Solicitando…" : "Solicitar permiso"}
                    </Button>
                  )}
                </div>
              </div>
            );
          })}
        </div>

        <div className="space-y-3">
          <h2 className="font-editorial text-2xl font-semibold">Historial de mis solicitudes</h2>
          {miasQ.isLoading ? (
            <LoadingList rows={2} />
          ) : miasQ.error ? (
            <ErrorPanel message={leerError(miasQ.error)} onRetry={() => void miasQ.refetch()} />
          ) : (miasQ.data ?? []).length === 0 ? (
            <EmptyPanel
              title="Aún no has enviado solicitudes"
              description="Puedes solicitar cualquiera de los permisos disponibles arriba."
            />
          ) : (
            <ul className="space-y-3">
              {[...(miasQ.data ?? [])].reverse().map((s) => (
                <li
                  key={s.id}
                  className="editorial-card flex flex-col gap-2 rounded-2xl p-4 sm:flex-row sm:items-center sm:justify-between"
                >
                  <div>
                    <div className="flex flex-wrap items-center gap-2">
                      <code className="text-xs font-semibold">{s.permiso}</code>
                      <EstadoSolicitudPill estado={s.estado} />
                    </div>
                    <p className="mt-1 text-xs text-muted-foreground">
                      Solicitada: {new Date(s.fechaCreacion).toLocaleString("es-DO")}
                      {s.fechaResolucion
                        ? ` · Resuelta: ${new Date(s.fechaResolucion).toLocaleString("es-DO")}`
                        : ""}
                    </p>
                    {s.motivoRechazo && (
                      <p className="mt-1 text-xs text-destructive">Motivo: {s.motivoRechazo}</p>
                    )}
                  </div>
                </li>
              ))}
            </ul>
          )}
        </div>
      </section>
    </>
  );
}

function RechazoPermisoForm({
  disabled,
  onRechazar,
}: {
  disabled: boolean;
  onRechazar: (motivo: string) => void;
}) {
  const [motivo, setMotivo] = useState("");
  const campo = useId();
  return (
    <div className="space-y-2 rounded-2xl border border-border bg-background/60 p-3.5">
      <Label htmlFor={campo}>Motivo del rechazo (máx. {LONGITUD_MAXIMA_MOTIVO} caracteres)</Label>
      <Textarea
        id={campo}
        rows={2}
        required
        maxLength={LONGITUD_MAXIMA_MOTIVO}
        value={motivo}
        onChange={(e) => setMotivo(e.target.value)}
        className="rounded-xl bg-card"
      />
      <ConfirmAction
        size="sm"
        variant="destructive"
        label="Rechazar solicitud"
        confirmLabel="Sí, rechazar"
        warning="El motivo se enviará a la persona autora y la decisión no se puede deshacer."
        disabled={disabled || !motivo.trim()}
        onConfirm={() => onRechazar(motivo.trim())}
      />
    </div>
  );
}
