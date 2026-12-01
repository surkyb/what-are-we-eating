import { useEffect, useId, useRef, useState } from "react";
import { Button } from "@/components/ui/button";

interface ConfirmActionProps {
  label: string;
  warning: string;
  confirmLabel: string;
  onConfirm: () => void | Promise<void>;
  disabled?: boolean;
  variant?: "default" | "destructive" | "glass";
  size?: "default" | "sm";
}

export function ConfirmAction({
  label,
  warning,
  confirmLabel,
  onConfirm,
  disabled = false,
  variant = "default",
  size = "default",
}: ConfirmActionProps) {
  const [confirming, setConfirming] = useState(false);
  const aviso = useId();
  const abrir = useRef<HTMLButtonElement>(null);
  const cancelar = useRef<HTMLButtonElement>(null);
  const estabaAbierta = useRef(false);

  // El foco sigue a la confirmación: va a «Cancelar» al abrirla y vuelve al botón al cerrarla.
  useEffect(() => {
    if (confirming) cancelar.current?.focus();
    else if (estabaAbierta.current) abrir.current?.focus();
    estabaAbierta.current = confirming;
  }, [confirming]);

  if (!confirming) {
    return (
      <Button
        ref={abrir}
        type="button"
        variant={variant}
        size={size}
        disabled={disabled}
        onClick={() => setConfirming(true)}
      >
        {label}
      </Button>
    );
  }

  return (
    <div
      role="group"
      aria-label={label}
      aria-describedby={aviso}
      className="glass-surface flex flex-col gap-3 rounded-2xl p-4 sm:flex-row sm:items-center sm:justify-between"
      onKeyDown={(e) => {
        if (e.key === "Escape") setConfirming(false);
      }}
    >
      <p id={aviso} className="text-sm text-foreground">
        {warning}
      </p>
      <div className="flex shrink-0 flex-wrap gap-2">
        <Button
          type="button"
          variant={variant === "destructive" ? "destructive" : "default"}
          size="sm"
          disabled={disabled}
          onClick={() => {
            setConfirming(false);
            void onConfirm();
          }}
        >
          {confirmLabel}
        </Button>
        <Button
          ref={cancelar}
          type="button"
          variant="glass"
          size="sm"
          onClick={() => setConfirming(false)}
        >
          Cancelar
        </Button>
      </div>
    </div>
  );
}
