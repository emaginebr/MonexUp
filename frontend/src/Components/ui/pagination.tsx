import * as React from "react";
import { ChevronLeft, ChevronRight } from "lucide-react";
import { useTranslation } from "react-i18next";
import { cn } from "../../lib/utils";

/** Pagination — <nav aria-label> + <ul>. Compor com PaginationItem + PaginationButton. */
const Pagination = ({ className, children, ...props }: React.HTMLAttributes<HTMLElement>) => {
  const { t } = useTranslation();
  return (
    <nav aria-label={t("pagination_label", "Pagination")} className={cn("flex", className)} {...props}>
      <ul className="m-0 flex list-none flex-wrap items-center gap-1 p-0">{children}</ul>
    </nav>
  );
};

const PaginationItem = ({ className, ...props }: React.LiHTMLAttributes<HTMLLIElement>) => (
  <li className={cn("list-none", className)} {...props} />
);

export interface PaginationButtonProps extends React.ButtonHTMLAttributes<HTMLButtonElement> {
  /** Pagina atual: aplica estilo e `aria-current="page"`. */
  active?: boolean;
}

const PaginationButton = React.forwardRef<HTMLButtonElement, PaginationButtonProps>(
  ({ className, active = false, disabled, type = "button", ...props }, ref) => (
    <button
      ref={ref}
      type={type}
      disabled={disabled}
      aria-current={active ? "page" : undefined}
      className={cn(
        "inline-flex h-10 min-w-10 items-center justify-center gap-1 rounded-md border border-mnx-border-default bg-background px-3 text-sm font-medium text-content-primary transition-colors duration-fast",
        "hover:bg-muted focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/50",
        "disabled:pointer-events-none disabled:opacity-50",
        active && "border-orange-500 bg-orange-500 text-white shadow-glow-sm hover:bg-orange-600",
        className
      )}
      {...props}
    />
  )
);
PaginationButton.displayName = "PaginationButton";

const PaginationPrev = React.forwardRef<HTMLButtonElement, PaginationButtonProps>(
  ({ children, ...props }, ref) => {
    const { t } = useTranslation();
    return (
      <PaginationButton ref={ref} aria-label={t("pagination_prev", "Previous page")} {...props}>
        {children ?? <ChevronLeft className="size-4" aria-hidden="true" />}
      </PaginationButton>
    );
  }
);
PaginationPrev.displayName = "PaginationPrev";

const PaginationNext = React.forwardRef<HTMLButtonElement, PaginationButtonProps>(
  ({ children, ...props }, ref) => {
    const { t } = useTranslation();
    return (
      <PaginationButton ref={ref} aria-label={t("pagination_next", "Next page")} {...props}>
        {children ?? <ChevronRight className="size-4" aria-hidden="true" />}
      </PaginationButton>
    );
  }
);
PaginationNext.displayName = "PaginationNext";

export { Pagination, PaginationItem, PaginationButton, PaginationPrev, PaginationNext };
