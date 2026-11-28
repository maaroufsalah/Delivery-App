import type { Metadata } from 'next';
import { getTranslations } from 'next-intl/server';
import { AppearanceForm } from '@/features/settings/appearance-form';
import { IdentityForm } from '@/features/settings/identity-form';
import { getCurrentUser } from '@/lib/api/auth';
import { getAppearanceSettings } from '@/lib/api/features';

export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations('settings.appearance');
  return { title: t('title') };
}

/**
 * Apparence : les préférences du COMPTE (langue, mode) pour tous ; l'apparence de l'ESPACE (position du compte,
 * icônes, style, préréglages) pour qui lit les paramètres — modifiable par l'administrateur (Identité Wimo).
 */
export default async function AppearancePage() {
  const user = await getCurrentUser();
  const company = user?.permissions.includes('settings.read') ? await getAppearanceSettings().catch(() => null) : null;
  return (
    <div className="flex flex-col gap-6">
      {company ? <IdentityForm settings={company} canWrite={user!.roles.includes('SUPER_ADMIN')} /> : null}
      <AppearanceForm />
    </div>
  );
}
