'use client';

import type { FeatureKey } from '@delivery/shared';
import type { ReactNode } from 'react';
import { useFeature } from '@/lib/features';

/**
 * N'affiche ses enfants que si la fonctionnalité est activée (Paramètres > Fonctionnalités). Ne touche qu'à
 * l'affichage : les montants et calculs restent ceux de l'API, quelle que soit la configuration.
 */
export function Feature({
  name,
  children,
  fallback = null,
}: {
  name: FeatureKey;
  children: ReactNode;
  fallback?: ReactNode;
}) {
  return useFeature(name) ? children : fallback;
}
