import { QueryCache, QueryClient } from "@tanstack/react-query";
import { ApiError } from "@/lib/api/client";

const REINTENTOS_MAXIMOS = 2;

/** Un 4xx no cambia por insistir: solo se reintentan los fallos de red o del servidor. */
export function debeReintentar(intentos: number, error: unknown): boolean {
  if (error instanceof ApiError && error.status >= 400 && error.status < 500) return false;
  return intentos < REINTENTOS_MAXIMOS;
}

export function crearClienteDeConsultas(): QueryClient {
  const cliente: QueryClient = new QueryClient({
    defaultOptions: { queries: { retry: debeReintentar } },
    queryCache: new QueryCache({
      onError: (error) => {
        // Un 403 puede significar que cambió el rol: se vuelve a leer el perfil.
        if (error instanceof ApiError && error.status === 403) {
          void cliente.invalidateQueries({ queryKey: ["me"] });
        }
      },
    }),
  });
  return cliente;
}
