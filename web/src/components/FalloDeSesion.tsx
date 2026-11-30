import { limpiarSesion } from "@/lib/api/client";
import { ErrorPanel } from "@/components/QueryStates";
import { Button } from "@/components/ui/button";

/**
 * Se muestra cuando hay sesión pero no se pudo cargar el perfil. Siempre deja una salida:
 * reintentar o quitar la sesión de este navegador.
 */
export function FalloDeSesion({
  mensaje,
  onReintentar,
  onSalir,
}: {
  mensaje: string;
  onReintentar: () => void;
  onSalir?: () => void;
}) {
  return (
    <main className="mx-auto max-w-3xl space-y-4 px-4 py-12">
      <h1 className="font-editorial text-3xl font-semibold">No pudimos abrir tu sesión</h1>
      <ErrorPanel message={mensaje} onRetry={onReintentar} />
      <p className="text-sm text-muted-foreground">
        También puedes salir en este equipo. Si el servidor no responde, no podrá confirmar el
        cierre y la sesión seguirá válida en él hasta que venza.
      </p>
      <Button
        type="button"
        variant="glass"
        onClick={() => {
          limpiarSesion();
          onSalir?.();
        }}
      >
        Salir en este equipo
      </Button>
    </main>
  );
}
