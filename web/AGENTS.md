# Reglas del front

Se aplican además las del `AGENTS.md` de la raíz del repositorio.

- **Backend:** los datos vienen de la API .NET de este repositorio. No se usan otros servicios para datos, autenticación ni almacenamiento.
- **Una sola frontera HTTP:** toda petición pasa por `src/lib/api/client.ts`; las pantallas llaman a las funciones de `src/functions/`.
- **Autorización y reglas del dominio:** la API decide roles, permisos, transiciones de recetas y recetas preparables. `src/lib/domain.ts` solo sirve para presentar y orientar la entrada; nunca para autorizar ni para calcular resultados que devuelve la API.
- **Secretos:** nunca se ponen claves, contraseñas ni credenciales en el front.
- **Presentación compartida:** los estilos de superficies y tipografía van en `src/styles.css` y las variantes de interacción en el `Button` compartido; un cambio visual no cambia contratos del backend ni del dominio.
- **Archivos generados:** no se edita a mano un archivo cuya cabecera diga que se genera solo.
