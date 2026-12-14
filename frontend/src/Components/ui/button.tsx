import * as React from "react";
import { Slot } from "@radix-ui/react-slot";
import { cva, type VariantProps } from "class-variance-authority";
import { cn } from "../../lib/utils";

/**
 * Button — shadcn-style primitive bound to MonexUp semantic tokens.
 *
 * Variantes originais (home): `default`, `outline`, `outlineDark`, `ghost`, `link`.
 * Variantes equivalentes ao Bootstrap: `primary` (= default), `secondary`, `success`,
 * `destructive` (`danger` e alias), `warning`, `info`, `light`, `dark` e `outline-*`.
 */
const buttonVariants = cva(
  "inline-flex items-center justify-center gap-2 whitespace-nowrap rounded-md text-sm font-semibold transition-colors duration-normal ease-standard focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/50 focus-visible:ring-offset-2 disabled:pointer-events-none disabled:opacity-50",
  {
    variants: {
      variant: {
        default:
          "cta-primary bg-orange-500 text-white hover:bg-orange-600 shadow-glow-md",
        primary:
          "cta-primary bg-orange-500 text-white hover:bg-orange-600 shadow-glow-md",
        secondary:
          "border border-mnx-border-default bg-secondary text-secondary-foreground hover:bg-graphite-100",
        success: "bg-success text-success-foreground hover:bg-success/90",
        destructive: "bg-destructive text-destructive-foreground hover:bg-destructive/90",
        danger: "bg-destructive text-destructive-foreground hover:bg-destructive/90",
        warning: "bg-warning text-warning-foreground hover:bg-warning/90",
        info: "bg-info text-info-foreground hover:bg-info/90",
        light: "bg-mnx-neutral-100 text-graphite-900 hover:bg-mnx-neutral-200",
        dark: "bg-graphite-900 text-white hover:bg-graphite-800",
        outline:
          "border border-graphite-900 text-graphite-900 hover:bg-graphite-900 hover:text-white",
        outlineDark:
          "border border-white/30 text-mnx-neutral-50 hover:border-white/60 hover:bg-white/5",
        "outline-primary":
          "border border-orange-500 text-orange-600 hover:bg-orange-500 hover:text-white",
        "outline-secondary":
          "border border-mnx-border-default text-content-secondary hover:bg-secondary hover:text-content-primary",
        "outline-success":
          "border border-success text-success hover:bg-success hover:text-success-foreground",
        "outline-danger":
          "border border-destructive text-destructive hover:bg-destructive hover:text-destructive-foreground",
        "outline-warning":
          "border border-warning text-warning hover:bg-warning hover:text-warning-foreground",
        "outline-info":
          "border border-info text-info hover:bg-info hover:text-info-foreground",
        "outline-light":
          "border border-mnx-neutral-200 text-mnx-neutral-100 hover:bg-mnx-neutral-100 hover:text-graphite-900",
        "outline-dark":
          "border border-graphite-900 text-graphite-900 hover:bg-graphite-900 hover:text-white",
        ghost: "text-graphite-100 hover:bg-white/5 hover:text-white",
        link: "text-orange-600 hover:text-orange-700 underline-offset-4 hover:underline",
      },
      size: {
        default: "h-12 px-6",
        xs: "h-8 px-3 text-xs",
        sm: "h-10 px-4 text-sm",
        md: "h-11 px-5 text-sm",
        lg: "h-14 px-8 text-base",
        icon: "h-10 w-10",
      },
    },
    defaultVariants: {
      variant: "default",
      size: "default",
    },
  }
);

export interface ButtonProps
  extends React.ButtonHTMLAttributes<HTMLButtonElement>,
    VariantProps<typeof buttonVariants> {
  asChild?: boolean;
}

const Button = React.forwardRef<HTMLButtonElement, ButtonProps>(
  ({ className, variant, size, asChild = false, ...props }, ref) => {
    const Comp = asChild ? Slot : "button";
    return (
      <Comp
        ref={ref}
        className={cn(buttonVariants({ variant, size }), className)}
        {...props}
      />
    );
  }
);
Button.displayName = "Button";

export { Button, buttonVariants };
