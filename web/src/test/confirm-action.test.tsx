import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { ConfirmAction } from "@/components/ConfirmAction";

function montar() {
  const onConfirm = vi.fn();
  render(
    <ConfirmAction
      label="Rechazar receta"
      warning="La decisión no se puede deshacer."
      confirmLabel="Sí, rechazar"
      onConfirm={onConfirm}
    />,
  );
  const abrir = () => fireEvent.click(screen.getByRole("button", { name: "Rechazar receta" }));
  return { onConfirm, abrir };
}

describe("Confirmación de acciones", () => {
  afterEach(cleanup);

  it("no ejecuta la acción con el primer clic", () => {
    // Preparar
    const { onConfirm, abrir } = montar();

    // Actuar
    abrir();

    // Verificar
    expect(onConfirm).not.toHaveBeenCalled();
  });

  it("ejecuta la acción una sola vez al confirmar", () => {
    // Preparar
    const { onConfirm, abrir } = montar();
    abrir();

    // Actuar
    fireEvent.click(screen.getByRole("button", { name: "Sí, rechazar" }));

    // Verificar
    expect(onConfirm).toHaveBeenCalledTimes(1);
  });

  it("deja el foco en Cancelar al abrir la confirmación", () => {
    // Preparar
    const { abrir } = montar();

    // Actuar
    abrir();

    // Verificar
    expect(document.activeElement).toBe(screen.getByRole("button", { name: "Cancelar" }));
  });

  it("cancela con Escape y devuelve el foco al botón", () => {
    // Preparar
    const { onConfirm, abrir } = montar();
    abrir();

    // Actuar
    fireEvent.keyDown(screen.getByRole("button", { name: "Cancelar" }), { key: "Escape" });

    // Verificar
    expect(onConfirm).not.toHaveBeenCalled();
    expect(document.activeElement).toBe(screen.getByRole("button", { name: "Rechazar receta" }));
  });
});
