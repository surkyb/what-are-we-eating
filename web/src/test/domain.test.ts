import { describe, expect, it } from "vitest";
import {
  clasificarClima,
  esRecetaPreparable,
  LONGITUD_MAXIMA_MOTIVO,
  normalizarTexto,
  validarPassword,
  validarResolucionPermiso,
  validarTransicionReceta,
} from "@/lib/domain";

describe("Máquina de estados de Receta", () => {
  const base = {
    actorId: "autor-1",
    autorId: "autor-1",
    rolActor: "Estandar" as const,
    nombre: "Pasta cremosa",
    instrucciones: "Hervir y mezclar.",
    cantidadIngredientes: 2,
  };

  it("permite al autor Estándar enviar un Borrador completo a EnRevision", () => {
    const res = validarTransicionReceta({
      ...base,
      estadoActual: "Borrador",
      destino: "EnRevision",
    });
    expect(res.ok).toBe(true);
  });

  it("impide publicar directamente desde Borrador (409)", () => {
    const res = validarTransicionReceta({
      ...base,
      rolActor: "Administrador",
      estadoActual: "Borrador",
      destino: "Publicada",
    });
    expect(res.ok).toBe(false);
    if (!res.ok) expect(res.status).toBe(409);
  });

  it("impide reabrir una receta Archivada (estado terminal)", () => {
    const res = validarTransicionReceta({
      ...base,
      estadoActual: "Archivada",
      destino: "Borrador",
    });
    expect(res.ok).toBe(false);
    if (!res.ok) expect(res.status).toBe(409);
  });

  it("exige motivo escrito de máximo 500 caracteres al rechazar", () => {
    const vacio = validarTransicionReceta({
      ...base,
      rolActor: "Administrador",
      estadoActual: "EnRevision",
      destino: "Rechazada",
      motivo: "   ",
    });
    expect(vacio.ok).toBe(false);
    if (!vacio.ok) expect(vacio.status).toBe(400);

    const largo = validarTransicionReceta({
      ...base,
      rolActor: "Administrador",
      estadoActual: "EnRevision",
      destino: "Rechazada",
      motivo: "a".repeat(LONGITUD_MAXIMA_MOTIVO + 1),
    });
    expect(largo.ok).toBe(false);
    if (!largo.ok) expect(largo.status).toBe(400);
  });

  it("impide a otro usuario enviar a revisión o retomar una receta ajena", () => {
    const res = validarTransicionReceta({
      ...base,
      actorId: "otro-usuario",
      estadoActual: "Rechazada",
      destino: "Borrador",
    });
    expect(res.ok).toBe(false);
    if (!res.ok) expect(res.status).toBe(403);
  });
});

describe("Resolución de solicitudes de permiso", () => {
  it("bloquea la auto-resolución de un Administrador", () => {
    const res = validarResolucionPermiso({
      estadoActual: "Pendiente",
      accion: "aprobar",
      adminId: "u-1",
      solicitanteId: "u-1",
    });
    expect(res.ok).toBe(false);
    if (!res.ok) expect(res.status).toBe(409);
  });

  it("permite aprobar una solicitud Pendiente de otro usuario", () => {
    const res = validarResolucionPermiso({
      estadoActual: "Pendiente",
      accion: "aprobar",
      adminId: "admin-1",
      solicitanteId: "user-2",
    });
    expect(res.ok).toBe(true);
  });
});

describe("Recetas preparables y clasificación climática", () => {
  it("exige todos los ingredientes con misma unidad (sin conversión) y cantidad suficiente", () => {
    const despensa = new Map([
      ["i1", { cantidadDisponible: 500, unidad: "g" }],
      ["i2", { cantidadDisponible: 2, unidad: "unidad" }],
    ]);
    expect(
      esRecetaPreparable(
        [
          { ingredienteId: "i1", cantidad: 250, unidad: "G" },
          { ingredienteId: "i2", cantidad: 2, unidad: "unidad" },
        ],
        despensa,
      ),
    ).toBe(true);
    // Unidad distinta (kg vs g): no hace conversión
    expect(
      esRecetaPreparable([{ ingredienteId: "i1", cantidad: 0.25, unidad: "kg" }], despensa),
    ).toBe(false);
  });

  it("clasifica correctamente calor (>=27), frío (<=18) y templado", () => {
    expect(clasificarClima(30).palabras).toContain("ensalada");
    expect(clasificarClima(16).palabras).toContain("sopa");
    expect(clasificarClima(22).palabras).toBeNull();
  });

  it("normaliza acentos y mayúsculas y valida contraseñas de 8-128 caracteres", () => {
    expect(normalizarTexto("  Ñoquis con Ají  ")).toBe("noquis con aji");
    expect(validarPassword("abc1234")).not.toBeNull();
    expect(validarPassword("Password123")).toBeNull();
  });

  it("acepta en la contraseña letras con ñ o tilde, como la API", () => {
    expect(validarPassword("ññññññññ1")).toBeNull();
    expect(validarPassword("123456789")).not.toBeNull();
  });
});
