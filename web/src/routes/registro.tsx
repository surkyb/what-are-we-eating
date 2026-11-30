import { useState, type FormEvent } from "react";
import { createFileRoute, Link } from "@tanstack/react-router";
import { registrarUsuario } from "@/functions/cuentas.functions";
import { AuthShell } from "@/components/AuthShell";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { validarPassword } from "@/lib/domain";
import { leerError } from "@/lib/error-message";

export const Route = createFileRoute("/registro")({
  head: () => ({
    meta: [
      { title: "Crear cuenta — What Are We Eating" },
      {
        name: "description",
        content: "Crea tu cuenta en What Are We Eating para gestionar tu despensa y recetas.",
      },
      { property: "og:title", content: "Crear cuenta — What Are We Eating" },
      { property: "og:description", content: "Regístrate para descubrir qué cocinar hoy." },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: RegistroPage,
});

function RegistroPage() {
  const [nombre, setNombre] = useState("");
  const [correo, setCorreo] = useState("");
  const [password, setPassword] = useState("");
  const [confirmacion, setConfirmacion] = useState("");
  const [enviando, setEnviando] = useState(false);
  const [error, setError] = useState("");
  const [resultado, setResultado] = useState("");

  async function handleSubmit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setError("");
    if (!nombre.trim()) {
      setError("El nombre es obligatorio.");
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
      const { mensaje } = await registrarUsuario({
        data: { nombre: nombre.trim(), correo: correo.trim(), password },
      });
      setResultado(mensaje);
    } catch (err) {
      setError(leerError(err, "No fue posible completar el registro."));
    } finally {
      setEnviando(false);
    }
  }

  if (resultado) {
    return (
      <AuthShell
        title="Revisa tu correo"
        subtitle="Solo falta activar tu cuenta antes de iniciar sesión."
      >
        <div className="space-y-4">
          <p
            role="status"
            className="rounded-xl border border-success/30 bg-success/10 px-4 py-3 text-sm text-success"
          >
            {resultado}
          </p>
          <p className="text-sm text-muted-foreground">
            El correo sale cuando se ejecuta el procesador de correos y el enlace vence en 24 horas.
            Al abrirlo, la cuenta se activa en el servidor, que responde con un mensaje de
            confirmación. También puedes pegar el enlace o el token en{" "}
            <Link to="/activar" className="font-medium text-primary hover:underline">
              Activar mi cuenta
            </Link>
            . Solo sirve una vez.
          </p>
          <div className="flex flex-wrap gap-3 pt-2">
            <Button asChild size="lg" className="flex-1">
              <Link to="/ingresar" search={{}}>
                Ir a iniciar sesión
              </Link>
            </Button>
            <Button asChild variant="glass" size="lg">
              <Link to="/reenviar-activacion">Pedir otro enlace</Link>
            </Button>
          </div>
        </div>
      </AuthShell>
    );
  }

  return (
    <AuthShell
      title="Crear una cuenta"
      subtitle="Organiza tu despensa, crea recetas y descubre qué puedes preparar."
      footer={
        <Link to="/ingresar" search={{}} className="font-medium text-primary hover:underline">
          Ya tengo cuenta · Iniciar sesión
        </Link>
      }
    >
      <form onSubmit={handleSubmit} className="space-y-4">
        <div className="space-y-1.5">
          <Label htmlFor="nombre">Nombre</Label>
          <Input
            id="nombre"
            autoComplete="name"
            required
            maxLength={100}
            value={nombre}
            onChange={(e) => setNombre(e.target.value)}
            className="h-11 rounded-xl bg-card/90"
          />
        </div>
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
        <div className="space-y-1.5">
          <Label htmlFor="password">Contraseña nueva</Label>
          <Input
            id="password"
            type="password"
            autoComplete="new-password"
            required
            aria-describedby="ayuda-pass"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            className="h-11 rounded-xl bg-card/90"
          />
          <p id="ayuda-pass" className="text-xs text-muted-foreground">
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
          {enviando ? "Creando cuenta…" : "Crear cuenta"}
        </Button>
      </form>
    </AuthShell>
  );
}
