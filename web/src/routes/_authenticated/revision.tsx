import { useState, useId } from "react";
import { createFileRoute, Link } from "@tanstack/react-router";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { profileQuery, recetasEnRevisionQuery } from "@/lib/queries";
import { transitionReceta, type RecetaDto } from "@/functions/recetas.functions";
import { ConfirmAction } from "@/components/ConfirmAction";
import { EmptyPanel, ErrorPanel, LoadingList, PageHeader } from "@/components/QueryStates";
import { RecipeContentBlock } from "@/components/RecipeGrid";
import { Button } from "@/components/ui/button";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import { LONGITUD_MAXIMA_MOTIVO } from "@/lib/domain";
import { leerError } from "@/lib/error-message";

export const Route = createFileRoute("/_authenticated/revision")({
  head: () => ({
    meta: [
      { title: "Revisión de recetas — What Are We Eating" },
      { name: "description", content: "Publica o rechaza recetas enviadas a revisión." },
      { property: "og:title", content: "Revisión de recetas — What Are We Eating" },
      { property: "og:description", content: "Bandeja editorial para administradores." },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: RevisionPage,
});

function RevisionPage() {
  const queryClient = useQueryClient();
  const { data: perfil } = useQuery(profileQuery());
  const { data, isLoading, error, refetch } = useQuery({
    ...recetasEnRevisionQuery(),
    enabled: !perfil || perfil.rol === "Administrador",
  });
  const [aviso, setAviso] = useState("");
  const [accionError, setAccionError] = useState("");
  const [procesandoId, setProcesandoId] = useState<string | null>(null);

  if (perfil && perfil.rol !== "Administrador") {
    return (
      <EmptyPanel
        title="Solo disponible para Administradores"
        description="La revisión editorial de recetas está restringida al rol Administrador."
        action={
          <Button asChild>
            <Link to="/">Volver al inicio</Link>
          </Button>
        }
      />
    );
  }

  async function decidir(
    receta: RecetaDto,
    accion: "publicar" | "rechazar",
    confirmacion: string,
    motivo?: string,
  ) {
    setAviso("");
    setAccionError("");
    setProcesandoId(receta.id);
    try {
      await transitionReceta({
        data: motivo ? { recetaId: receta.id, accion, motivo } : { recetaId: receta.id, accion },
      });
      await queryClient.invalidateQueries({ queryKey: ["recetas"] });
      setAviso(confirmacion);
    } catch (err) {
      setAccionError(leerError(err));
      void refetch();
    } finally {
      setProcesandoId(null);
    }
  }

  return (
    <>
      <PageHeader
        eyebrow="Editorial"
        title="Recetas por revisar"
        description="Revisa el contenido completo antes de publicar o rechazar. El rechazo requiere un motivo escrito."
      />

      {aviso && (
        <p
          role="status"
          className="mb-5 rounded-2xl border border-success/30 bg-success/10 px-4 py-3 text-sm text-success"
        >
          {aviso}
        </p>
      )}
      {accionError && (
        <p
          role="alert"
          className="mb-5 rounded-2xl border border-destructive/30 bg-destructive/10 px-4 py-3 text-sm text-destructive"
        >
          {accionError}
        </p>
      )}

      {isLoading ? (
        <LoadingList rows={3} />
      ) : error || !data ? (
        <ErrorPanel message={leerError(error)} onRetry={() => void refetch()} />
      ) : data.recetas.length === 0 ? (
        <EmptyPanel
          title="No hay recetas esperando revisión"
          description="Cuando un autor envíe un borrador a revisión aparecerá aquí."
        />
      ) : (
        <ul className="space-y-6">
          {data.recetas.map((receta) => {
            const cat = data.categorias.find((c) => c.id === receta.categoriaId)?.nombre;
            const busy = procesandoId === receta.id;
            return (
              <li key={receta.id} className="editorial-card space-y-5 rounded-3xl p-6">
                <div>
                  {cat && (
                    <span className="text-xs font-semibold tracking-wider text-primary uppercase">
                      {cat}
                    </span>
                  )}
                  <h2 className="font-editorial mt-1 text-2xl font-semibold">{receta.nombre}</h2>
                  {receta.descripcion && (
                    <p className="mt-1 text-sm text-muted-foreground">{receta.descripcion}</p>
                  )}
                </div>

                <RecipeContentBlock receta={receta} />

                <div className="space-y-4 border-t border-border pt-5">
                  <ConfirmAction
                    label="Publicar receta"
                    confirmLabel="Sí, publicar"
                    disabled={busy}
                    warning="Todos los usuarios podrán ver esta receta. Después solo se puede archivar."
                    onConfirm={() =>
                      decidir(receta, "publicar", `«${receta.nombre}» quedó publicada.`)
                    }
                  />
                  <RechazoForm
                    disabled={busy}
                    onRechazar={(motivo) =>
                      void decidir(receta, "rechazar", `«${receta.nombre}» fue rechazada.`, motivo)
                    }
                  />
                </div>
              </li>
            );
          })}
        </ul>
      )}
    </>
  );
}

function RechazoForm({
  disabled,
  onRechazar,
}: {
  disabled: boolean;
  onRechazar: (motivo: string) => void;
}) {
  const [motivo, setMotivo] = useState("");
  const campo = useId();
  return (
    <div className="space-y-2.5 rounded-2xl border border-border bg-background/60 p-4">
      <Label htmlFor={campo}>Motivo del rechazo (máx. {LONGITUD_MAXIMA_MOTIVO} caracteres)</Label>
      <Textarea
        id={campo}
        rows={2}
        required
        maxLength={LONGITUD_MAXIMA_MOTIVO}
        placeholder="Explica qué debe corregir el autor antes de volver a enviarla…"
        value={motivo}
        onChange={(e) => setMotivo(e.target.value)}
        className="rounded-xl bg-card"
      />
      <div className="flex items-center justify-between">
        <span className="text-xs text-muted-foreground">
          {motivo.length}/{LONGITUD_MAXIMA_MOTIVO}
        </span>
        <ConfirmAction
          size="sm"
          variant="destructive"
          label="Rechazar receta"
          confirmLabel="Sí, rechazar"
          warning="El motivo se enviará a la persona autora y la decisión no se puede deshacer."
          disabled={disabled || !motivo.trim()}
          onConfirm={() => onRechazar(motivo.trim())}
        />
      </div>
    </div>
  );
}
