import { useEffect, useState } from "react";
import { leerExito, olvidarExito } from "@/lib/navegacion";

/** Mensaje de éxito que dejó la pantalla anterior. Se muestra una sola vez. */
export function useExito(): [string, (mensaje: string) => void] {
  const [mensaje, setMensaje] = useState(leerExito);
  useEffect(olvidarExito, []);
  return [mensaje, setMensaje];
}
