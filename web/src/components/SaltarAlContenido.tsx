/** Primer elemento con teclado: permite saltar el menú. Solo se ve al recibir el foco. */
export function SaltarAlContenido() {
  return (
    <a
      href="#contenido"
      onClick={(e) => {
        e.preventDefault();
        document.getElementById("contenido")?.focus();
      }}
      className="sr-only focus:not-sr-only focus:fixed focus:top-3 focus:left-3 focus:z-50 focus:rounded-xl focus:bg-primary focus:px-4 focus:py-2 focus:text-sm focus:font-semibold focus:text-primary-foreground"
    >
      Saltar al contenido
    </a>
  );
}
