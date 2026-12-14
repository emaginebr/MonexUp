import * as React from "react";
import { cn } from "../../lib/utils";

/**
 * InputGroup — agrupa Input/Select/Button/InputGroupText em linha, fundindo bordas.
 * Ex.: <InputGroup><InputGroupText>R$</InputGroupText><Input /></InputGroup>
 */
const InputGroup = React.forwardRef<HTMLDivElement, React.HTMLAttributes<HTMLDivElement>>(
  ({ className, ...props }, ref) => (
    <div
      ref={ref}
      className={cn(
        "flex w-full items-stretch",
        "[&>*:not(:first-child)]:-ml-px [&>*:not(:first-child)]:rounded-l-none [&>*:not(:last-child)]:rounded-r-none",
        "[&>*:focus-visible]:relative [&>*:focus-visible]:z-10",
        className
      )}
      {...props}
    />
  )
);
InputGroup.displayName = "InputGroup";

const InputGroupText = React.forwardRef<HTMLSpanElement, React.HTMLAttributes<HTMLSpanElement>>(
  ({ className, ...props }, ref) => (
    <span
      ref={ref}
      className={cn(
        "flex shrink-0 items-center rounded-md border border-input bg-muted px-3 text-sm text-muted-foreground",
        className
      )}
      {...props}
    />
  )
);
InputGroupText.displayName = "InputGroupText";

export { InputGroup, InputGroupText, InputGroupText as InputGroupAddon };
