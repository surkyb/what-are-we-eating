import { useState, type FormEvent } from "react";
import { createFileRoute, useNavigate } from "@tanstack/react-router";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { LogOut, ShieldCheck } from "lucide-react";
import { profileQuery } from "@/lib/queries";
import { limpiarSesion } from "@/lib/api/client";
import { cerrarSesion, changeMyPassword } from "@/functions/auth.functions";
import { updatePreferenciasNotificacion } from "@/functions/permisos-notificaciones.functions";
import { validarPassword } from "@/lib/domain";
import { ErrorPanel, LoadingList, PageHeader } from "@/components/QueryStates";
import { RolPill } from "@/components/StatusPill";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Switch } from "@/components/ui/switch";
import { leerError } from "@/lib/error-message";
import { anunciarExito } from "@/lib/navegacion";

export const Route = createFileRoute("/_authenticated/cuenta")({
  head: () => ({
    meta: [
      { title: "Mi cuenta — What Are We Eating" },
      {
        name: "description",
        content: "Información de tu cuenta, contraseña y preferencias de notificaciones.",
      },
      { property: "og:title", content: "Mi cuenta — What Are We Eating" },
      {
        property: "og:description",
        content: "Consulta tu rol, cambia contraseña y gestiona tu sesión.",
      },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: CuentaPage,
});

function CuentaPage() {
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const { data: perfil, isLoading, error, refetch } = useQuery(profileQuery());

  const [actual, setActual] = useState("");
  const [nueva, setNueva] = useState("");
  const [confirmacion, setConfirmacion] = useState("");
  const [cambiando, setCambiando] = useState(false);
  const [passError, setPassError] = useState("");
  const [prefBusy, setPrefBusy] = useState(false);
  const [prefError, setPrefError] = useState("");
  const [saliendo, setSaliendo] = useState(false);
  const [salidaError, setSalidaError] = useState("");

  if (isLoading) return <LoadingList rows={3} />;
  if (error || !perfil)
    return <ErrorPanel message={leerError(error)} onRetry={() => void refetch()} />;

  async function handleCambiarPassword(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setPassError("");
    const errPolicy = validarPassword(nueva);
    if (errPolicy) {
      setPassError(errPolicy);
      return;
    }
    if (nueva !== confirmacion) {
      setPassError("Las contraseñas nuevas no coinciden.");
      return;
    }

    setCambiando(true);
    try {
      const res = await changeMyPassword({
        data: { passwordActual: actual, passwordNueva: nueva },
      });
      // La API ya revocó todas las sesiones, incluida esta.
      await queryClient.cancelQueries();
      anunciarExito(res.mensaje);
      limpiarSesion();
      await navigate({ to: "/ingresar", replace: true, search: {} });
    } catch (err) {
      setPassError(leerError(err));
      setCambiando(false);
    }
  }

  async function handleSignOut() {
    setSalidaError("");
    setSaliendo(true);
    try {
      await queryClient.cancelQueries();
      await cerrarSesion();
      queryClient.clear();
      await navigate({ to: "/ingresar", replace: true, search: {} });
    } catch (err) {
      setSalidaError(leerError(err, "No se pudo cerrar la sesión."));
      setSaliendo(false);
    }
  }

  async function handlePref(correoActivo: boolean) {
    setPrefError("");
    setPrefBusy(true);
    try {
      await updatePreferenciasNotificacion({ data: { correoActivo } });
    } catch (err) {
      setPrefError(leerError(err));
    } finally {
      // También tras un error: el valor guardado puede ser distinto del que se ve.
      await queryClient.invalidateQueries({ queryKey: ["me"] });
      setPrefBusy(false);
    }
  }

  return (
    <div className="mx-auto max-w-3xl space-y-8">
      <PageHeader
        eyebrow="Perfil"
        title="Mi cuenta"
        description="Consulta tus datos de acceso, cambia tu contraseña o administra tus preferencias de notificaciones."
      />

      <section className="glass-surface space-y-4 rounded-3xl p-6">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div>
            <p className="text-xs font-semibold uppercase tracking-wider text-muted-foreground">
              Nombre
            </p>
            <p className="font-editorial text-2xl font-semibold text-foreground">{perfil.nombre}</p>
          </div>
          <RolPill rol={perfil.rol} />
        </div>
        <div className="border-t border-border pt-4">
          <p className="text-xs font-semibold uppercase tracking-wider text-muted-foreground">
            Correo electrónico
          </p>
          <p className="mt-1 text-sm font-medium text-foreground">{perfil.correo}</p>
        </div>
        <div className="flex items-center justify-between gap-4 border-t border-border pt-4">
          <div>
            <Label htmlFor="cuenta-noti" className="text-sm font-semibold">
              Notificaciones por correo
            </Label>
            <p className="text-xs text-muted-foreground">
              Las notificaciones dentro de la aplicación permanecen siempre activas.
            </p>
          </div>
          <Switch
            id="cuenta-noti"
            checked={perfil.correoNotificacionesActivo === true}
            disabled={prefBusy || perfil.correoNotificacionesActivo === null}
            onCheckedChange={(checked) => void handlePref(checked)}
          />
        </div>
        {perfil.correoNotificacionesActivo === null && (
          <p role="status" className="text-sm text-muted-foreground">
            No pudimos leer tu preferencia de correo. Vuelve a cargar la página para intentarlo.
          </p>
        )}
        {prefError && (
          <p
            role="alert"
            className="rounded-xl border border-destructive/30 bg-destructive/10 px-3.5 py-2.5 text-sm text-destructive"
          >
            {prefError}
          </p>
        )}
      </section>

      <section className="editorial-card space-y-4 rounded-3xl p-6">
        <div className="flex items-center gap-2.5">
          <ShieldCheck className="size-5 text-primary" aria-hidden="true" />
          <h2 className="font-editorial text-2xl font-semibold">Cambiar contraseña</h2>
        </div>
        <p className="text-sm text-muted-foreground">
          Por seguridad, al cambiar tu contraseña se cerrarán todas tus sesiones activas y deberás
          iniciar sesión nuevamente.
        </p>
        <form onSubmit={handleCambiarPassword} className="space-y-4">
          <div className="space-y-1.5">
            <Label htmlFor="pass-actual">Contraseña actual</Label>
            <Input
              id="pass-actual"
              type="password"
              autoComplete="current-password"
              required
              value={actual}
              onChange={(e) => setActual(e.target.value)}
              className="h-11 rounded-xl bg-card"
            />
          </div>
          <div className="space-y-1.5">
            <Label htmlFor="pass-nueva">Contraseña nueva</Label>
            <Input
              id="pass-nueva"
              type="password"
              autoComplete="new-password"
              required
              value={nueva}
              onChange={(e) => setNueva(e.target.value)}
              className="h-11 rounded-xl bg-card"
            />
            <p className="text-xs text-muted-foreground">
              Entre 8 y 128 caracteres, con al menos una letra y un número.
            </p>
          </div>
          <div className="space-y-1.5">
            <Label htmlFor="pass-conf">Repite la contraseña nueva</Label>
            <Input
              id="pass-conf"
              type="password"
              autoComplete="new-password"
              required
              value={confirmacion}
              onChange={(e) => setConfirmacion(e.target.value)}
              className="h-11 rounded-xl bg-card"
            />
          </div>
          {passError && (
            <p
              role="alert"
              className="rounded-xl border border-destructive/30 bg-destructive/10 px-3.5 py-2.5 text-sm text-destructive"
            >
              {passError}
            </p>
          )}
          <Button type="submit" disabled={cambiando}>
            {cambiando ? "Actualizando…" : "Actualizar contraseña"}
          </Button>
        </form>
      </section>

      <div className="flex flex-wrap items-center justify-end gap-3">
        {salidaError && (
          <p role="alert" className="text-sm text-destructive">
            {salidaError}
          </p>
        )}
        <Button type="button" variant="glass" disabled={saliendo} onClick={handleSignOut}>
          <LogOut className="size-4" aria-hidden="true" />
          Cerrar sesión
        </Button>
      </div>
    </div>
  );
}
