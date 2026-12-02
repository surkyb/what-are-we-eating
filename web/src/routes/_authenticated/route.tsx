import { createFileRoute, Outlet, redirect, useRouter } from "@tanstack/react-router";
import { useSuspenseQuery } from "@tanstack/react-query";
import { obtenerToken } from "@/lib/api/client";
import { profileQuery } from "@/lib/queries";
import { AppShell } from "@/components/AppShell";
import { FalloDeSesion } from "@/components/FalloDeSesion";
import { ViktorHost } from "@/components/viktor/ViktorHost";
import { leerError } from "@/lib/error-message";
import { destinoSeguro } from "@/lib/navegacion";

export const Route = createFileRoute("/_authenticated")({
  ssr: false,
  beforeLoad: async ({ context, location }) => {
    const alIngreso = () =>
      redirect({ to: "/ingresar", search: { volver: destinoSeguro(location.href) } });
    if (!obtenerToken()) throw alIngreso();
    try {
      // Vuelve a leer el perfil cuando está vencido, para reflejar cambios de rol al navegar.
      const perfil = await context.queryClient.fetchQuery(profileQuery());
      return { perfil };
    } catch (err) {
      if (!obtenerToken()) throw alIngreso(); // la API rechazó la sesión
      const guardado = context.queryClient.getQueryData(profileQuery().queryKey);
      if (guardado) return { perfil: guardado };
      throw err;
    }
  },
  errorComponent: RutaConFallo,
  component: AuthenticatedLayout,
});

function RutaConFallo({ error, reset }: { error: unknown; reset: () => void }) {
  const router = useRouter();
  return (
    <FalloDeSesion
      mensaje={leerError(error)}
      onReintentar={() => {
        reset();
        void router.invalidate();
      }}
      onSalir={() => void router.navigate({ to: "/ingresar", search: {} })}
    />
  );
}

function AuthenticatedLayout() {
  const { data: perfil } = useSuspenseQuery(profileQuery());
  return (
    <>
      <AppShell perfil={perfil}>
        <Outlet />
      </AppShell>
      {/* El asistente consulta la despensa y las recetas propias: la API solo lo permite al rol Estándar */}
      {perfil.rol === "Estandar" && <ViktorHost />}
    </>
  );
}
