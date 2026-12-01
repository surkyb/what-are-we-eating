import { useEffect, useState, type FormEvent } from "react";
import { createFileRoute, Link, useNavigate } from "@tanstack/react-router";
import { iniciarSesion } from "@/functions/auth.functions";
import { avisoDeSesion, obtenerToken } from "@/lib/api/client";
import { destinoSeguro } from "@/lib/navegacion";
import { useExito } from "@/hooks/use-exito";
import { AuthShell } from "@/components/AuthShell";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { leerError } from "@/lib/error-message";

export const Route = createFileRoute("/ingresar")({
  // Se devuelve `volver` siempre: el router mezcla la URL original con este resultado, así que
  // omitir la clave dejaría pasar el valor sin filtrar.
  validateSearch: (search: Record<string, unknown>): { volver?: string | undefined } => ({
    volver: destinoSeguro(search["volver"]),
  }),
  head: () => ({
    meta: [
      { title: "Iniciar sesión — What Are We Eating" },
      {
        name: "description",
        content: "Accede a tu cuenta de What Are We Eating para descubrir qué cocinar hoy.",
      },
      { property: "og:title", content: "Iniciar sesión — What Are We Eating" },
      { property: "og:description", content: "Accede a tus recetas y despensa." },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: IngresarPage,
});

function IngresarPage() {
  const volver = destinoSeguro(Route.useSearch().volver);
  const [exito] = useExito();
  const aviso = avisoDeSesion();
  const navigate = useNavigate();
  const [correo, setCorreo] = useState("");
  const [password, setPassword] = useState("");
  const [enviando, setEnviando] = useState(false);
  const [error, setError] = useState("");

  // Con una sesión abierta no tiene sentido mostrar el formulario.
  useEffect(() => {
    if (obtenerToken()) void navigate({ to: "/", replace: true });
  }, [navigate]);

  async function handleSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setError("");
    setEnviando(true);
    try {
      await iniciarSesion(correo.trim(), password);
      if (volver) await navigate({ href: volver, replace: true });
      else await navigate({ to: "/", replace: true });
    } catch (err) {
      setError(leerError(err, "No fue posible iniciar sesión."));
    } finally {
      setEnviando(false);
    }
  }

  return (
    <AuthShell
      title="Iniciar sesión"
      subtitle="Descubre qué cocinar hoy con tus ingredientes y recetas."
      footer={
        <>
          <Link to="/registro" className="font-medium text-primary hover:underline">
            Crear una cuenta
          </Link>
          <Link to="/activar" className="font-medium text-muted-foreground hover:text-foreground">
            Activar mi cuenta
          </Link>
        </>
      }
    >
      <form onSubmit={handleSubmit} className="space-y-4">
        {aviso && (
          <p
            role="status"
            className="rounded-xl border border-border bg-secondary/70 px-3.5 py-2.5 text-sm text-foreground"
          >
            {aviso}
          </p>
        )}
        {exito && (
          <p
            role="status"
            className="rounded-xl border border-success/30 bg-success/10 px-3.5 py-2.5 text-sm text-success"
          >
            {exito}
          </p>
        )}
        <div className="space-y-1.5">
          <Label htmlFor="correo">Correo electrónico</Label>
          <Input
            id="correo"
            type="email"
            autoComplete="email"
            required
            maxLength={256}
            placeholder="nombre@correo.com"
            value={correo}
            onChange={(e) => setCorreo(e.target.value)}
            className="h-11 rounded-xl bg-card/90"
          />
        </div>
        <div className="space-y-1.5">
          <div className="flex items-center justify-between gap-2">
            <Label htmlFor="password">Contraseña</Label>
            <Link
              to="/recuperar"
              className="inline-flex min-h-6 items-center text-xs font-medium text-primary hover:underline pointer-coarse:min-h-11"
            >
              ¿Olvidaste tu contraseña?
            </Link>
          </div>
          <Input
            id="password"
            type="password"
            autoComplete="current-password"
            required
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            className="h-11 rounded-xl bg-card/90"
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
        <Button type="submit" size="lg" className="w-full" disabled={enviando}>
          {enviando ? "Ingresando…" : "Iniciar sesión"}
        </Button>
      </form>
    </AuthShell>
  );
}
