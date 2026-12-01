// Compila el front como servidor de Node (por defecto se compila para Cloudflare).
// Se hace desde aquí para no depender de cómo cada consola define variables de entorno.
import { createBuilder } from "vite";

process.env.NITRO_PRESET = "node-server";
const builder = await createBuilder();
await builder.buildApp();
