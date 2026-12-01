import { afterEach, describe, expect, it, vi } from "vitest";
import { getMyProfile } from "@/functions/auth.functions";
import { ApiError } from "@/lib/api/client";
import { destinoSeguro } from "@/lib/navegacion";
import { debeReintentar } from "@/lib/query-client";

/** Responde `/auth/me` bien y la preferencia con el estado indicado. */
function apiConPreferencia(estado: number) {
  vi.stubGlobal(
    "fetch",
    vi.fn((url: string) =>
      Promise.resolve(
        url.endsWith("/auth/me")
          ? Response.json({ nombre: "Ana", correo: "ana@example.com", rol: "Estandar" })
          : new Response("", { status: estado }),
      ),
    ),
  );
}

describe("Perfil al abrir la sesión", () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("abre la aplicación aunque falle la preferencia de correo", async () => {
    // Preparar
    apiConPreferencia(500);

    // Actuar
    const perfil = await getMyProfile();

    // Verificar
    expect(perfil.nombre).toBe("Ana");
    expect(perfil.correoNotificacionesActivo).toBeNull();
  });

  it("no oculta una sesión rechazada al leer la preferencia", async () => {
    // Preparar
    apiConPreferencia(401);

    // Actuar
    const resultado = getMyProfile();

    // Verificar
    await expect(resultado).rejects.toMatchObject({ status: 401 });
  });
});

describe("Reintentos de las consultas", () => {
  it.each([400, 401, 403, 404, 409])("no reintenta un rechazo %i", (estado) => {
    // Preparar
    const error = new ApiError(estado, "rechazo");

    // Actuar
    const reintenta = debeReintentar(0, error);

    // Verificar
    expect(reintenta).toBe(false);
  });

  it("reintenta un fallo del servidor como máximo dos veces", () => {
    // Preparar
    const error = new ApiError(500, "fallo");

    // Actuar
    const decisiones = [0, 1, 2].map((intentos) => debeReintentar(intentos, error));

    // Verificar
    expect(decisiones).toEqual([true, true, false]);
  });
});

describe("Destino después de ingresar", () => {
  it("acepta una pantalla de la aplicación", () => {
    // Preparar
    const pedido = "/recetas?buscar=sopa";

    // Actuar
    const destino = destinoSeguro(pedido);

    // Verificar
    expect(destino).toBe(pedido);
  });

  it.each([
    "https://example.com",
    "//example.com",
    "/\\example.com",
    "/\t/example.com",
    "/\n/example.com",
    "javascript:alert(1)",
    "/ingresar?volver=/recetas",
    "/",
    42,
  ])("descarta %s", (pedido) => {
    // Preparar y actuar
    const destino = destinoSeguro(pedido);

    // Verificar
    expect(destino).toBeUndefined();
  });
});
