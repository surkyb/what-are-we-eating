import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { ApiError, avisoDeSesion, guardarToken, obtenerToken, pedir } from "@/lib/api/client";

function responder(estado: number, cuerpo: string) {
  const falso = vi.fn().mockResolvedValue(new Response(cuerpo, { status: estado }));
  vi.stubGlobal("fetch", falso);
  return falso;
}

describe("Cliente de la API", () => {
  beforeEach(() => {
    window.sessionStorage.clear();
    guardarToken("token-de-prueba");
  });
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("envía el token de la sesión y llama por el prefijo /api", async () => {
    // Preparar
    const falso = responder(200, "{}");

    // Actuar
    await pedir("/auth/me");

    // Verificar
    const [url, opciones] = falso.mock.calls[0] as [string, RequestInit];
    expect(url).toBe("/api/auth/me");
    expect(new Headers(opciones.headers).get("Authorization")).toBe("Bearer token-de-prueba");
  });

  it("borra la sesión y deja un aviso cuando la API rechaza el token", async () => {
    // Preparar
    responder(401, "");

    // Actuar
    await pedir("/recetas").catch(() => undefined);

    // Verificar
    expect(obtenerToken()).toBeNull();
    expect(avisoDeSesion()).toContain("Tu sesión ya no es válida");
  });

  it("no avisa de una sesión rechazada si ocurre al cerrar sesión", async () => {
    // Preparar
    responder(401, "");

    // Actuar
    await pedir("/auth/logout", { metodo: "POST" }).catch(() => undefined);

    // Verificar
    expect(avisoDeSesion()).toBeUndefined();
  });

  it("muestra el mensaje que envía la API al rechazar", async () => {
    // Preparar
    responder(409, JSON.stringify({ mensaje: "La solicitud ya fue resuelta." }));

    // Actuar
    const error = await pedir("/permisos").catch((e: unknown) => e);

    // Verificar
    expect(error).toMatchObject({ status: 409, message: "La solicitud ya fue resuelta." });
  });

  it("explica en español una respuesta correcta que no es JSON", async () => {
    // Preparar
    responder(200, "<!doctype html><html></html>");

    // Actuar
    const error = await pedir("/auth/me").catch((e: unknown) => e);

    // Verificar
    expect(error).toBeInstanceOf(ApiError);
    expect((error as ApiError).message).toContain("no se pudo leer");
  });

  it("informa que no hubo conexión cuando la petición no sale", async () => {
    // Preparar
    vi.stubGlobal("fetch", vi.fn().mockRejectedValue(new TypeError("fetch failed")));

    // Actuar
    const error = await pedir("/auth/me").catch((e: unknown) => e);

    // Verificar
    expect(error).toMatchObject({ status: 0 });
    expect(obtenerToken()).toBe("token-de-prueba");
  });
});
