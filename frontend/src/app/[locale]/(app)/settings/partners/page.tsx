import type { Metadata } from 'next';
import { getTranslations } from 'next-intl/server';
import { notFound } from 'next/navigation';
import { PartnersScreen } from '@/features/settings/partners-screen';
import { getCurrentUser } from '@/lib/api/auth';
import { getPartnerAliases, getPartnerCalls, getPartners } from '@/lib/api/features';

export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations('settings.partners');
  return { title: t('title') };
}

/** Paramètres > Partenaires API : partenaires, journal des requêtes, alias d'états. */
export default async function PartnerSettingsPage({
  searchParams,
}: {
  searchParams: Promise<{ partnerId?: string; code?: string; accepted?: string; page?: string }>;
}) {
  const user = await getCurrentUser();
  if (!user?.permissions.includes('settings.read')) notFound();
  const filters = await searchParams;
  const [partners, calls, aliases, t] = await Promise.all([
    getPartners(),
    getPartnerCalls({
      partnerId: filters.partnerId,
      code: filters.code,
      accepted: filters.accepted,
      page: filters.page,
    }),
    getPartnerAliases(),
    getTranslations('settings.partners'),
  ]);
  return (
    <section className="flex flex-col gap-4">
      <div>
        <h2 className="text-lg font-semibold tracking-tight">{t('title')}</h2>
        <p className="text-muted-foreground mt-1 text-sm">{t('subtitle')}</p>
      </div>
      <PartnersScreen
        partners={partners}
        calls={calls}
        aliases={aliases}
        filters={{ partnerId: filters.partnerId, code: filters.code, accepted: filters.accepted }}
        canWrite={user.roles.includes('SUPER_ADMIN')}
      />
    </section>
  );
}
