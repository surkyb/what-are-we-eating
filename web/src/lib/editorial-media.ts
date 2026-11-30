import heroEditorial from "@/assets/hero-editorial.jpg";
import authEditorial from "@/assets/auth-editorial.jpg";
import dishFresh from "@/assets/dish-fresh.jpg";
import dishWarm from "@/assets/dish-warm.jpg";
import pantryIngredients from "@/assets/pantry-ingredients.jpg";
import { PALABRAS_CALIENTES, PALABRAS_FRESCAS } from "./domain";

export const EDITORIAL_PHOTOS = {
  hero: { src: heroEditorial, width: 1600, height: 960 },
  auth: { src: authEditorial, width: 1024, height: 1280 },
  fresh: { src: dishFresh, width: 1024, height: 768 },
  warm: { src: dishWarm, width: 1024, height: 768 },
  pantry: { src: pantryIngredients, width: 1280, height: 768 },
} as const;

const GALLERY = [
  EDITORIAL_PHOTOS.hero,
  EDITORIAL_PHOTOS.fresh,
  EDITORIAL_PHOTOS.warm,
  EDITORIAL_PHOTOS.pantry,
] as const;

/**
 * Selecciona una fotografía editorial ilustrativa según el nombre o categoría de la receta.
 * Son recursos visuales editoriales (la API no admite carga de imágenes de recetas).
 */
export function fotoEditorialParaReceta(
  nombre: string,
  categoriaNombre = "",
  seed = "",
): {
  src: string;
  width: number;
  height: number;
} {
  const texto = `${nombre} ${categoriaNombre}`.toLowerCase();
  if (PALABRAS_FRESCAS.some((p) => texto.includes(p))) {
    return EDITORIAL_PHOTOS.fresh;
  }
  if (PALABRAS_CALIENTES.some((p) => texto.includes(p))) {
    return EDITORIAL_PHOTOS.warm;
  }
  const clave = seed || nombre;
  const hash = [...clave].reduce((acc, ch) => acc + ch.charCodeAt(0), 0);
  return GALLERY[hash % GALLERY.length] ?? EDITORIAL_PHOTOS.hero;
}
