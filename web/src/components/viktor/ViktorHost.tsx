import { useQueryClient } from "@tanstack/react-query";
import { aplicarAccionAsistente, consultarAsistente } from "@/functions/asistente.functions";
import ViktorAssistant from "./ViktorAssistant";

/**
 * Conecta la interfaz de Viktor con la API. Cada consulta es independiente (la API no guarda historial) y los
 * cambios propuestos solo se aplican cuando la persona pulsa «Aplicar». Se monta solo para el rol Estándar.
 */
export function ViktorHost() {
  const queryClient = useQueryClient();
  return (
    <ViktorAssistant
      onSend={async (texto) => {
        const r = await consultarAsistente({ data: { mensaje: texto } });
        return { texto: r.respuesta, acciones: r.accionesPropuestas };
      }}
      onApply={async (accion) => {
        const mensaje = await aplicarAccionAsistente({ data: accion });
        // La despensa y las recetas propias cambiaron: las pantallas abiertas deben releerlas.
        await queryClient.invalidateQueries({ queryKey: ["despensa"] });
        await queryClient.invalidateQueries({ queryKey: ["recetas"] });
        return mensaje;
      }}
    />
  );
}
