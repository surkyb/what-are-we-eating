import { ApiError, guardarToken, idDeUsuarioActual, limpiarSesion, pedir } from "@/lib/api/client";
import type { RolUsuario } from "@/lib/domain";

export interface PerfilUsuarioDto {
  id: string;
  nombre: string;
  correo: string;
  rol: RolUsuario;
  activo: boolean;
  /** `null` cuando no se pudo leer la preferencia. */
  correoNotificacionesActivo: boolean | null;
}

export async function getMyProfile(): Promise<PerfilUsuarioDto> {
  const [yo, preferencias] = await Promise.all([
    pedir<{ nombre: string; correo: string; rol: RolUsuario }>("/auth/me"),
    // La preferencia es secundaria: si falla, no debe impedir el uso de la aplicación.
    pedir<{ correoActivo: boolean }>("/notificaciones/preferencias").catch((error: unknown) => {
      if (error instanceof ApiError && error.status === 401) throw error;
      return null;
    }),
  ]);
  return {
    id: idDeUsuarioActual(),
    nombre: yo.nombre,
    correo: yo.correo,
    rol: yo.rol,
    // La API rechaza la sesión de una cuenta desactivada, así que quien responde está activo.
    activo: true,
    correoNotificacionesActivo: preferencias?.correoActivo ?? null,
  };
}

export async function iniciarSesion(correo: string, password: string): Promise<void> {
  const { token } = await pedir<{ token: string }>("/auth/login", {
    metodo: "POST",
    cuerpo: { correo, password },
    conSesion: false,
  });
  guardarToken(token);
}

/** Cierra la sesión en la API y en el navegador. Si la API ya no la reconoce, igual se borra. */
export async function cerrarSesion(): Promise<void> {
  try {
    await pedir("/auth/logout", { metodo: "POST" });
  } catch (error) {
    if (!(error instanceof ApiError && error.status === 401)) throw error;
  }
  limpiarSesion();
}

/** La API revoca todas las sesiones: quien llama debe ejecutar `limpiarSesion()` y volver al ingreso. */
export async function changeMyPassword({
  data,
}: {
  data: { passwordActual: string; passwordNueva: string };
}): Promise<{ mensaje: string }> {
  return pedir("/auth/cambiar-password", { metodo: "POST", cuerpo: data });
}
