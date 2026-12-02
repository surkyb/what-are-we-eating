import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import ViktorAssistant, {
  LONGITUD_MAXIMA_MENSAJE,
  type ViktorAction,
} from "@/components/viktor/ViktorAssistant";
import { guardarToken } from "@/lib/api/client";
import {
  aplicarAccionAsistente,
  consultarAsistente,
  interpretarAccion,
  type AccionPropuestaDto,
} from "@/functions/asistente.functions";

const ID = "3f2a1b4c-5d6e-4f70-8a91-b2c3d4e5f607";
const despensa: AccionPropuestaDto = {
  tipo: "GuardarEnDespensa",
  descripcion: "Dejar en tu despensa 200 g de Arroz.",
  metodo: "PUT",
  ruta: `/despensa/ingredientes/${ID}`,
  cuerpo: { cantidad: 200, unidad: "g" },
};
const enviar: AccionPropuestaDto = {
  tipo: "EnviarRecetaARevision",
  descripcion: "Enviar a revisión tu receta «Sopa».",
  metodo: "POST",
  ruta: `/recetas/${ID}/enviar-a-revision`,
};

function responder(estado: number, cuerpo: unknown) {
  const falso = vi.fn().mockResolvedValue(new Response(JSON.stringify(cuerpo), { status: estado }));
  vi.stubGlobal("fetch", falso);
  return falso;
}

describe("Acciones propuestas por el asistente", () => {
  it("acepta guardar en la despensa con su cantidad y unidad", () => {
    // Preparar / Actuar
    const r = interpretarAccion(despensa);

    // Verificar
    expect(r).toEqual({ tipo: "despensa", ingredienteId: ID, cantidad: 200, unidad: "g" });
  });

  it("acepta enviar una receta a revisión sin cuerpo", () => {
    // Preparar / Actuar
    const r = interpretarAccion(enviar);

    // Verificar
    expect(r).toEqual({ tipo: "enviar", recetaId: ID });
  });

  it.each([
    ["otro método sobre la despensa", { ...despensa, metodo: "DELETE" }],
    ["una ruta que no es de la despensa", { ...despensa, ruta: `/recetas/${ID}` }],
    ["un id que no es Guid", { ...despensa, ruta: "/despensa/ingredientes/1" }],
    ["una ruta con tramo extra", { ...despensa, ruta: `/despensa/ingredientes/${ID}/x` }],
    [
      "una dirección externa",
      { ...despensa, ruta: `https://otro.example/despensa/ingredientes/${ID}` },
    ],
    ["cantidad cero", { ...despensa, cuerpo: { cantidad: 0, unidad: "g" } }],
    ["cantidad negativa", { ...despensa, cuerpo: { cantidad: -5, unidad: "g" } }],
    ["cantidad en texto", { ...despensa, cuerpo: { cantidad: "200", unidad: "g" } }],
    ["unidad vacía", { ...despensa, cuerpo: { cantidad: 1, unidad: "  " } }],
    ["sin cuerpo", { ...despensa, cuerpo: null }],
    ["enviar con cuerpo", { ...enviar, cuerpo: { x: 1 } }],
    ["publicar en lugar de enviar", { ...enviar, ruta: `/recetas/${ID}/publicar` }],
    ["borrar la receta", { ...enviar, metodo: "DELETE", ruta: `/recetas/${ID}` }],
  ])("rechaza %s", (_nombre, accion) => {
    // Preparar / Actuar
    const r = interpretarAccion(accion as AccionPropuestaDto);

    // Verificar
    expect(r).toBeNull();
  });
});

describe("Llamadas del asistente a la API", () => {
  beforeEach(() => {
    window.sessionStorage.clear();
    guardarToken("token-de-prueba");
  });
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("consultar envía POST a /asistente/consultar con el mensaje", async () => {
    // Preparar
    const falso = responder(200, { respuesta: "Hola", accionesPropuestas: [despensa] });

    // Actuar
    const r = await consultarAsistente({ data: { mensaje: "¿qué cocino?" } });

    // Verificar
    const [url, opciones] = falso.mock.calls[0] as [string, RequestInit];
    expect(url).toBe("/api/asistente/consultar");
    expect(opciones.method).toBe("POST");
    expect(JSON.parse(opciones.body as string)).toEqual({ mensaje: "¿qué cocino?" });
    expect(r.respuesta).toBe("Hola");
    expect(r.accionesPropuestas).toHaveLength(1);
  });

  it("consultar deja la lista de acciones vacía si la API no la trae", async () => {
    // Preparar
    responder(200, { respuesta: "Hola" });

    // Actuar
    const r = await consultarAsistente({ data: { mensaje: "hola" } });

    // Verificar
    expect(r.accionesPropuestas).toEqual([]);
  });

  it("consultar conserva el mensaje en español de un 429", async () => {
    // Preparar
    responder(429, { mensaje: "Hiciste demasiadas consultas; espera un momento." });

    // Actuar / Verificar
    await expect(consultarAsistente({ data: { mensaje: "hola" } })).rejects.toThrow(
      "Hiciste demasiadas consultas; espera un momento.",
    );
  });

  it("aplicar guardar en la despensa envía PUT con solo cantidad y unidad", async () => {
    // Preparar
    const falso = responder(200, {
      ingredienteId: ID,
      nombre: "Arroz",
      cantidadDisponible: 200,
      unidad: "g",
    });

    // Actuar
    const mensaje = await aplicarAccionAsistente({
      data: { ...despensa, cuerpo: { cantidad: 200, unidad: "g", extra: "no debe viajar" } },
    });

    // Verificar
    const [url, opciones] = falso.mock.calls[0] as [string, RequestInit];
    expect(url).toBe(`/api/despensa/ingredientes/${ID}`);
    expect(opciones.method).toBe("PUT");
    expect(JSON.parse(opciones.body as string)).toEqual({ cantidad: 200, unidad: "g" });
    expect(mensaje).toMatch(/despensa/i);
  });

  it("aplicar enviar a revisión envía POST a su ruta", async () => {
    // Preparar
    const falso = responder(200, { id: ID });

    // Actuar
    await aplicarAccionAsistente({ data: enviar });

    // Verificar
    const [url, opciones] = falso.mock.calls[0] as [string, RequestInit];
    expect(url).toBe(`/api/recetas/${ID}/enviar-a-revision`);
    expect(opciones.method).toBe("POST");
  });

  it("aplicar una propuesta fuera de las dos formas no llama a la API", async () => {
    // Preparar
    const falso = responder(200, {});

    // Actuar
    const intento = aplicarAccionAsistente({
      data: { ...enviar, metodo: "DELETE", ruta: `/recetas/${ID}` },
    });

    // Verificar
    await expect(intento).rejects.toThrow(/no se puede aplicar/i);
    expect(falso).not.toHaveBeenCalled();
  });
});

describe("Interfaz de Viktor", () => {
  beforeEach(() => {
    Element.prototype.scrollTo = () => {};
  });
  afterEach(cleanup);

  const abrir = () => screen.getByRole("button", { name: "Abrir Viktor" });
  const escribir = (texto: string) => {
    fireEvent.change(screen.getByLabelText("Mensaje para Viktor"), { target: { value: texto } });
    fireEvent.click(screen.getByRole("button", { name: "Enviar mensaje" }));
  };

  it("sin conexión lo indica y no inventa una respuesta", () => {
    // Preparar
    render(<ViktorAssistant initiallyOpen />);

    // Actuar
    escribir("hola");

    // Verificar
    expect(screen.getByText("Sin conexión")).toBeInTheDocument();
    expect(screen.getByRole("alert")).toHaveTextContent("Viktor aún no está conectado.");
    expect(screen.queryByText(/pensando/)).not.toBeInTheDocument();
  });

  it("muestra la respuesta del asistente", async () => {
    // Preparar
    const onSend = vi.fn().mockResolvedValue({ texto: "Prueba el arroz con huevo." });
    render(<ViktorAssistant onSend={onSend} />);
    fireEvent.click(abrir());

    // Actuar
    escribir("¿qué cocino?");

    // Verificar
    expect(await screen.findByText("Prueba el arroz con huevo.")).toBeInTheDocument();
    expect(onSend).toHaveBeenCalledWith("¿qué cocino?", expect.any(Array));
  });

  it("muestra el mensaje de la API cuando la consulta falla y devuelve el texto al campo", async () => {
    // Preparar
    const onSend = vi
      .fn()
      .mockRejectedValue(new Error("El asistente no está disponible por ahora."));
    render(<ViktorAssistant onSend={onSend} initiallyOpen />);

    // Actuar
    escribir("hola");

    // Verificar
    expect(await screen.findByRole("alert")).toHaveTextContent(
      "El asistente no está disponible por ahora.",
    );
    expect(screen.getByLabelText("Mensaje para Viktor")).toHaveValue("hola");
  });

  it("una respuesta vacía muestra el aviso genérico", async () => {
    // Preparar
    const onSend = vi.fn().mockResolvedValue({ texto: "   " });
    render(<ViktorAssistant onSend={onSend} initiallyOpen />);

    // Actuar
    escribir("hola");

    // Verificar
    expect(await screen.findByRole("alert")).toHaveTextContent("No se pudo enviar el mensaje.");
  });

  it("muestra las acciones propuestas y las aplica solo al pulsar Aplicar", async () => {
    // Preparar
    const accion: ViktorAction = { ...despensa };
    const onSend = vi.fn().mockResolvedValue({ texto: "Puedo dejarlo así.", acciones: [accion] });
    const onApply = vi.fn().mockResolvedValue("Listo: tu despensa quedó actualizada.");
    render(<ViktorAssistant onSend={onSend} onApply={onApply} initiallyOpen />);
    escribir("anota 200 g de arroz");
    await screen.findByText(despensa.descripcion);
    expect(onApply).not.toHaveBeenCalled();

    // Actuar
    fireEvent.click(screen.getByRole("button", { name: "Aplicar" }));

    // Verificar
    await waitFor(() => expect(screen.getByRole("button", { name: "Aplicado" })).toBeDisabled());
    expect(onApply).toHaveBeenCalledTimes(1);
    expect(onApply).toHaveBeenCalledWith(accion);
    expect(screen.getByText("Listo: tu despensa quedó actualizada.")).toBeInTheDocument();
  });

  it("si aplicar falla muestra el error y permite reintentar", async () => {
    // Preparar
    const onSend = vi.fn().mockResolvedValue({ texto: "Listo.", acciones: [enviar] });
    const onApply = vi.fn().mockRejectedValue(new Error("La receta no tiene ingredientes."));
    render(<ViktorAssistant onSend={onSend} onApply={onApply} initiallyOpen />);
    escribir("envíala");
    await screen.findByText(enviar.descripcion);

    // Actuar
    fireEvent.click(screen.getByRole("button", { name: "Aplicar" }));

    // Verificar
    expect(await screen.findByText("La receta no tiene ingredientes.")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Reintentar" })).toBeEnabled();
  });

  it("sin onApply no muestra botones de acciones", async () => {
    // Preparar
    const onSend = vi.fn().mockResolvedValue({ texto: "Mira esto.", acciones: [despensa] });
    render(<ViktorAssistant onSend={onSend} initiallyOpen />);

    // Actuar
    escribir("hola");
    await screen.findByText("Mira esto.");

    // Verificar
    expect(screen.queryByRole("button", { name: "Aplicar" })).not.toBeInTheDocument();
  });

  it("el campo de mensaje admite lo mismo que la API (500 caracteres)", () => {
    // Preparar
    render(<ViktorAssistant initiallyOpen />);

    // Actuar
    const campo = screen.getByLabelText("Mensaje para Viktor");

    // Verificar
    expect(campo).toHaveAttribute("maxlength", String(LONGITUD_MAXIMA_MENSAJE));
  });

  it("Escape cierra el panel", () => {
    // Preparar
    render(<ViktorAssistant initiallyOpen />);

    // Actuar
    fireEvent.keyDown(screen.getByRole("dialog"), { key: "Escape" });

    // Verificar
    expect(screen.queryByRole("dialog")).not.toBeInTheDocument();
  });
});
