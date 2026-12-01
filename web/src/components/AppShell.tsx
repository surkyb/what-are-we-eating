import { useState, type ReactNode } from "react";
import { Link, useLocation, useNavigate } from "@tanstack/react-router";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import {
  Bell,
  BookOpen,
  ChefHat,
  CloudSun,
  Compass,
  FileText,
  FolderKanban,
  Home,
  KeyRound,
  LogOut,
  Mail,
  Menu,
  Package,
  BarChart3,
  ShieldCheck,
  UserCircle2,
  Users,
  ClipboardCheck,
  BookUser,
  ChevronDown,
} from "lucide-react";
import { notificacionesQuery } from "@/lib/queries";
import type { PerfilUsuarioDto } from "@/functions/auth.functions";
import { cerrarSesion } from "@/functions/auth.functions";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { Sheet, SheetContent, SheetHeader, SheetTitle, SheetTrigger } from "@/components/ui/sheet";
import { RolPill } from "./StatusPill";
import { SaltarAlContenido } from "./SaltarAlContenido";
import { cn } from "@/lib/utils";
import { toast } from "sonner";
import { leerError } from "@/lib/error-message";

type NavPath =
  | "/"
  | "/recetas"
  | "/sugerencias"
  | "/despensa"
  | "/preparables"
  | "/mis-recetas"
  | "/revision"
  | "/catalogos"
  | "/permisos"
  | "/usuarios"
  | "/documentos"
  | "/directorio"
  | "/correos"
  | "/reportes"
  | "/auditoria"
  | "/notificaciones"
  | "/cuenta";

interface NavItem {
  to: NavPath;
  label: string;
  icon: typeof Home;
}

const ESTANDAR_PRIMARY: NavItem[] = [
  { to: "/", label: "Inicio", icon: Home },
  { to: "/recetas", label: "Explorar", icon: Compass },
  { to: "/sugerencias", label: "Sugerencias", icon: CloudSun },
  { to: "/despensa", label: "Mi despensa", icon: Package },
  { to: "/preparables", label: "Preparables", icon: ChefHat },
  { to: "/mis-recetas", label: "Mis recetas", icon: BookOpen },
];

const ESTANDAR_MORE: NavItem[] = [
  { to: "/permisos", label: "Mis permisos", icon: KeyRound },
  { to: "/documentos", label: "Documentos", icon: FileText },
  { to: "/directorio", label: "Directorio", icon: BookUser },
  { to: "/reportes", label: "Reportes", icon: BarChart3 },
  { to: "/notificaciones", label: "Notificaciones", icon: Bell },
  { to: "/cuenta", label: "Mi cuenta", icon: UserCircle2 },
];

const ADMIN_PRIMARY: NavItem[] = [
  { to: "/", label: "Inicio", icon: Home },
  { to: "/recetas", label: "Explorar", icon: Compass },
  { to: "/sugerencias", label: "Sugerencias", icon: CloudSun },
  { to: "/revision", label: "Revisión", icon: ClipboardCheck },
  { to: "/permisos", label: "Permisos", icon: KeyRound },
];

const ADMIN_MORE: NavItem[] = [
  { to: "/usuarios", label: "Usuarios", icon: Users },
  { to: "/catalogos", label: "Catálogos", icon: FolderKanban },
  { to: "/documentos", label: "Documentos", icon: FileText },
  { to: "/directorio", label: "Directorio", icon: BookUser },
  { to: "/correos", label: "Correos", icon: Mail },
  { to: "/reportes", label: "Reportes", icon: BarChart3 },
  { to: "/auditoria", label: "Auditoría", icon: ShieldCheck },
  { to: "/notificaciones", label: "Notificaciones", icon: Bell },
  { to: "/cuenta", label: "Mi cuenta", icon: UserCircle2 },
];

export function AppShell({ perfil, children }: { perfil: PerfilUsuarioDto; children: ReactNode }) {
  const location = useLocation();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [drawerOpen, setDrawerOpen] = useState(false);
  const [signingOut, setSigningOut] = useState(false);

  const { data: unread } = useQuery({
    ...notificacionesQuery(true),
    staleTime: 30_000,
  });
  const unreadCount = unread?.length ?? 0;

  const isAdmin = perfil.rol === "Administrador";
  const primaryItems = isAdmin ? ADMIN_PRIMARY : ESTANDAR_PRIMARY;
  const moreItems = isAdmin ? ADMIN_MORE : ESTANDAR_MORE;
  const mobileDock = primaryItems.slice(0, 4);

  const isActive = (to: NavPath) =>
    to === "/"
      ? location.pathname === "/"
      : location.pathname === to || location.pathname.startsWith(`${to}/`);

  async function handleSignOut() {
    setSigningOut(true);
    try {
      await queryClient.cancelQueries();
      await cerrarSesion();
      queryClient.clear();
      await navigate({ to: "/ingresar", replace: true, search: {} });
    } catch (err) {
      toast.error(leerError(err, "No se pudo cerrar la sesión."));
      setSigningOut(false);
    }
  }

  return (
    <div className="min-h-screen bg-background pb-24 xl:pb-12">
      <SaltarAlContenido />
      <header className="glass-nav sticky top-0 z-40">
        <div className="mx-auto flex h-16 max-w-7xl items-center justify-between gap-3 px-4 sm:px-6 lg:px-8">
          <Link to="/" className="flex shrink-0 items-center gap-2.5">
            <span className="flex size-8 items-center justify-center rounded-xl bg-primary text-primary-foreground shadow-xs">
              <ChefHat className="size-4" aria-hidden="true" />
            </span>
            <span className="font-editorial text-lg font-semibold tracking-tight text-foreground">
              What Are We Eating
            </span>
          </Link>

          <nav aria-label="Principal" className="hidden items-center gap-1 xl:flex">
            {primaryItems.map((item) => {
              const active = isActive(item.to);
              return (
                <Link
                  key={item.to}
                  to={item.to}
                  className={cn(
                    "rounded-xl px-2.5 py-1.5 text-sm font-medium whitespace-nowrap transition-colors",
                    active
                      ? "bg-charcoal text-charcoal-foreground"
                      : "text-foreground/80 hover:bg-secondary hover:text-foreground",
                  )}
                >
                  {item.label}
                </Link>
              );
            })}

            <DropdownMenu>
              <DropdownMenuTrigger asChild>
                <Button variant="tertiary" size="sm" className="gap-1">
                  Más
                  <ChevronDown className="size-3.5" aria-hidden="true" />
                </Button>
              </DropdownMenuTrigger>
              <DropdownMenuContent align="end" className="glass-surface w-56 rounded-2xl p-1.5">
                <DropdownMenuLabel className="text-xs font-medium text-muted-foreground">
                  Gestión y cuenta
                </DropdownMenuLabel>
                <DropdownMenuSeparator />
                {moreItems.map((item) => {
                  const Icon = item.icon;
                  return (
                    <DropdownMenuItem key={item.to} asChild className="rounded-xl">
                      <Link to={item.to} className="flex items-center gap-2.5">
                        <Icon className="size-4 text-muted-foreground" aria-hidden="true" />
                        <span>{item.label}</span>
                      </Link>
                    </DropdownMenuItem>
                  );
                })}
              </DropdownMenuContent>
            </DropdownMenu>
          </nav>

          <div className="flex items-center gap-2">
            <Button
              asChild
              variant="glass"
              size="icon"
              aria-label={
                unreadCount > 0 ? `Notificaciones, ${unreadCount} sin leer` : "Notificaciones"
              }
              className="relative"
            >
              <Link to="/notificaciones">
                <Bell className="size-4" aria-hidden="true" />
                {unreadCount > 0 && (
                  <span className="absolute -top-0.5 -right-0.5 flex size-4 items-center justify-center rounded-full bg-primary text-[10px] font-bold text-primary-foreground">
                    {unreadCount > 9 ? "9+" : unreadCount}
                  </span>
                )}
              </Link>
            </Button>

            <div className="hidden items-center gap-2.5 sm:flex">
              <Link
                to="/cuenta"
                className="flex items-center gap-2 rounded-full border border-border bg-card/80 px-2.5 py-1.5 text-sm font-medium text-foreground transition-colors hover:border-primary/40"
              >
                <span className="max-w-24 truncate">{perfil.nombre}</span>
                <RolPill rol={perfil.rol} />
              </Link>
              <Button
                type="button"
                variant="glass"
                size="icon"
                aria-label="Cerrar sesión"
                disabled={signingOut}
                onClick={handleSignOut}
              >
                <LogOut className="size-4" aria-hidden="true" />
              </Button>
            </div>

            <Sheet open={drawerOpen} onOpenChange={setDrawerOpen}>
              <SheetTrigger asChild>
                <Button variant="glass" size="icon" aria-label="Abrir menú" className="xl:hidden">
                  <Menu className="size-4" aria-hidden="true" />
                </Button>
              </SheetTrigger>
              <SheetContent side="right" className="flex w-80 flex-col bg-background p-0">
                <SheetHeader className="border-b border-border px-5 py-4 text-left">
                  <SheetTitle className="font-editorial text-xl">What Are We Eating</SheetTitle>
                  <div className="mt-1 flex items-center gap-2 text-xs text-muted-foreground">
                    <span className="truncate font-medium text-foreground">{perfil.nombre}</span>
                    <RolPill rol={perfil.rol} />
                  </div>
                </SheetHeader>
                <nav aria-label="Menú completo" className="flex flex-col gap-1 overflow-y-auto p-3">
                  {[...primaryItems, ...moreItems].map((item) => {
                    const Icon = item.icon;
                    const active = isActive(item.to);
                    return (
                      <Link
                        key={item.to}
                        to={item.to}
                        onClick={() => setDrawerOpen(false)}
                        className={cn(
                          "flex items-center gap-3 rounded-xl px-3.5 py-2.5 text-sm font-medium transition-colors",
                          active
                            ? "bg-charcoal text-charcoal-foreground"
                            : "text-foreground hover:bg-secondary",
                        )}
                      >
                        <Icon className="size-4 shrink-0" aria-hidden="true" />
                        <span>{item.label}</span>
                      </Link>
                    );
                  })}
                  <div className="mt-3 border-t border-border pt-3">
                    <Button
                      type="button"
                      variant="glass"
                      className="w-full justify-start"
                      disabled={signingOut}
                      onClick={handleSignOut}
                    >
                      <LogOut className="size-4" aria-hidden="true" />
                      Cerrar sesión
                    </Button>
                  </div>
                </nav>
              </SheetContent>
            </Sheet>
          </div>
        </div>
      </header>

      <main
        id="contenido"
        tabIndex={-1}
        className="mx-auto max-w-7xl px-4 py-7 outline-none sm:px-6 lg:px-8"
      >
        {children}
      </main>

      <nav
        aria-label="Navegación rápida móvil"
        className="glass-surface fixed inset-x-3 bottom-3 z-40 flex items-center justify-around rounded-2xl px-2 py-1.5 xl:hidden"
      >
        {mobileDock.map((item) => {
          const Icon = item.icon;
          const active = isActive(item.to);
          return (
            <Link
              key={item.to}
              to={item.to}
              className={cn(
                "flex flex-1 flex-col items-center gap-0.5 rounded-xl py-1.5 text-[11px] font-medium transition-colors",
                active
                  ? "bg-charcoal text-charcoal-foreground"
                  : "text-muted-foreground hover:text-foreground",
              )}
            >
              <Icon className="size-4" aria-hidden="true" />
              <span className="truncate">{item.label}</span>
            </Link>
          );
        })}
      </nav>
    </div>
  );
}
