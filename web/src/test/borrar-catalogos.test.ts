import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { guardarToken } from "@/lib/api/client";
import { deleteCategoria, deleteIngrediente } from "@/functions/recetas.functions";

function responder(estado: number, cuerpo: string) {
  const falso = vi
    .fn()
    .mockResolvedValue(new Response(estado === 204 ? null : cuerpo, { status: estado }));
  vi.stubGlobal("fetch", falso);
  return falso;
}

describe("Borrar categorías e ingredientes del catálogo", () => {
  beforeEach(() => {
    window.sessionStorage.clear();
    guardarToken("token-de-prueba");
  });
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("borrar una categoría envía DELETE a su ruta y acepta el 204 sin cuerpo", async () => {
    // Preparar
    const falso = responder(204, "");

    // Actuar
    const resultado = await deleteCategoria({ data: { id: "cat 1" } });

    // Verificar
    const [url, opciones] = falso.mock.calls[0] as [string, RequestInit];
    expect(url).toBe("/api/categorias/cat%201");
    expect(opciones.method).toBe("DELETE");
    expect(resultado).toBeUndefined();
  });

  it("borrar un ingrediente envía DELETE a su ruta", async () => {
    // Preparar
    const falso = responder(204, "");

    // Actuar
    await deleteIngrediente({ data: { id: "ing" } });

    // Verificar
    const [url, opciones] = falso.mock.calls[0] as [string, RequestInit];
    expect(url).toBe("/api/ingredientes/ing");
    expect(opciones.method).toBe("DELETE");
  });

  it("un 409 llega como error con el mensaje de la API", async () => {
    // Preparar
    responder(
      409,
      JSON.stringify({
        mensaje: "No se puede borrar la categoría porque tiene recetas asociadas.",
      }),
    );

    // Actuar
    const intento = deleteCategoria({ data: { id: "cat" } });

    // Verificar
    await expect(intento).rejects.toThrow("tiene recetas asociadas");
  });
});
