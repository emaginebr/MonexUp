import * as React from "react";
import { Slot } from "@radix-ui/react-slot";
import { Menu as MenuIcon, X } from "lucide-react";
import { useTranslation } from "react-i18next";
import { cn } from "../../lib/utils";

/**
 * Navbar responsiva (estado local). Uso:
 * <Navbar expand="lg" variant="dark">
 *   <NavbarBrand asChild><Link to="/"><img/></Link></NavbarBrand>
 *   <NavbarToggle />
 *   <NavbarCollapse><NavbarNav className="me-auto"><NavLink asChild active><Link/></NavLink></NavbarNav>
 *     ...menu do usuario/idioma com DropdownMenu...</NavbarCollapse>
 * </Navbar>
 * Abaixo do breakpoint `expand` o Collapse vira painel vertical controlado pelo Toggle.
 */
type NavbarExpand = "sm" | "md" | "lg" | "xl";
type NavbarVariant = "dark" | "light";

interface NavbarContextValue {
  open: boolean;
  setOpen: React.Dispatch<React.SetStateAction<boolean>>;
  collapseId: string;
  expand: NavbarExpand;
  variant: NavbarVariant;
}

const NavbarContext = React.createContext<NavbarContextValue | null>(null);

const useNavbar = (): NavbarContextValue => {
  const ctx = React.useContext(NavbarContext);
  if (!ctx) {
    throw new Error("Componentes de Navbar devem ser usados dentro de <Navbar>.");
  }
  return ctx;
};

const expandClasses: Record<NavbarExpand, { toggle: string; collapse: string; nav: string }> = {
  sm: { toggle: "sm:hidden", collapse: "sm:flex sm:basis-auto sm:grow sm:flex-row sm:items-center sm:gap-2", nav: "sm:flex-row sm:items-center" },
  md: { toggle: "md:hidden", collapse: "md:flex md:basis-auto md:grow md:flex-row md:items-center md:gap-2", nav: "md:flex-row md:items-center" },
  lg: { toggle: "lg:hidden", collapse: "lg:flex lg:basis-auto lg:grow lg:flex-row lg:items-center lg:gap-2", nav: "lg:flex-row lg:items-center" },
  xl: { toggle: "xl:hidden", collapse: "xl:flex xl:basis-auto xl:grow xl:flex-row xl:items-center xl:gap-2", nav: "xl:flex-row xl:items-center" },
};

export interface NavbarProps extends React.HTMLAttributes<HTMLElement> {
  expand?: NavbarExpand;
  variant?: NavbarVariant;
  /** Limita/centraliza o conteudo (padrao: true). */
  contained?: boolean;
}

const Navbar = React.forwardRef<HTMLElement, NavbarProps>(
  ({ className, children, expand = "lg", variant = "dark", contained = true, ...props }, ref) => {
    const [open, setOpen] = React.useState(false);
    const collapseId = React.useId();
    const value = React.useMemo(
      () => ({ open, setOpen, collapseId, expand, variant }),
      [open, collapseId, expand, variant]
    );
    return (
      <NavbarContext.Provider value={value}>
        <nav
          ref={ref}
          className={cn(
            "relative w-full py-3 shadow-sm",
            variant === "dark"
              ? "bg-graphite-900 text-white/85"
              : "border-b border-mnx-border-subtle bg-surface-canvas text-content-primary",
            className
          )}
          {...props}
        >
          <div
            className={cn(
              "flex flex-wrap items-center justify-between gap-2",
              contained && "mx-auto w-full max-w-container px-shell"
            )}
          >
            {children}
          </div>
        </nav>
      </NavbarContext.Provider>
    );
  }
);
Navbar.displayName = "Navbar";

export interface NavbarBrandProps extends React.AnchorHTMLAttributes<HTMLAnchorElement> {
  asChild?: boolean;
}

const NavbarBrand = React.forwardRef<HTMLAnchorElement, NavbarBrandProps>(
  ({ className, asChild = false, ...props }, ref) => {
    const Comp = asChild ? Slot : "a";
    return (
      <Comp
        ref={ref}
        className={cn("flex items-center gap-2 text-xl font-bold no-underline", className)}
        {...props}
      />
    );
  }
);
NavbarBrand.displayName = "NavbarBrand";

const NavbarToggle = React.forwardRef<HTMLButtonElement, React.ButtonHTMLAttributes<HTMLButtonElement>>(
  ({ className, onClick, children, ...props }, ref) => {
    const { t } = useTranslation();
    const { open, setOpen, collapseId, expand } = useNavbar();
    return (
      <button
        ref={ref}
        type="button"
        aria-expanded={open}
        aria-controls={collapseId}
        aria-label={t("navbar_toggle", "Toggle navigation")}
        onClick={(event) => {
          onClick?.(event);
          setOpen((prev) => !prev);
        }}
        className={cn(
          "inline-flex size-10 items-center justify-center rounded-md border border-current/30 transition-colors hover:bg-white/10 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/60",
          expandClasses[expand].toggle,
          className
        )}
        {...props}
      >
        {children ?? (open ? <X className="size-5" aria-hidden="true" /> : <MenuIcon className="size-5" aria-hidden="true" />)}
      </button>
    );
  }
);
NavbarToggle.displayName = "NavbarToggle";

const NavbarCollapse = React.forwardRef<HTMLDivElement, React.HTMLAttributes<HTMLDivElement>>(
  ({ className, ...props }, ref) => {
    const { open, collapseId, expand } = useNavbar();
    return (
      <div
        ref={ref}
        id={collapseId}
        className={cn(
          "basis-full flex-col gap-1",
          open ? "flex" : "hidden",
          expandClasses[expand].collapse,
          className
        )}
        {...props}
      />
    );
  }
);
NavbarCollapse.displayName = "NavbarCollapse";

const NavbarNav = React.forwardRef<HTMLUListElement, React.HTMLAttributes<HTMLUListElement>>(
  ({ className, ...props }, ref) => {
    const { expand } = useNavbar();
    return (
      <ul
        ref={ref}
        className={cn("m-0 flex list-none flex-col gap-1 p-0", expandClasses[expand].nav, className)}
        {...props}
      />
    );
  }
);
NavbarNav.displayName = "NavbarNav";

export interface NavLinkProps extends React.AnchorHTMLAttributes<HTMLAnchorElement> {
  /** Usa o filho como elemento (ex.: `<Link>` do react-router). */
  asChild?: boolean;
  active?: boolean;
}

const NavLink = React.forwardRef<HTMLAnchorElement, NavLinkProps>(
  ({ className, asChild = false, active = false, ...props }, ref) => {
    const Comp = asChild ? Slot : "a";
    return (
      <Comp
        ref={ref}
        aria-current={active ? "page" : undefined}
        className={cn(
          "inline-flex items-center gap-1.5 whitespace-nowrap rounded-md px-3 py-2 text-sm font-medium no-underline transition-colors duration-fast",
          "text-inherit hover:text-orange-300 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/60",
          active && "text-white",
          className
        )}
        {...props}
      />
    );
  }
);
NavLink.displayName = "NavLink";

export { Navbar, NavbarBrand, NavbarToggle, NavbarCollapse, NavbarNav, NavLink };
