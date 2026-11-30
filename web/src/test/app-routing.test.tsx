import { QueryClient } from "@tanstack/react-query";
import { createRouter, rootRouteId } from "@tanstack/react-router";
import { describe, expect, it } from "vitest";

import { routeTree } from "@/routeTree.gen";

// Match routes without running loaders or rendering: loaders may need a server or
// network the test run lacks, and jsdom never loads the stylesheets React waits on.
describe("App routing", () => {
  it("matches a page for / instead of falling back to not found", () => {
    const router = createRouter({ routeTree, context: { queryClient: new QueryClient() } });

    const matches = router.matchRoutes("/");

    expect(matches.at(-1)?.routeId).not.toBe(rootRouteId);
  });

  it("descarta un destino externo aunque venga escrito en la dirección", () => {
    // Preparar
    const router = createRouter({ routeTree, context: { queryClient: new QueryClient() } });

    // Actuar
    const matches = router.matchRoutes("/ingresar", { volver: "https://example.com/robo" });

    // Verificar
    expect((matches.at(-1)?.search as { volver?: string }).volver).toBeUndefined();
  });

  it("matches all migrated public and authenticated application routes", () => {
    const router = createRouter({ routeTree, context: { queryClient: new QueryClient() } });
    const paths = [
      "/ingresar",
      "/registro",
      "/activar",
      "/reenviar-activacion",
      "/recuperar",
      "/restablecer",
      "/recetas",
      "/recetas/nueva",
      "/recetas/00000000-0000-0000-0000-000000000001",
      "/sugerencias",
      "/despensa",
      "/preparables",
      "/mis-recetas",
      "/revision",
      "/catalogos",
      "/permisos",
      "/usuarios",
      "/notificaciones",
      "/documentos",
      "/directorio",
      "/correos",
      "/reportes",
      "/auditoria",
      "/cuenta",
    ];

    for (const path of paths) {
      const matches = router.matchRoutes(path);
      expect(matches.at(-1)?.routeId, `Expected route match for ${path}`).not.toBe(rootRouteId);
    }
  });
});
