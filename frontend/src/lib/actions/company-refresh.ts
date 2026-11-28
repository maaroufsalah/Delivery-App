'use server';

import type { CompanySettings } from '@delivery/shared';
import { getCompanySettings } from '@/lib/api/settings';

/** Les réglages publics de la société, relus par le navigateur (fonctionnalités, libellés, apparence). */
export async function refreshCompanySettingsAction(): Promise<CompanySettings | null> {
  try {
    return await getCompanySettings();
  } catch {
    return null;
  }
}
