'use client';

import { type FeatureFlags, type FeatureKey, isFeatureEnabled } from '@delivery/shared';
import { useCompanySettings } from '@/components/theme/company-settings-provider';

/** Les interrupteurs de la société, lus dans `GET /public/company` (champ `features`). */
export function useFeatures(): FeatureFlags {
  return useCompanySettings().settings.features ?? {};
}

/** Cette fonctionnalité est-elle affichée ? Une clé absente vaut « oui ». */
export function useFeature(key: FeatureKey): boolean {
  return isFeatureEnabled(useFeatures(), key);
}
