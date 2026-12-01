import { useRef, useState, type FormEvent } from "react";
import { createFileRoute } from "@tanstack/react-router";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Download, FileText, Upload } from "lucide-react";
import { documentosQuery, profileQuery } from "@/lib/queries";
import { useUsuarios } from "@/hooks/use-usuarios";
import {
  deleteDocumentoLogico,
  descargarDocumento,
  subirDocumento,
  type DocumentoDto,
} from "@/functions/admin-docs-reportes.functions";
import { TAMANO_MAXIMO_DOCUMENTO_BYTES } from "@/lib/domain";
import { ConfirmAction } from "@/components/ConfirmAction";
import { EmptyPanel, ErrorPanel, LoadingList, PageHeader } from "@/components/QueryStates";
import { Button } from "@/components/ui/button";
import { leerError } from "@/lib/error-message";

export const Route = createFileRoute("/_authenticated/documentos")({
  head: () => ({
    meta: [
      { title: "Documentos — What Are We Eating" },
      { name: "description", content: "Sube, descarga y administra documentos (límite 10 MB)." },
      { property: "og:title", content: "Documentos — What Are We Eating" },
      { property: "og:description", content: "Gestor documental con almacenamiento privado." },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: DocumentosPage,
});

function formatBytes(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
}

function DocumentosPage() {
  const queryClient = useQueryClient();
  const { data: perfil } = useQuery(profileQuery());
  const { nombreDe } = useUsuarios(perfil?.rol === "Administrador");
  const { data, isLoading, error, refetch } = useQuery(documentosQuery());
  const inputRef = useRef<HTMLInputElement>(null);
  const [archivo, setArchivo] = useState<File | null>(null);
  const [subiendo, setSubiendo] = useState(false);
  const [aviso, setAviso] = useState("");
  const [errMsg, setErrMsg] = useState("");
  const [busyId, setBusyId] = useState<string | null>(null);

  async function handleUpload(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (!archivo) return;
    setAviso("");
    setErrMsg("");

    if (archivo.size === 0) {
      setErrMsg("El archivo está vacío.");
      return;
    }
    if (archivo.size > TAMANO_MAXIMO_DOCUMENTO_BYTES) {
      setErrMsg("El archivo supera el tamaño máximo permitido (10 MB).");
      return;
    }

    setSubiendo(true);
    try {
      const subido = await subirDocumento({ data: { archivo } });
      await queryClient.invalidateQueries({ queryKey: ["documentos"] });
      setAviso(`Documento «${subido.nombre}» subido correctamente.`);
      setArchivo(null);
      if (inputRef.current) inputRef.current.value = "";
    } catch (err) {
      setErrMsg(leerError(err));
    } finally {
      setSubiendo(false);
    }
  }

  async function handleDownload(doc: DocumentoDto) {
    setErrMsg("");
    setBusyId(doc.id);
    try {
      const blob = await descargarDocumento({ data: { id: doc.id } });
      const url = URL.createObjectURL(blob);
      const a = document.createElement("a");
      a.href = url;
      a.download = doc.nombre;
      a.click();
      URL.revokeObjectURL(url);
    } catch (err) {
      setErrMsg(leerError(err));
    } finally {
      setBusyId(null);
    }
  }

  async function handleDelete(doc: DocumentoDto) {
    setAviso("");
    setErrMsg("");
    setBusyId(doc.id);
    try {
      const res = await deleteDocumentoLogico({ data: { id: doc.id } });
      await queryClient.invalidateQueries({ queryKey: ["documentos"] });
      setAviso(res.mensaje);
    } catch (err) {
      setErrMsg(leerError(err));
    } finally {
      setBusyId(null);
    }
  }

  return (
    <>
      <PageHeader
        eyebrow="Archivos"
        title="Documentos"
        description={
          perfil?.rol === "Administrador"
            ? "Puedes subir tus archivos y gestionar todos los documentos activos (máx. 10 MB). El borrado es lógico."
            : "Sube, descarga y administra tus propios documentos (máx. 10 MB). El borrado es lógico."
        }
      />

      <form onSubmit={handleUpload} className="glass-surface mb-6 space-y-4 rounded-3xl p-5 sm:p-6">
        <div className="flex flex-col gap-3 sm:flex-row sm:items-center">
          <input
            ref={inputRef}
            type="file"
            aria-label="Seleccionar archivo"
            onChange={(e) => setArchivo(e.target.files?.[0] ?? null)}
            className="flex-1 cursor-pointer rounded-xl border border-input bg-card/90 px-3.5 py-2.5 text-sm file:mr-3 file:rounded-lg file:border-0 file:bg-secondary file:px-3 file:py-1 file:text-xs file:font-semibold"
          />
          <Button type="submit" size="lg" disabled={!archivo || subiendo}>
            <Upload className="size-4" aria-hidden="true" />
            {subiendo ? "Subiendo…" : "Subir documento"}
          </Button>
        </div>
      </form>

      {aviso && (
        <p
          role="status"
          className="mb-5 rounded-2xl border border-success/30 bg-success/10 px-4 py-3 text-sm text-success"
        >
          {aviso}
        </p>
      )}
      {errMsg && (
        <p
          role="alert"
          className="mb-5 rounded-2xl border border-destructive/30 bg-destructive/10 px-4 py-3 text-sm text-destructive"
        >
          {errMsg}
        </p>
      )}

      {isLoading ? (
        <LoadingList rows={4} />
      ) : error ? (
        <ErrorPanel message={leerError(error)} onRetry={() => void refetch()} />
      ) : (data ?? []).length === 0 ? (
        <EmptyPanel
          title="No hay documentos disponibles"
          description="Sube un archivo arriba para registrarlo en el gestor documental."
        />
      ) : (
        <ul className="space-y-3">
          {(data ?? []).map((doc) => {
            const busy = busyId === doc.id;
            return (
              <li
                key={doc.id}
                className="editorial-card flex flex-col gap-4 rounded-2xl p-5 sm:flex-row sm:items-center sm:justify-between"
              >
                <div className="flex min-w-0 items-start gap-3">
                  <span className="flex size-10 shrink-0 items-center justify-center rounded-xl bg-secondary text-foreground">
                    <FileText className="size-4" aria-hidden="true" />
                  </span>
                  <div className="min-w-0">
                    <p className="truncate font-semibold text-foreground">{doc.nombre}</p>
                    <p className="mt-0.5 text-xs text-muted-foreground">
                      {formatBytes(doc.tamanoBytes)} · {doc.tipo} ·{" "}
                      {new Date(doc.fechaSubida).toLocaleString("es-DO")}
                    </p>
                    {perfil?.rol === "Administrador" && (
                      <p className="mt-0.5 text-xs text-muted-foreground">
                        De: {nombreDe(doc.propietarioId) ?? "persona no identificada"}
                      </p>
                    )}
                  </div>
                </div>
                <div className="flex flex-wrap items-center gap-2">
                  <Button
                    type="button"
                    variant="glass"
                    size="sm"
                    disabled={busy}
                    onClick={() => void handleDownload(doc)}
                  >
                    <Download className="size-4" aria-hidden="true" />
                    Descargar
                  </Button>
                  <ConfirmAction
                    size="sm"
                    variant="destructive"
                    disabled={busy}
                    label="Eliminar"
                    confirmLabel="Sí, eliminar"
                    warning={`«${doc.nombre}» dejará de mostrarse (eliminación lógica auditada).`}
                    onConfirm={() => handleDelete(doc)}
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
