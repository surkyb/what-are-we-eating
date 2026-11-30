import { afterEach, describe, expect, it, vi } from "vitest";
import { direccionEnLaApi, reenviarALaApi } from "@/lib/proxy-api";

const API = "http://localhost:5228";

describe("Proxy de producción", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    vi.restoreAllMocks();
  });

  it("quita el prefijo /api y conserva la consulta", () => {
    // Preparar
    const url = "http://front.test/api/recetas/sugeridas?ciudad=Santo%20Domingo";

    // Actuar
    const destino = direccionEnLaApi(url, `${API}/`);

    // Verificar
    expect(destino).toBe(`${API}/recetas/sugeridas?ciudad=Santo%20Domingo`);
  });

  it.each(["/", "/recetas", "/apiario"])("no reenvía la pantalla %s", (ruta) => {
    // Preparar
    const url = `http://front.test${ruta}`;

    // Actuar
    const destino = direccionEnLaApi(url, API);

    // Verificar
    expect(destino).toBeNull();
  });

  it("no permite cambiar de servidor con una doble barra", () => {
    // Preparar
    const url = "http://front.test/api//example.com/robo";

    // Actuar
    const destino = direccionEnLaApi(url, API);

    // Verificar
    expect(new URL(destino as string).host).toBe("localhost:5228");
  });

  it("responde 502 con un mensaje cuando la API está apagada", async () => {
    // Preparar
    vi.stubGlobal("fetch", vi.fn().mockRejectedValue(new TypeError("fetch failed")));
    vi.spyOn(console, "error").mockImplementation(() => undefined);

    // Actuar
    const respuesta = await reenviarALaApi(new Request("http://front.test/api/x"), `${API}/x`);

    // Verificar
    expect(respuesta.status).toBe(502);
    expect(await respuesta.json()).toEqual({ mensaje: "No se pudo conectar con la API." });
  });
});
