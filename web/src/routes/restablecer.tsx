import { useState, type FormEvent } from "react";
import { createFileRoute, Link, useNavigate } from "@tanstack/react-router";
import { restablecerPassword } from "@/functions/cuentas.functions";
import { limpiarSesion } from "@/lib/api/client";
import { AuthShell } from "@/components/AuthShell";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { validarPassword } from "@/lib/domain";
import { leerError } from "@/lib/error-message";
import { anunciarExito } from "@/lib/navegacion";

export const Route = createFileRoute("/restablecer")({
  head: () => ({
    meta: [
      { title: "Restablecer contraseña — What Are We Eating" },
      { name: "description", content: "Define una contraseña nueva para tu cuenta." },
      { property: "og:title", content: "Restablecer contraseña — What Are We Eating" },
      { property: "og:description", content: "Crea una contraseña nueva para volver a entrar." },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: RestablecerPage,
});

function RestablecerPage() {
  const navigate = useNavigate();
  const [codigo, setCodigo] = useState("");
  const [password, setPassword] = useState("");
  const [confirmacion, setConfirmacion] = useState("");
  const [enviando, setEnviando] = useState(false);
  const [error, setError] = useState("");

  async function handleSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setError("");
    if (!codigo.trim()) {
      setError("Ingresa el código de recuperación que recibiste por correo.");
      return;
    }
    const errPass = validarPassword(password);
    if (errPass) {
      setError(errPass);
      return;
    }
    if (password !== confirmacion) {
      setError("Las contraseñas no coinciden.");
      return;
    }

    setEnviando(true);
    try {
      const { mensaje } = await restablecerPassword({
        data: { codigo: codigo.trim(), passwordNueva: password },
      });
      // La API revoca las sesiones de la cuenta: tampoco se conserva ninguna en este navegador.
      limpiarSesion();
      anunciarExito(mensaje);
      await navigate({ to: "/ingresar", replace: true, search: {} });
    } catch (err) {
      setError(leerError(err, "No fue posible restablecer la contraseña."));
    } finally {
      setEnviando(false);
    }
  }

  return (
    <AuthShell
      title="Contraseña nueva"
      subtitle="Usa el código que recibiste por correo. Vence en 30 minutos y solo sirve una vez."
      footer={
        <>
          <Link to="/recuperar" className="font-medium text-primary hover:underline">
            Pedir otro código
          </Link>
          <Link to="/ingresar" search={{}} className="text-muted-foreground hover:text-foreground">
            Volver a iniciar sesión
          </Link>
        </>
      }
    >
      <form onSubmit={handleSubmit} className="space-y-4">
        <div className="space-y-1.5">
          <Label htmlFor="codigo">Código de recuperación</Label>
          <Input
            id="codigo"
            autoComplete="one-time-code"
            required
            maxLength={200}
            value={codigo}
            onChange={(e) => setCodigo(e.target.value)}
            className="h-11 rounded-xl bg-card/90"
          />
        </div>
        <div className="space-y-1.5">
          <Label htmlFor="password">Contraseña nueva</Label>
          <Input
            id="password"
            type="password"
            autoComplete="new-password"
            required
            aria-describedby="ayuda-reset"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            className="h-11 rounded-xl bg-card/90"
          />
          <p id="ayuda-reset" className="text-xs text-muted-foreground">
            Entre 8 y 128 caracteres, con al menos una letra y un número.
          </p>
        </div>
        <div className="space-y-1.5">
          <Label htmlFor="confirmacion">Repite la contraseña</Label>
          <Input
            id="confirmacion"
            type="password"
            autoComplete="new-password"
            required
            value={confirmacion}
            onChange={(e) => setConfirmacion(e.target.value)}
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
          {enviando ? "Guardando…" : "Guardar contraseña"}
        </Button>
      </form>
    </AuthShell>
  );
}
