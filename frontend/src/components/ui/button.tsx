import * as React from 'react';
import { cva, type VariantProps } from 'class-variance-authority';
import { cn } from '@/lib/utils';
import { Slot } from 'radix-ui';
import { wimoIconOf } from '@delivery/shared';
import { AppIcon } from '@/components/icons/app-icon';

const buttonVariants = cva(
  "inline-flex shrink-0 items-center justify-center gap-2 rounded-md text-sm font-medium whitespace-nowrap transition-all outline-none focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50 disabled:pointer-events-none disabled:opacity-50 aria-invalid:border-destructive aria-invalid:ring-destructive/20 dark:aria-invalid:ring-destructive/40 [&_svg]:pointer-events-none [&_svg]:shrink-0 [&_svg:not([class*='size-'])]:size-4",
  {
    variants: {
      variant: {
        default: 'bg-primary text-primary-foreground hover:bg-primary/90',
        destructive:
          'bg-destructive text-white hover:bg-destructive/90 focus-visible:ring-destructive/20 dark:bg-destructive/60 dark:focus-visible:ring-destructive/40',
        outline:
          'border bg-background shadow-xs hover:bg-accent hover:text-accent-foreground dark:border-input dark:bg-input/30 dark:hover:bg-input/50',
        secondary: 'bg-secondary text-secondary-foreground hover:bg-secondary/80',
        ghost: 'hover:bg-accent hover:text-accent-foreground dark:hover:bg-accent/50',
        link: 'text-primary underline-offset-4 hover:underline',
      },
      size: {
        default: 'h-9 px-4 py-2 has-[>svg]:px-3',
        xs: "h-6 gap-1 rounded-md px-2 text-xs has-[>svg]:px-1.5 [&_svg:not([class*='size-'])]:size-3",
        sm: 'h-8 gap-1.5 rounded-md px-3 has-[>svg]:px-2.5',
        lg: 'h-10 rounded-md px-6 has-[>svg]:px-4',
        icon: 'size-9',
        'icon-xs': "size-6 rounded-md [&_svg:not([class*='size-'])]:size-3",
        'icon-sm': 'size-8',
        'icon-lg': 'size-10',
      },
    },
    defaultVariants: {
      variant: 'default',
      size: 'default',
    },
  },
);

type IconElement = React.ReactElement<{ className?: string; children?: React.ReactNode }>;

/**
 * Les icônes des BOUTONS D'ACTION suivent le jeu de l'espace (Identité Wimo, point 2) : une icône Lucide posée
 * directement dans le bouton (ou dans son enfant `asChild`) passe par `AppIcon`, sans toucher aux écrans.
 */
function withAppIcons(children: React.ReactNode, depth = 0): React.ReactNode {
  return React.Children.map(children, (child) => {
    if (!React.isValidElement(child)) return child;
    const element = child as IconElement;
    const type = element.type as { displayName?: string };
    const name = typeof type === 'object' || typeof type === 'function' ? type.displayName : undefined;
    if (name && wimoIconOf(name)) {
      return (
        <AppIcon name={name} className={element.props.className} aria-hidden>
          {element}
        </AppIcon>
      );
    }
    if (depth === 0 && element.props.children !== undefined && typeof element.type !== 'string') {
      return React.cloneElement(element, undefined, withAppIcons(element.props.children, depth + 1));
    }
    return child;
  });
}

function Button({
  children,
  className,
  variant = 'default',
  size = 'default',
  asChild = false,
  ...props
}: React.ComponentProps<'button'> &
  VariantProps<typeof buttonVariants> & {
    asChild?: boolean;
  }) {
  const Comp = asChild ? Slot.Root : 'button';

  return (
    <Comp
      data-slot="button"
      data-variant={variant}
      data-size={size}
      className={cn(buttonVariants({ variant, size, className }))}
      {...props}
    >
      {asChild
        ? // `Slot` veut UN enfant : on garde l'élément, seules ses icônes passent par le jeu de l'espace.
          React.isValidElement(children)
          ? React.cloneElement(children as IconElement, undefined, withAppIcons((children as IconElement).props.children, 1))
          : children
        : withAppIcons(children, 1)}
    </Comp>
  );
}

export { Button, buttonVariants };
