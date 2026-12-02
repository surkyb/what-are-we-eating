import {
  useEffect,
  useId,
  useRef,
  useState,
  type ButtonHTMLAttributes,
  type FormEvent,
} from "react";
import "./viktor.css";

/** Cambio que el asistente propone. Solo se aplica si la persona pulsa «Aplicar». */
export type ViktorAction = {
  tipo: string;
  descripcion: string;
  metodo: string;
  ruta: string;
  cuerpo?: Record<string, unknown> | null | undefined;
};
export type ViktorMessage = {
  id: string;
  role: "assistant" | "user";
  content: string;
  actions?: readonly ViktorAction[] | undefined;
};
export type ViktorReply = { texto: string; acciones?: readonly ViktorAction[] | undefined };
export type ViktorAssistantProps = {
  /** Lo aporta quien monta el componente; aquí no hay red ni servicio de IA. Si lanza un Error, se muestra su mensaje. */
  onSend?: (text: string, history: readonly ViktorMessage[]) => Promise<ViktorReply>;
  /** Aplica una acción propuesta y devuelve el mensaje de confirmación. Sin esta función no se muestran las acciones. */
  onApply?: (action: ViktorAction) => Promise<string>;
  initiallyOpen?: boolean;
};

type EstadoAccion = { estado: "aplicando" | "hecha" | "error"; mensaje?: string };

/** Igual que `LimitesAsistente.LongitudMaximaMensaje` de la API: más de eso responde 400. */
export const LONGITUD_MAXIMA_MENSAJE = 500;
const MENSAJE_GENERICO = "No se pudo enviar el mensaje. Inténtalo de nuevo.";
class RespuestaVacia extends Error {}

function Button(props: ButtonHTMLAttributes<HTMLButtonElement>) {
  return <button type="button" {...props} />;
}
function Icon({ name }: { name: "close" | "send" | "chat" | "reset" }) {
  return (
    <svg
      width="20"
      height="20"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.7"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      {name === "close" && <path d="m6 6 12 12M6 18 18 6" />}
      {name === "send" && <path d="M12 19V5m-6 6 6-6 6 6" />}
      {name === "chat" && (
        <path d="M21 11.5a8.5 8.5 0 0 1-8.5 8.5H4l-2 2V11.5a9.5 9.5 0 0 1 19 0Z" />
      )}
      {name === "reset" && <path d="M3 10a9 9 0 1 1 1 7M3 4v6h6" />}
    </svg>
  );
}
function Avatar({ small = false }: { small?: boolean }) {
  return (
    <span className={`viktor-avatar${small ? " viktor-avatar-small" : ""}`} aria-hidden="true">
      <svg viewBox="0 0 48 48" fill="none">
        <path
          d="M14 21a6 6 0 0 1 1-12 9 9 0 0 1 18 0 6 6 0 0 1 1 12v9H14V21Z"
          stroke="currentColor"
          strokeWidth="2"
        />
        <path
          d="M14 25h20M19 34l5 7 5-7"
          stroke="currentColor"
          strokeWidth="2.5"
          strokeLinecap="round"
          strokeLinejoin="round"
        />
      </svg>
    </span>
  );
}
const greeting: ViktorMessage = {
  id: "welcome",
  role: "assistant",
  content: "Hola, soy Viktor. ¿Qué te apetece cocinar hoy?",
};
const suggestions = ["Ideas para hoy", "Mi despensa", "Recetas fáciles"];

/** Los mensajes viven solo en memoria y desaparecen al desmontar el componente. */
export default function ViktorAssistant({
  onSend,
  onApply,
  initiallyOpen = false,
}: ViktorAssistantProps) {
  const [open, setOpen] = useState(initiallyOpen);
  const [messages, setMessages] = useState<ViktorMessage[]>([greeting]);
  const [input, setInput] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [acciones, setAcciones] = useState<Record<string, EstadoAccion>>({});
  const panelId = useId();
  const headingId = useId();
  const inputRef = useRef<HTMLTextAreaElement>(null);
  const feedRef = useRef<HTMLDivElement>(null);
  const launcherRef = useRef<HTMLButtonElement>(null);
  const sequence = useRef(0);
  const pending = useRef(false);
  const mounted = useRef(true);
  useEffect(() => {
    mounted.current = true;
    return () => {
      mounted.current = false;
    };
  }, []);
  useEffect(() => {
    if (open) inputRef.current?.focus();
  }, [open]);
  useEffect(() => {
    feedRef.current?.scrollTo({ top: feedRef.current.scrollHeight, behavior: "auto" });
  }, [messages, busy, error, acciones]);
  function close() {
    setOpen(false);
    requestAnimationFrame(() => launcherRef.current?.focus());
  }
  async function send(text: string) {
    const value = text.trim();
    if (!value || pending.current) return;
    if (!onSend) {
      setError("Viktor aún no está conectado.");
      return;
    }
    const next: ViktorMessage[] = [
      ...messages,
      { id: `user-${++sequence.current}`, role: "user", content: value },
    ];
    pending.current = true;
    setMessages(next);
    setInput("");
    setError("");
    setBusy(true);
    try {
      const reply = await onSend(value, next);
      if (!reply.texto.trim()) throw new RespuestaVacia();
      if (mounted.current) {
        setMessages([
          ...next,
          {
            id: `assistant-${++sequence.current}`,
            role: "assistant",
            content: reply.texto,
            actions: reply.acciones,
          },
        ]);
      }
    } catch (e) {
      if (mounted.current) {
        setMessages(messages);
        setInput(value);
        // El mensaje de la API (límite de consultas, servicio no disponible…) es el que sirve a la persona.
        setError(
          e instanceof Error && !(e instanceof RespuestaVacia) && e.message
            ? e.message
            : MENSAJE_GENERICO,
        );
      }
    } finally {
      pending.current = false;
      if (mounted.current) {
        setBusy(false);
        inputRef.current?.focus();
      }
    }
  }
  async function aplicar(clave: string, accion: ViktorAction) {
    if (!onApply || acciones[clave]?.estado === "aplicando" || acciones[clave]?.estado === "hecha")
      return;
    setAcciones((previas) => ({ ...previas, [clave]: { estado: "aplicando" } }));
    try {
      const mensaje = await onApply(accion);
      if (mounted.current)
        setAcciones((previas) => ({ ...previas, [clave]: { estado: "hecha", mensaje } }));
    } catch (e) {
      if (mounted.current) {
        setAcciones((previas) => ({
          ...previas,
          [clave]: {
            estado: "error",
            mensaje: e instanceof Error && e.message ? e.message : "No se pudo aplicar el cambio.",
          },
        }));
      }
    }
  }
  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    void send(input);
  }
  return (
    <div className="viktor-root">
      {open && (
        <section
          id={panelId}
          className="viktor-panel"
          role="dialog"
          aria-labelledby={headingId}
          aria-modal="false"
          onKeyDown={(event) => {
            if (event.key === "Escape") close();
          }}
        >
          <header className="viktor-header">
            <Avatar small />
            <div className="viktor-identity">
              <h2 id={headingId}>Viktor</h2>
              <span>
                <i className={onSend ? "viktor-connected" : ""} />
                {onSend ? "Tu asistente de cocina" : "Sin conexión"}
              </span>
            </div>
            <Button
              className="viktor-icon-button"
              title="Nueva conversación"
              aria-label="Nueva conversación"
              disabled={busy}
              onClick={() => {
                setMessages([greeting]);
                setInput("");
                setError("");
                setAcciones({});
              }}
            >
              <Icon name="reset" />
            </Button>
            <Button
              className="viktor-icon-button"
              title="Cerrar asistente"
              aria-label="Cerrar asistente"
              onClick={close}
            >
              <Icon name="close" />
            </Button>
          </header>
          <div className="viktor-feed" ref={feedRef}>
            <div className="viktor-welcome">
              <Avatar />
              <span className="viktor-eyebrow">UN POCO DE INSPIRACIÓN</span>
              <h3>
                Algo rico
                <br />
                empieza aquí.
              </h3>
            </div>
            <div
              className="viktor-messages"
              role="log"
              aria-live="polite"
              aria-relevant="additions text"
            >
              {messages.map((message) => (
                <div key={message.id} className={`viktor-message viktor-message-${message.role}`}>
                  <span className="viktor-message-author">
                    {message.role === "assistant" ? "Viktor" : "Tú"}
                  </span>
                  <p>{message.content}</p>
                  {onApply && message.actions && message.actions.length > 0 && (
                    <ul className="viktor-actions" aria-label="Cambios propuestos">
                      {message.actions.map((accion, i) => {
                        const clave = `${message.id}:${i}`;
                        const estado = acciones[clave];
                        return (
                          <li key={clave} className="viktor-action">
                            <p>{accion.descripcion}</p>
                            <div className="viktor-action-row">
                              <Button
                                className="viktor-action-button"
                                disabled={
                                  estado?.estado === "aplicando" || estado?.estado === "hecha"
                                }
                                onClick={() => void aplicar(clave, accion)}
                              >
                                {estado?.estado === "aplicando"
                                  ? "Aplicando…"
                                  : estado?.estado === "hecha"
                                    ? "Aplicado"
                                    : estado?.estado === "error"
                                      ? "Reintentar"
                                      : "Aplicar"}
                              </Button>
                              {estado?.mensaje && (
                                <span
                                  className="viktor-action-status"
                                  data-estado={estado.estado}
                                  role={estado.estado === "error" ? "alert" : "status"}
                                >
                                  {estado.mensaje}
                                </span>
                              )}
                            </div>
                          </li>
                        );
                      })}
                    </ul>
                  )}
                </div>
              ))}
              {busy && (
                <div className="viktor-typing" role="status">
                  Viktor está pensando<span>•••</span>
                </div>
              )}
            </div>
            {messages.length === 1 && (
              <div className="viktor-suggestions">
                {suggestions.map((text) => (
                  <Button
                    key={text}
                    onClick={() => {
                      setInput(text);
                      setError("");
                      inputRef.current?.focus();
                    }}
                  >
                    {text}
                    <span aria-hidden="true">↗</span>
                  </Button>
                ))}
              </div>
            )}
            {error && (
              <p className="viktor-error" role="alert">
                {error}
              </p>
            )}
          </div>
          <form className="viktor-composer" onSubmit={submit}>
            <label className="viktor-sr-only" htmlFor={`${panelId}-input`}>
              Mensaje para Viktor
            </label>
            <textarea
              ref={inputRef}
              id={`${panelId}-input`}
              rows={1}
              maxLength={LONGITUD_MAXIMA_MENSAJE}
              value={input}
              disabled={busy}
              placeholder="Pregúntale a Viktor…"
              onChange={(event) => {
                setInput(event.target.value);
                setError("");
              }}
              onKeyDown={(event) => {
                if (event.key === "Enter" && !event.shiftKey && !event.nativeEvent.isComposing) {
                  event.preventDefault();
                  void send(input);
                }
              }}
            />
            <Button
              type="submit"
              className="viktor-send"
              title="Enviar mensaje"
              aria-label="Enviar mensaje"
              disabled={busy || !input.trim()}
            >
              <Icon name="send" />
            </Button>
          </form>
          <footer className="viktor-footer">
            WHAT ARE WE EATING <span aria-hidden="true">·</span> VIKTOR
          </footer>
        </section>
      )}
      <button
        ref={launcherRef}
        type="button"
        className="viktor-launcher"
        aria-label={open ? "Cerrar Viktor" : "Abrir Viktor"}
        aria-expanded={open}
        aria-controls={open ? panelId : undefined}
        onClick={() => (open ? close() : setOpen(true))}
      >
        <Icon name={open ? "close" : "chat"} />
        {!open && <span>Viktor</span>}
      </button>
    </div>
  );
}
