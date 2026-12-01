import * as React from "react";
import { Slot } from "@radix-ui/react-slot";
import { cva, type VariantProps } from "class-variance-authority";

import { cn } from "@/lib/utils";

const buttonVariants = cva(
  "inline-flex items-center justify-center gap-2 whitespace-nowrap rounded-xl text-sm font-medium cursor-pointer transition-all duration-200 active:scale-[0.98] focus-visible:outline-hidden focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background disabled:pointer-events-none disabled:opacity-50 disabled:cursor-not-allowed [&_svg]:pointer-events-none [&_svg]:size-4 [&_svg]:shrink-0",
  {
    variants: {
      variant: {
        default:
          "bg-primary text-primary-foreground shadow-button-primary hover:bg-primary/92 hover:shadow-button-primary-hover",
        glass:
          "bg-card/70 text-foreground backdrop-blur-xl border border-foreground/12 shadow-button-glass hover:bg-card/90 hover:border-foreground/22",
        glassDark:
          "bg-charcoal/55 text-charcoal-foreground backdrop-blur-xl border border-charcoal-foreground/20 shadow-button-glass-dark hover:bg-charcoal/75 hover:border-charcoal-foreground/35",
        tertiary: "text-foreground/80 hover:text-foreground hover:bg-foreground/6",
        lime: "bg-lime text-lime-foreground shadow-xs hover:bg-lime/90 font-semibold",
        destructive: "bg-destructive text-destructive-foreground shadow-xs hover:bg-destructive/90",
        outline:
          "border border-border bg-card/85 text-foreground shadow-xs hover:bg-secondary hover:border-foreground/25",
        secondary: "bg-secondary text-secondary-foreground shadow-xs hover:bg-secondary/80",
        ghost: "text-foreground/85 hover:bg-secondary hover:text-foreground",
        link: "text-primary underline-offset-4 hover:underline",
      },
      size: {
        default: "h-10 px-4 py-2 pointer-coarse:min-h-11",
        sm: "h-9 rounded-lg px-3 text-xs pointer-coarse:min-h-11",
        lg: "h-12 rounded-xl px-6 text-base",
        icon: "h-10 w-10 rounded-full pointer-coarse:min-h-11 pointer-coarse:min-w-11",
      },
    },
    defaultVariants: {
      variant: "default",
      size: "default",
    },
  },
);

export interface ButtonProps
  extends React.ButtonHTMLAttributes<HTMLButtonElement>, VariantProps<typeof buttonVariants> {
  asChild?: boolean;
}

const Button = React.forwardRef<HTMLButtonElement, ButtonProps>(
  ({ className, variant, size, asChild = false, ...props }, ref) => {
    const Comp = asChild ? Slot : "button";
    return (
      <Comp className={cn(buttonVariants({ variant, size, className }))} ref={ref} {...props} />
    );
  },
);
Button.displayName = "Button";

export { Button, buttonVariants };
