'use client';

import { isPathEnabled } from '@delivery/shared';
import { useEffect } from 'react';
import { usePathname, useRouter } from '@/i18n/navigation';
import { useFeatures } from '@/lib/features';

/** Une page d'une fonctionnalité cachée renvoie au tableau de bord de l'espace (aucune donnée n'est touchée). */
export function FeatureRouteGuard({ home }: { home: string }) {
  const pathname = usePathname();
  const router = useRouter();
  const flags = useFeatures();
  const hidden = !isPathEnabled(flags, pathname);
  useEffect(() => {
    if (hidden) router.replace(home);
  }, [hidden, home, router]);
  return null;
}
