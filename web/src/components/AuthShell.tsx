import type { ReactNode } from "react";
import { Link } from "@tanstack/react-router";
import { EDITORIAL_PHOTOS } from "@/lib/editorial-media";
import { SaltarAlContenido } from "@/components/SaltarAlContenido";

export function AuthShell({
  title,
  subtitle,
  children,
  footer,
}: {
  title: string;
  subtitle: string;
  children: ReactNode;
  footer?: ReactNode;
}) {
  return (
    <div className="grid min-h-screen bg-background lg:grid-cols-12">
      <SaltarAlContenido />
      <div className="relative hidden overflow-hidden bg-charcoal lg:col-span-6 lg:flex lg:flex-col lg:justify-between">
        <img
          src={EDITORIAL_PHOTOS.auth.src}
          width={EDITORIAL_PHOTOS.auth.width}
          height={EDITORIAL_PHOTOS.auth.height}
          alt="Composición gastronómica editorial con burrata, higos caramelizados y cítricos"
          className="absolute inset-0 h-full w-full object-cover"
        />
        <div className="editorial-hero-scrim absolute inset-0" />
        <div className="relative z-10 p-10">
          <Link
            to="/"
            className="glass-dark inline-flex items-center gap-2 rounded-full px-4 py-2 text-sm font-semibold tracking-tight text-charcoal-foreground"
          >
            <span className="size-2 rounded-full bg-primary" aria-hidden="true" />
            What Are We Eating
          </Link>
        </div>
        <div className="relative z-10 max-w-lg p-10 text-charcoal-foreground">
          <p className="text-xs font-semibold tracking-[0.18em] text-lime uppercase">
            Descubre · Organiza · Cocina
          </p>
          <p className="font-editorial mt-3 text-4xl leading-tight font-semibold">
            Cocina con intención, empieza por lo que ya tienes en tu despensa.
          </p>
          <p className="mt-3 text-sm text-charcoal-foreground/80">
            Fotografía editorial ilustrativa · Recetas reales, ingredientes claros y sugerencias
            según el clima.
          </p>
        </div>
      </div>

      <main
        id="contenido"
        tabIndex={-1}
        className="flex flex-col justify-center px-5 py-10 outline-none sm:px-10 lg:col-span-6 lg:px-16"
      >
        <div className="mx-auto w-full max-w-md">
          <Link
            to="/"
            className="mb-8 inline-flex min-h-6 items-center gap-2 text-sm font-semibold text-primary pointer-coarse:min-h-11 lg:hidden"
          >
            <span className="size-2 rounded-full bg-primary" aria-hidden="true" />
            What Are We Eating
          </Link>
          <h1 className="font-editorial text-3xl font-semibold tracking-tight text-foreground sm:text-4xl">
            {title}
          </h1>
          <p className="mt-2 text-sm text-muted-foreground">{subtitle}</p>
          <div className="glass-surface mt-7 rounded-3xl p-6 sm:p-7">{children}</div>
          {footer && (
            <nav
              aria-label="Cuenta"
              className="mt-6 flex flex-wrap justify-center gap-x-6 gap-y-2 text-sm [&_a]:inline-flex [&_a]:min-h-6 [&_a]:items-center pointer-coarse:[&_a]:min-h-11"
            >
              {footer}
            </nav>
          )}
        </div>
      </main>
    </div>
  );
}
