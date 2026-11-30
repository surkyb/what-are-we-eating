import {
  etiquetaEstadoReceta,
  etiquetaRol,
  type EstadoCorreo,
  type EstadoReceta,
  type EstadoSolicitudPermiso,
  type RolUsuario,
} from "@/lib/domain";
import { cn } from "@/lib/utils";

export function EstadoRecetaPill({ estado }: { estado: EstadoReceta }) {
  const styles: Record<EstadoReceta, string> = {
    Borrador: "bg-secondary text-foreground border-border",
    EnRevision: "bg-primary/14 text-primary border-primary/25",
    Publicada: "bg-success/14 text-success border-success/25",
    Rechazada: "bg-destructive/12 text-destructive border-destructive/25",
    Archivada: "bg-charcoal/10 text-muted-foreground border-charcoal/15",
  };
  return (
    <span
      className={cn(
        "inline-flex items-center rounded-full border px-2.5 py-0.5 text-xs font-semibold",
        styles[estado],
      )}
    >
      {etiquetaEstadoReceta(estado)}
    </span>
  );
}

export function EstadoSolicitudPill({ estado }: { estado: EstadoSolicitudPermiso }) {
  const styles: Record<EstadoSolicitudPermiso, string> = {
    Pendiente: "bg-primary/14 text-primary border-primary/25",
    Aprobada: "bg-lime text-lime-foreground border-charcoal/15",
    Aplicada: "bg-success/14 text-success border-success/25",
    Rechazada: "bg-destructive/12 text-destructive border-destructive/25",
  };
  return (
    <span
      className={cn(
        "inline-flex items-center rounded-full border px-2.5 py-0.5 text-xs font-semibold",
        styles[estado],
      )}
    >
      {estado}
    </span>
  );
}

export function EstadoCorreoPill({ estado }: { estado: EstadoCorreo }) {
  const styles: Record<EstadoCorreo, string> = {
    Pendiente: "bg-primary/14 text-primary border-primary/25",
    Enviado: "bg-success/14 text-success border-success/25",
    Fallido: "bg-destructive/12 text-destructive border-destructive/25",
  };
  return (
    <span
      className={cn(
        "inline-flex items-center rounded-full border px-2.5 py-0.5 text-xs font-semibold",
        styles[estado],
      )}
    >
      {estado}
    </span>
  );
}

export function RolPill({ rol }: { rol: RolUsuario }) {
  return (
    <span
      className={cn(
        "inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-semibold",
        rol === "Administrador"
          ? "bg-charcoal text-charcoal-foreground"
          : "bg-secondary text-foreground border border-border",
      )}
    >
      {etiquetaRol(rol)}
    </span>
  );
}
