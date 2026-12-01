/** Registro, activación y recuperación: rutas públicas de la API, sin token. */
import { consulta, pedir } from "@/lib/api/client";

interface MensajeDto {
  mensaje: string;
}

export async function registrarUsuario({
  data,
}: {
  data: { nombre: string; correo: string; password: string };
}): Promise<MensajeDto> {
  return pedir("/auth/registro", { metodo: "POST", cuerpo: data, conSesion: false });
}

export async function activarCuenta({ data }: { data: { token: string } }): Promise<MensajeDto> {
  return pedir(`/auth/activar${consulta({ token: data.token })}`, { conSesion: false });
}

/** La API responde lo mismo exista o no la cuenta. */
export async function reenviarActivacion({
  data,
}: {
  data: { correo: string };
}): Promise<MensajeDto> {
  return pedir("/auth/reenviar-activacion", { metodo: "POST", cuerpo: data, conSesion: false });
}

/** La API responde lo mismo exista o no la cuenta. */
export async function solicitarRecuperacion({
  data,
}: {
  data: { correo: string };
}): Promise<MensajeDto> {
  return pedir("/auth/recuperar", { metodo: "POST", cuerpo: data, conSesion: false });
}

export async function restablecerPassword({
  data,
}: {
  data: { codigo: string; passwordNueva: string };
}): Promise<MensajeDto> {
  return pedir("/auth/restablecer", { metodo: "POST", cuerpo: data, conSesion: false });
}
