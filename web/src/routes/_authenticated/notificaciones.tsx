import { useState } from "react";
import { createFileRoute } from "@tanstack/react-router";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Bell, CheckCheck } from "lucide-react";
import { notificacionesQuery, profileQuery } from "@/lib/queries";
import {
  markNotificacionLeida,
  updatePreferenciasNotificacion,
} from "@/functions/permisos-notificaciones.functions";
import { EmptyPanel, ErrorPanel, LoadingList, PageHeader } from "@/components/QueryStates";
import { Button } from "@/components/ui/button";
import { Switch } from "@/components/ui/switch";
import { Label } from "@/components/ui/label";
import { leerError } from "@/lib/error-message";

export const Route = createFileRoute("/_authenticated/notificaciones")({
  head: () => ({
    meta: [
      { title: "Notificaciones — What Are We Eating" },
      { name: "description", content: "Centro de notificaciones y preferencias de correo." },
      { property: "og:title", content: "Notificaciones — What Are We Eating" },
      { property: "og:description", content: "Avisos de recetas, permisos y preferencias." },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: NotificacionesPage,
});

function NotificacionesPage() {
  const queryClient = useQueryClient();
  const [soloNoLeidas, setSoloNoLeidas] = useState(false);
  const { data: perfil } = useQuery(profileQuery());
  const { data, isLoading, error, refetch } = useQuery(notificacionesQuery(soloNoLeidas));
  const [busyId, setBusyId] = useState<string | null>(null);
  const [prefBusy, setPrefBusy] = useState(false);
  const [errMsg, setErrMsg] = useState("");

  async function marcarLeida(id: string) {
    setErrMsg("");
    setBusyId(id);
    try {
      await markNotificacionLeida({ data: { id } });
      await queryClient.invalidateQueries({ queryKey: ["notificaciones"] });
    } catch (err) {
      setErrMsg(leerError(err));
    } finally {
      setBusyId(null);
    }
  }

  async function toggleCorreo(activo: boolean) {
    setErrMsg("");
    setPrefBusy(true);
    try {
      await updatePreferenciasNotificacion({ data: { correoActivo: activo } });
    } catch (err) {
      setErrMsg(leerError(err));
    } finally {
      // También tras un error: el valor guardado puede ser distinto del que se ve.
      await queryClient.invalidateQueries({ queryKey: ["me"] });
      setPrefBusy(false);
    }
  }

  return (
    <>
      <PageHeader
        eyebrow="Avisos"
        title="Notificaciones"
        description="El canal interno siempre permanece activo. Puedes activar o desactivar el envío de copias por correo electrónico."
      />

      <div className="glass-surface mb-6 flex flex-col gap-4 rounded-3xl p-5 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex items-center gap-2">
          <Button
            type="button"
            size="sm"
            variant={!soloNoLeidas ? "default" : "glass"}
            onClick={() => setSoloNoLeidas(false)}
          >
            Todas
          </Button>
          <Button
            type="button"
            size="sm"
            variant={soloNoLeidas ? "default" : "glass"}
            onClick={() => setSoloNoLeidas(true)}
          >
            Solo no leídas
          </Button>
        </div>

        <div className="flex items-center gap-3">
          <Switch
            id="pref-correo-noti"
            checked={perfil?.correoNotificacionesActivo === true}
            disabled={prefBusy || typeof perfil?.correoNotificacionesActivo !== "boolean"}
            onCheckedChange={(checked) => void toggleCorreo(checked)}
          />
          <Label htmlFor="pref-correo-noti" className="cursor-pointer text-sm">
            Recibir copias por correo
          </Label>
        </div>
      </div>

      {errMsg && (
        <p
          role="alert"
          className="mb-5 rounded-2xl border border-destructive/30 bg-destructive/10 px-4 py-3 text-sm text-destructive"
        >
          {errMsg}
        </p>
      )}

      {isLoading ? (
        <LoadingList rows={4} />
      ) : error ? (
        <ErrorPanel message={leerError(error)} onRetry={() => void refetch()} />
      ) : (data ?? []).length === 0 ? (
        <EmptyPanel
          title={
            soloNoLeidas ? "No tienes notificaciones sin leer" : "Todavía no tienes notificaciones"
          }
          description="Cuando haya novedades sobre tus recetas o solicitudes de permisos aparecerán aquí."
        />
      ) : (
        <ul className="space-y-3">
          {(data ?? []).map((n) => (
            <li
              key={n.id}
              className={`editorial-card flex flex-col gap-3 rounded-2xl p-5 sm:flex-row sm:items-start sm:justify-between ${
                !n.leida ? "border-primary/40" : ""
              }`}
            >
              <div className="flex items-start gap-3">
                <span
                  className={`mt-0.5 flex size-9 shrink-0 items-center justify-center rounded-xl ${
                    n.leida ? "bg-secondary text-muted-foreground" : "bg-primary/14 text-primary"
                  }`}
                >
                  <Bell className="size-4" aria-hidden="true" />
                </span>
                <div>
                  <div className="flex flex-wrap items-center gap-2">
                    <h2 className="font-editorial text-lg font-semibold">{n.titulo}</h2>
                    {!n.leida && (
                      <span className="rounded-full bg-primary px-2 py-0.5 text-[11px] font-semibold text-primary-foreground">
                        Nueva
                      </span>
                    )}
                  </div>
                  <p className="mt-1 text-sm text-foreground/90">{n.mensaje}</p>
                  <p className="mt-1.5 text-xs text-muted-foreground">
                    {new Date(n.fechaCreacion).toLocaleString("es-DO")}
                    {n.fechaLectura
                      ? ` · Leída el ${new Date(n.fechaLectura).toLocaleString("es-DO")}`
                      : ""}
                  </p>
                </div>
              </div>
              {!n.leida && (
                <Button
                  type="button"
                  variant="glass"
                  size="sm"
                  disabled={busyId === n.id}
                  onClick={() => void marcarLeida(n.id)}
                >
                  <CheckCheck className="size-4" aria-hidden="true" />
                  Marcar leída
                </Button>
              )}
            </li>
          ))}
        </ul>
      )}
    </>
  );
}
