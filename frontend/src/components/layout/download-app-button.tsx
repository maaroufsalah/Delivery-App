import { Download } from 'lucide-react';
import { AppIcon } from '@/components/icons/app-icon';
import { buttonVariants } from '@/components/ui/button';
import { cn } from '@/lib/utils';

/**
 * « Télécharger l'application » — le lien fixe de l'APK, lu dans le paramètre « Lien de l'application mobile »
 * (Paramètres > Apparence). Sans lien, rien n'est affiché.
 */
export function DownloadAppButton({ url, label, className }: { url?: string | null; label: string; className?: string }) {
  if (!url) return null;
  return (
    <a href={url} data-download-app className={cn(buttonVariants({ variant: 'outline' }), 'w-full gap-2', className)}>
      <AppIcon icon={Download} className="size-4" aria-hidden />
      {label}
    </a>
  );
}
