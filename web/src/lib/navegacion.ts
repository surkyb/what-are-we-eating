/**
 * Datos que pasan de una pantalla a otra. Viven en memoria: no se pueden escribir desde un enlace
 * y desaparecen al recargar.
 */

let mensajeDeExito = "";

/** Deja el mensaje que mostrará la pantalla a la que se va a navegar. */
export function anunciarExito(mensaje: string): void {
  mensajeDeExito = mensaje;
}

export function leerExito(): string {
  return mensajeDeExito;
}

export function olvidarExito(): void {
  mensajeDeExito = "";
}

export interface FiltroRecetas {
  buscar?: string | undefined;
  categoria?: string | undefined;
}

let filtroRecetas: FiltroRecetas = {};

export function recordarFiltroRecetas(filtro: FiltroRecetas): void {
  filtroRecetas = filtro;
}

export function ultimoFiltroRecetas(): FiltroRecetas {
  return filtroRecetas;
}

/** Solo admite rutas de esta aplicación, para no enviar a la persona a otro sitio. */
export function destinoSeguro(valor: unknown): string | undefined {
  if (typeof valor !== "string") return undefined;
  if (!valor.startsWith("/") || valor.startsWith("//")) return undefined;
  // El navegador quita tabuladores y saltos de línea y trata «\\» como «/»: con ellos, una ruta
  // que parece interna puede acabar en otro sitio.
  if (valor.includes("\\") || /\p{Cc}/u.test(valor)) return undefined;
  return valor === "/" || valor.startsWith("/ingresar") ? undefined : valor;
}
