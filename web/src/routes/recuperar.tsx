import { useState, type FormEvent } from "react";
import { createFileRoute, Link } from "@tanstack/react-router";
import { solicitarRecuperacion } from "@/functions/cuentas.functions";
import { AuthShell } from "@/components/AuthShell";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { leerError } from "@/lib/error-message";

export const Route = createFileRoute("/recuperar")({
  head: () => ({
    meta: [
      { title: "Recuperar contraseña — What Are We Eating" },
      { name: "description", content: "Recibe un código para crear una contraseña nueva." },
      { property: "og:title", content: "Recuperar contraseña — What Are We Eating" },
      { property: "og:description", content: "Recupera el acceso a tu cuenta." },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: RecuperarPage,
});

function RecuperarPage() {
  const [correo, setCorreo] = useState("");
  const [enviando, setEnviando] = useState(false);
  const [error, setError] = useState("");
  const [resultado, setResultado] = useState("");

  async function handleSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setError("");
    setResultado("");
    setEnviando(true);
    try {
      // La API responde lo mismo exista o no el correo (RF-CA-09, RF-CA-10)
      const { mensaje } = await solicitarRecuperacion({ data: { correo: correo.trim() } });
      setResultado(
        `${mensaje} Vence en 30 minutos y solo sirve una vez. El correo sale cuando se ejecuta el procesador de correos; pega el código en «Ya tengo un código».`,
      );
    } catch (err) {
      setError(leerError(err));
    } finally {
      setEnviando(false);
    }
  }

  return (
    <AuthShell
      title="Recuperar contraseña"
      subtitle="Te enviaremos un código para establecer una contraseña nueva."
      footer={
        <>
          <Link to="/restablecer" className="font-medium text-primary hover:underline">
            Ya tengo un código
          </Link>
          <Link to="/ingresar" search={{}} className="text-muted-foreground hover:text-foreground">
            Volver a iniciar sesión
          </Link>
        </>
      }
    >
      <form onSubmit={handleSubmit} className="space-y-4">
        <div className="space-y-1.5">
          <Label htmlFor="correo">Correo electrónico</Label>
          <Input
            id="correo"
            type="email"
            autoComplete="email"
            required
            maxLength={256}
            value={correo}
            onChange={(e) => setCorreo(e.target.value)}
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
        {resultado && (
          <p
            role="status"
            className="rounded-xl border border-success/30 bg-success/10 px-3.5 py-2.5 text-sm text-success"
          >
            {resultado}
          </p>
        )}
        <Button type="submit" size="lg" className="w-full" disabled={enviando}>
          {enviando ? "Enviando…" : "Enviar recuperación"}
        </Button>
      </form>
    </AuthShell>
  );
}
