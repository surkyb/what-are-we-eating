import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { guardarToken } from "@/lib/api/client";
import { deleteReceta, removeDespensaItem, updateReceta } from "@/functions/recetas.functions";

function responder(estado: number, cuerpo: string) {
  const falso = vi
    .fn()
    .mockResolvedValue(new Response(estado === 204 ? null : cuerpo, { status: estado }));
  vi.stubGlobal("fetch", falso);
  return falso;
}

describe("Editar y borrar recetas y quitar de la despensa", () => {
  beforeEach(() => {
    window.sessionStorage.clear();
    guardarToken("token-de-prueba");
  });
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("editar una receta envía PUT a su ruta con el contenido y sin el id en el cuerpo", async () => {
    // Preparar
    const falso = responder(200, JSON.stringify({ id: "abc", nombre: "Pan" }));

    // Actuar
    await updateReceta({
      data: {
        recetaId: "abc",
        nombre: "Pan",
        descripcion: null,
        instrucciones: "Hornear.",
        categoriaId: "cat",
        ingredientes: [{ ingredienteId: "ing", cantidad: 2, unidad: "g" }],
      },
    });

    // Verificar
    const [url, opciones] = falso.mock.calls[0] as [string, RequestInit];
    expect(url).toBe("/api/recetas/abc");
    expect(opciones.method).toBe("PUT");
    expect(JSON.parse(opciones.body as string)).toEqual({
      nombre: "Pan",
      descripcion: null,
      instrucciones: "Hornear.",
      categoriaId: "cat",
      ingredientes: [{ ingredienteId: "ing", cantidad: 2, unidad: "g" }],
    });
  });

  it("borrar una receta envía DELETE y acepta la respuesta 204 sin cuerpo", async () => {
    // Preparar
    const falso = responder(204, "");

    // Actuar
    const resultado = await deleteReceta({ data: { recetaId: "abc" } });

    // Verificar
    const [url, opciones] = falso.mock.calls[0] as [string, RequestInit];
    expect(url).toBe("/api/recetas/abc");
    expect(opciones.method).toBe("DELETE");
    expect(resultado).toBeUndefined();
  });

  it("quitar de la despensa envía DELETE a la ruta del ingrediente", async () => {
    // Preparar
    const falso = responder(204, "");

    // Actuar
    await removeDespensaItem({ data: { ingredienteId: "ing 1" } });

    // Verificar
    const [url, opciones] = falso.mock.calls[0] as [string, RequestInit];
    expect(url).toBe("/api/despensa/ingredientes/ing%201");
    expect(opciones.method).toBe("DELETE");
  });

  it("borrar una receta rechazada por la API muestra el mensaje de la API", async () => {
    // Preparar
    responder(409, JSON.stringify({ mensaje: "La receta ya fue rechazada una vez." }));

    // Actuar
    const error = await deleteReceta({ data: { recetaId: "abc" } }).catch((e: unknown) => e);

    // Verificar
    expect((error as Error).message).toBe("La receta ya fue rechazada una vez.");
  });
});
