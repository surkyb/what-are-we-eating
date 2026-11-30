import { useState, type FormEvent } from "react";
import { createFileRoute, Link, useNavigate } from "@tanstack/react-router";
import { activarCuenta } from "@/functions/cuentas.functions";
import { AuthShell } from "@/components/AuthShell";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { leerError } from "@/lib/error-message";
import { anunciarExito } from "@/lib/navegacion";

export const Route = createFileRoute("/activar")({
  validateSearch: (search: Record<string, unknown>): { token?: string | undefined } => {
    const out: { token?: string | undefined } = {};
    if (typeof search["token"] === "string") out.token = search["token"];
    return out;
  },
  head: () => ({
    meta: [
      { title: "Activar cuenta — What Are We Eating" },
      { name: "description", content: "Confirma tu correo electrónico para activar tu cuenta." },
      { property: "og:title", content: "Activar cuenta — What Are We Eating" },
      { property: "og:description", content: "Activa tu cuenta en What Are We Eating." },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: ActivarPage,
});

/** Acepta el enlace completo del correo (`…/auth/activar?token=…`) o solo el token. */
function extraerToken(texto: string): string {
  const limpio = texto.trim();
  const match = /(?:^|[?&])token=([^&#\s]+)/.exec(limpio);
  if (!match?.[1]) return limpio;
  try {
    return decodeURIComponent(match[1]);
  } catch {
    return match[1];
  }
}

function ActivarPage() {
  const { token } = Route.useSearch();
  const navigate = useNavigate();
  const [texto, setTexto] = useState(() => token ?? "");
  const [enviando, setEnviando] = useState(false);
  const [error, setError] = useState("");

  async function handleSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setError("");
    const valor = extraerToken(texto);
    if (!valor) {
      setError("El token de activación es requerido.");
      return;
    }

    setEnviando(true);
    try {
      const { mensaje } = await activarCuenta({ data: { token: valor } });
      anunciarExito(mensaje);
      await navigate({ to: "/ingresar", replace: true, search: {} });
    } catch (err) {
      setError(leerError(err, "No fue posible activar la cuenta."));
    } finally {
      setEnviando(false);
    }
  }

  return (
    <AuthShell
      title="Activar mi cuenta"
      subtitle="Pega el enlace o token que recibiste por correo electrónico."
      footer={
        <>
          <Link to="/reenviar-activacion" className="font-medium text-primary hover:underline">
            Pedir otro enlace
          </Link>
          <Link to="/ingresar" search={{}} className="text-muted-foreground hover:text-foreground">
            Volver a iniciar sesión
          </Link>
        </>
      }
    >
      <form onSubmit={handleSubmit} className="space-y-4">
        <div className="space-y-1.5">
          <Label htmlFor="token">Enlace o token de activación</Label>
          <Input
            id="token"
            autoComplete="off"
            required
            aria-describedby="ayuda-token"
            value={texto}
            onChange={(e) => setTexto(e.target.value)}
            className="h-11 rounded-xl bg-card/90"
          />
          <p id="ayuda-token" className="text-xs text-muted-foreground">
            El enlace vence en 24 horas y solo sirve una vez. Si ya lo abriste y viste la
            confirmación, tu cuenta está activa: inicia sesión.
          </p>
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
          {enviando ? "Activando…" : "Activar cuenta"}
        </Button>
      </form>
    </AuthShell>
  );
}
