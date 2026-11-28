import type { Metadata } from 'next';
import { getTranslations } from 'next-intl/server';
import { notFound } from 'next/navigation';
import { FeaturesForm } from '@/features/settings/features-form';
import { getCurrentUser } from '@/lib/api/auth';
import { getFeatureSettings } from '@/lib/api/features';

export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations('settings.features');
  return { title: t('title') };
}

/** Paramètres > Fonctionnalités — réservé à l'administrateur (l'API refuse l'écriture aux autres). */
export default async function FeatureSettingsPage() {
  const user = await getCurrentUser();
  if (!user?.permissions.includes('settings.read')) notFound();
  const [settings, t] = await Promise.all([
    getFeatureSettings(),
    getTranslations('settings.features'),
  ]);
  return (
    <section className="flex flex-col gap-4">
      <div>
        <h2 className="text-lg font-semibold tracking-tight">{t('title')}</h2>
        <p className="text-muted-foreground mt-1 text-sm">{t('subtitle')}</p>
      </div>
      <FeaturesForm settings={settings} canWrite={user.roles.includes('SUPER_ADMIN')} />
    </section>
  );
}
