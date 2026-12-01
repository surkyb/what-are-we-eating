import { useState } from "react";
import { createFileRoute, Link } from "@tanstack/react-router";
import { useQuery } from "@tanstack/react-query";
import { profileQuery } from "@/lib/queries";
import { listCorreosCola } from "@/functions/admin-docs-reportes.functions";
import type { EstadoCorreo } from "@/lib/domain";
import { EmptyPanel, ErrorPanel, LoadingList, PageHeader } from "@/components/QueryStates";
import { EstadoCorreoPill } from "@/components/StatusPill";
import { Button } from "@/components/ui/button";
import { leerError } from "@/lib/error-message";

export const Route = createFileRoute("/_authenticated/correos")({
  head: () => ({
    meta: [
      { title: "Cola de correos — What Are We Eating" },
      { name: "description", content: "Seguimiento de solo lectura de correos en cola." },
      { property: "og:title", content: "Cola de correos — What Are We Eating" },
      { property: "og:description", content: "Estado de correos pendientes, enviados y fallidos." },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: CorreosPage,
});

const ESTADOS: ("" | EstadoCorreo)[] = ["", "Pendiente", "Enviado", "Fallido"];

function CorreosPage() {
  const [estado, setEstado] = useState<"" | EstadoCorreo>("");
  const { data: perfil } = useQuery(profileQuery());
  const { data, isLoading, error, refetch } = useQuery({
    queryKey: ["admin", "correos", { estado }],
    queryFn: () => listCorreosCola({ data: estado ? { estado } : {} }),
    enabled: !perfil || perfil.rol === "Administrador",
  });

  if (perfil && perfil.rol !== "Administrador") {
    return (
      <EmptyPanel
        title="Solo disponible para Administradores"
        description="La consulta de la cola de correos está restringida al rol Administrador."
        action={
          <Button asChild>
            <Link to="/">Volver al inicio</Link>
          </Button>
        }
      />
    );
  }

  return (
    <>
      <PageHeader
        eyebrow="Notificaciones"
        title="Cola de correos"
        description="Vista de solo lectura del estado de envío. Los correos esperan como Pendiente hasta que se ejecuta el procesador de correos; Enviado no confirma que llegaran al buzón. Por seguridad, el cuerpo nunca se expone."
      />

      <div className="glass-surface mb-6 flex flex-wrap gap-2 rounded-2xl p-3">
        {ESTADOS.map((e) => (
          <Button
            key={e || "todos"}
            type="button"
            size="sm"
            variant={estado === e ? "default" : "glass"}
            onClick={() => setEstado(e)}
          >
            {e || "Todos"}
          </Button>
        ))}
      </div>

      {isLoading ? (
        <LoadingList rows={4} />
      ) : error ? (
        <ErrorPanel message={leerError(error)} onRetry={() => void refetch()} />
      ) : (data ?? []).length === 0 ? (
        <EmptyPanel
          title="Sin correos registrados"
          description="No hay correos en cola que coincidan con el filtro seleccionado."
        />
      ) : (
        <ul className="space-y-3">
          {(data ?? []).map((c) => (
            <li key={c.id} className="editorial-card space-y-2 rounded-2xl p-5">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <p className="font-semibold text-foreground">{c.asunto}</p>
                <EstadoCorreoPill estado={c.estado} />
              </div>
              <p className="text-sm text-muted-foreground">Destinatario: {c.destinatario}</p>
              <p className="text-xs text-muted-foreground">
                Intentos: {c.intentos} · Creado: {new Date(c.fechaCreacion).toLocaleString("es-DO")}
                {c.fechaEnvio
                  ? ` · Enviado: ${new Date(c.fechaEnvio).toLocaleString("es-DO")}`
                  : ""}
              </p>
              {c.ultimoError && (
                <p className="rounded-xl border border-destructive/25 bg-destructive/10 px-3 py-2 text-xs text-destructive">
                  Último error: {c.ultimoError}
                </p>
              )}
            </li>
          ))}
        </ul>
      )}
    </>
  );
}
