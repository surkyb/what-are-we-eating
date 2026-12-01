import { useEffect, useState } from "react";
import { createFileRoute, Link, Navigate } from "@tanstack/react-router";
import { useQuery } from "@tanstack/react-query";
import {
  ArrowRight,
  Bell,
  BookOpen,
  ChefHat,
  ClipboardCheck,
  CloudSun,
  Compass,
  FolderKanban,
  KeyRound,
  Package,
  Users,
} from "lucide-react";
import { alCambiarSesion, avisoDeSesion, obtenerToken } from "@/lib/api/client";
import { FalloDeSesion } from "@/components/FalloDeSesion";
import { leerError } from "@/lib/error-message";
import { notificacionesQuery, profileQuery } from "@/lib/queries";
import { EDITORIAL_PHOTOS } from "@/lib/editorial-media";
import { AppShell } from "@/components/AppShell";
import { Button } from "@/components/ui/button";
import { RolPill } from "@/components/StatusPill";
import { Skeleton } from "@/components/ui/skeleton";

export const Route = createFileRoute("/")({
  head: () => ({
    meta: [
      { title: "What Are We Eating — Descubre, organiza y cocina" },
      {
        name: "description",
        content:
          "Descubre recetas publicadas, organiza los ingredientes de tu despensa y encuentra qué puedes cocinar hoy.",
      },
      { property: "og:title", content: "What Are We Eating — Descubre, organiza y cocina" },
      {
        property: "og:description",
        content:
          "Tu espacio gastronómico para descubrir recetas, gestionar tu despensa y cocinar con lo que tienes.",
      },
      { property: "og:type", content: "website" },
      { name: "twitter:card", content: "summary_large_image" },
    ],
  }),
  component: IndexPage,
});

function IndexPage() {
  const [sessionState, setSessionState] = useState<"checking" | "signed_in" | "signed_out">(
    "checking",
  );
  const [rechazada, setRechazada] = useState(false);

  useEffect(() => {
    const revisar = () => setSessionState(obtenerToken() ? "signed_in" : "signed_out");
    revisar();
    return alCambiarSesion(() => {
      revisar();
      setRechazada(!obtenerToken() && Boolean(avisoDeSesion()));
    });
  }, []);

  // Si la API rechazó la sesión estando en el inicio, el ingreso explica el motivo.
  if (rechazada) return <Navigate to="/ingresar" search={{}} />;

  if (sessionState === "signed_in") {
    return <SignedInHome />;
  }

  return <PublicEditorialLanding checking={sessionState === "checking"} />;
}

function PublicEditorialLanding({ checking }: { checking: boolean }) {
  return (
    <main className="min-h-screen bg-background text-foreground">
      <section className="relative min-h-[88vh] overflow-hidden bg-charcoal text-charcoal-foreground">
        <img
          src={EDITORIAL_PHOTOS.hero.src}
          width={EDITORIAL_PHOTOS.hero.width}
          height={EDITORIAL_PHOTOS.hero.height}
          alt="Pasta artesanal con tomates asados, albahaca fresca y pan de masa madre sobre piedra oscura"
          className="absolute inset-0 h-full w-full object-cover"
        />
        <div className="editorial-hero-scrim absolute inset-0" />

        <header className="relative z-10 mx-auto flex max-w-7xl items-center justify-between px-5 py-6 sm:px-8">
          <div className="glass-dark inline-flex items-center gap-2.5 rounded-full px-4 py-2 text-sm font-semibold">
            <span className="size-2 rounded-full bg-primary" aria-hidden="true" />
            What Are We Eating
          </div>
          <div className="flex items-center gap-2.5">
            <Button asChild variant="glassDark" size="sm">
              <Link to="/ingresar" search={{}}>
                Iniciar sesión
              </Link>
            </Button>
            <Button asChild size="sm">
              <Link to="/registro">Crear cuenta</Link>
            </Button>
          </div>
        </header>

        <div className="relative z-10 mx-auto flex max-w-7xl flex-col justify-end px-5 pt-20 pb-20 sm:px-8 md:pt-28">
          <p className="text-xs font-semibold tracking-[0.2em] text-lime uppercase">
            Descubre · Organiza · Cocina
          </p>
          <h1 className="font-editorial mt-4 max-w-3xl text-5xl leading-[1.03] font-semibold sm:text-7xl">
            Qué vamos a comer hoy, resuelto con lo que tienes en casa.
          </h1>
          <p className="mt-5 max-w-xl text-base leading-relaxed text-charcoal-foreground/85 sm:text-lg">
            Explora recetas curadas, lleva el control de tu despensa y descubre platos que puedes
            preparar ahora mismo o según el clima de tu ciudad.
          </p>
          <div className="mt-8 flex flex-wrap items-center gap-3">
            <Button asChild size="lg" disabled={checking}>
              <Link to="/ingresar" search={{}}>
                Entrar a mi cocina
                <ArrowRight className="size-4" aria-hidden="true" />
              </Link>
            </Button>
            <Button asChild variant="glassDark" size="lg">
              <Link to="/registro">Crear una cuenta</Link>
            </Button>
          </div>
        </div>
      </section>

      <section className="mx-auto grid max-w-7xl gap-8 px-5 py-16 sm:px-8 md:grid-cols-3">
        <div className="space-y-2">
          <p className="text-xs font-semibold tracking-[0.14em] text-primary uppercase">
            01 · Descubre
          </p>
          <h2 className="font-editorial text-2xl font-semibold">
            Recetas publicadas y sugerencias por clima
          </h2>
          <p className="text-sm leading-relaxed text-muted-foreground">
            Filtra por categoría o ingrediente y consulta ideas según la temperatura actual de tu
            ciudad.
          </p>
        </div>
        <div className="space-y-2">
          <p className="text-xs font-semibold tracking-[0.14em] text-primary uppercase">
            02 · Organiza
          </p>
          <h2 className="font-editorial text-2xl font-semibold">Tu despensa siempre al día</h2>
          <p className="text-sm leading-relaxed text-muted-foreground">
            Registra cantidades y unidades exactas, actualiza existencias y marca ingredientes
            agotados.
          </p>
        </div>
        <div className="space-y-2">
          <p className="text-xs font-semibold tracking-[0.14em] text-primary uppercase">
            03 · Cocina
          </p>
          <h2 className="font-editorial text-2xl font-semibold">
            Encuentra qué puedes preparar hoy
          </h2>
          <p className="text-sm leading-relaxed text-muted-foreground">
            Compara automáticamente las recetas publicadas con tu despensa y crea tus propios
            borradores para publicación.
          </p>
        </div>
      </section>
    </main>
  );
}

function SignedInHome() {
  const { data: perfil, error, refetch } = useQuery(profileQuery());
  const { data: notificaciones } = useQuery(notificacionesQuery(true));

  if (!perfil) {
    if (error) {
      return <FalloDeSesion mensaje={leerError(error)} onReintentar={() => void refetch()} />;
    }
    return (
      <div className="mx-auto max-w-7xl space-y-6 px-4 py-12 sm:px-6 lg:px-8">
        <Skeleton className="h-72 w-full rounded-3xl" />
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          <Skeleton className="h-36 rounded-2xl" />
          <Skeleton className="h-36 rounded-2xl" />
          <Skeleton className="h-36 rounded-2xl" />
        </div>
      </div>
    );
  }

  const isAdmin = perfil.rol === "Administrador";
  const noLeidas = notificaciones ?? [];

  return (
    <AppShell perfil={perfil}>
      <section className="relative overflow-hidden rounded-[2rem] bg-charcoal text-charcoal-foreground">
        <img
          src={EDITORIAL_PHOTOS.hero.src}
          width={EDITORIAL_PHOTOS.hero.width}
          height={EDITORIAL_PHOTOS.hero.height}
          alt="Composición culinaria editorial de What Are We Eating"
          className="absolute inset-0 h-full w-full object-cover opacity-80"
        />
        <div className="editorial-hero-scrim absolute inset-0" />
        <div className="relative z-10 flex flex-col justify-between gap-8 p-7 sm:p-10 lg:flex-row lg:items-end lg:p-12">
          <div className="max-w-2xl space-y-3">
            <div className="flex flex-wrap items-center gap-2.5">
              <span className="text-xs font-semibold tracking-[0.16em] text-lime uppercase">
                Tu cocina hoy
              </span>
              <RolPill rol={perfil.rol} />
            </div>
            <h1 className="font-editorial text-4xl leading-tight font-semibold sm:text-5xl">
              Hola, {perfil.nombre}
            </h1>
            <p className="text-sm text-charcoal-foreground/85 sm:text-base">
              Sesión iniciada como <strong>{perfil.correo}</strong>. Elige por dónde empezar hoy.
            </p>
            <div className="flex flex-wrap gap-3 pt-2">
              <Button asChild size="lg">
                <Link to="/recetas">
                  Explorar recetas
                  <ArrowRight className="size-4" aria-hidden="true" />
                </Link>
              </Button>
              <Button asChild variant="glassDark" size="lg">
                <Link to="/sugerencias">
                  <CloudSun className="size-4" aria-hidden="true" />
                  ¿Qué cocino hoy?
                </Link>
              </Button>
            </div>
          </div>

          <div className="glass-dark w-full max-w-sm rounded-2xl p-5">
            <div className="flex items-center justify-between gap-2">
              <span className="flex items-center gap-2 text-sm font-semibold">
                <Bell className="size-4 text-lime" aria-hidden="true" />
                Notificaciones pendientes
              </span>
              <Link
                to="/notificaciones"
                className="inline-flex min-h-6 items-center text-xs font-semibold text-lime hover:underline pointer-coarse:min-h-11"
              >
                Ver centro
              </Link>
            </div>
            {noLeidas.length === 0 ? (
              <p className="mt-3 text-xs text-charcoal-foreground/75">
                Estás al día: no tienes notificaciones sin leer.
              </p>
            ) : (
              <ul className="mt-3 space-y-2">
                {noLeidas.slice(0, 2).map((n) => (
                  <li key={n.id} className="rounded-xl bg-charcoal/50 px-3 py-2 text-xs">
                    <p className="font-semibold text-charcoal-foreground">{n.titulo}</p>
                    <p className="mt-0.5 line-clamp-1 text-charcoal-foreground/75">{n.mensaje}</p>
                  </li>
                ))}
              </ul>
            )}
          </div>
        </div>
      </section>

      <section className="mt-8 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        <QuickCard
          to="/recetas"
          icon={Compass}
          eyebrow="Descubre"
          title="Explorar recetas"
          description="Busca en el catálogo publicado por nombre, ingrediente o categoría."
        />
        <QuickCard
          to="/sugerencias"
          icon={CloudSun}
          eyebrow="Clima"
          title="Sugerencias por ciudad"
          description="Recibe ideas de recetas publicadas según la temperatura actual."
        />
        {!isAdmin ? (
          <>
            <QuickCard
              to="/despensa"
              icon={Package}
              eyebrow="Organiza"
              title="Mi despensa"
              description="Administra cantidades, unidades y productos agotados en casa."
            />
            <QuickCard
              to="/preparables"
              icon={ChefHat}
              eyebrow="Cocina"
              title="Qué puedo preparar"
              description="Descubre las recetas publicadas que coinciden con tu despensa."
            />
            <QuickCard
              to="/mis-recetas"
              icon={BookOpen}
              eyebrow="Autoría"
              title="Mis recetas"
              description="Crea borradores, envíalos a revisión y sigue su estado editorial."
            />
            <QuickCard
              to="/notificaciones"
              icon={Bell}
              eyebrow="Avisos"
              title="Notificaciones"
              description="Consulta avisos sobre tus recetas, permisos y preferencias de correo."
            />
          </>
        ) : (
          <>
            <QuickCard
              to="/revision"
              icon={ClipboardCheck}
              eyebrow="Editorial"
              title="Revisión de recetas"
              description="Revisa propuestas enviadas, publícalas o recházalas con motivo."
            />
            <QuickCard
              to="/permisos"
              icon={KeyRound}
              eyebrow="Autorización"
              title="Solicitudes de permisos"
              description="Aprueba o rechaza solicitudes pendientes de acceso a módulos."
            />
            <QuickCard
              to="/usuarios"
              icon={Users}
              eyebrow="Administración"
              title="Usuarios y roles"
              description="Gestiona roles, activación y restablecimientos de contraseña."
            />
            <QuickCard
              to="/catalogos"
              icon={FolderKanban}
              eyebrow="Catálogos"
              title="Categorías e ingredientes"
              description="Agrega nuevas categorías e ingredientes base para toda la app."
            />
          </>
        )}
      </section>
    </AppShell>
  );
}

function QuickCard({
  to,
  icon: Icon,
  eyebrow,
  title,
  description,
}: {
  to:
    | "/recetas"
    | "/sugerencias"
    | "/despensa"
    | "/preparables"
    | "/mis-recetas"
    | "/notificaciones"
    | "/revision"
    | "/permisos"
    | "/usuarios"
    | "/catalogos";
  icon: typeof Compass;
  eyebrow: string;
  title: string;
  description: string;
}) {
  return (
    <Link to={to} className="editorial-card group flex flex-col justify-between rounded-3xl p-6">
      <div>
        <div className="flex items-center justify-between">
          <span className="text-xs font-semibold tracking-[0.14em] text-primary uppercase">
            {eyebrow}
          </span>
          <span className="flex size-10 items-center justify-center rounded-2xl bg-secondary text-foreground transition-colors group-hover:bg-primary group-hover:text-primary-foreground">
            <Icon className="size-4" aria-hidden="true" />
          </span>
        </div>
        <h2 className="font-editorial mt-4 text-xl font-semibold text-foreground">{title}</h2>
        <p className="mt-1.5 text-sm leading-relaxed text-muted-foreground">{description}</p>
      </div>
      <span className="mt-5 inline-flex items-center gap-1.5 text-xs font-semibold text-primary">
        Abrir
        <ArrowRight
          className="size-3.5 transition-transform group-hover:translate-x-0.5"
          aria-hidden="true"
        />
      </span>
    </Link>
  );
}
