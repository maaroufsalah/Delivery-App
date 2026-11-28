import type { Metadata } from 'next';
import { getTranslations } from 'next-intl/server';
import { notFound } from 'next/navigation';
import { type LabelRow, LabelsScreen } from '@/features/settings/labels-screen';
import { getCurrentUser } from '@/lib/api/auth';
import { getAppearanceSettings } from '@/lib/api/features';
import ar from '../../../../../../messages/ar.json';
import en from '../../../../../../messages/en.json';
import fr from '../../../../../../messages/fr.json';

export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations('settings.labels');
  return { title: t('title') };
}

type Tree = { [key: string]: string | Tree };

/** Les textes personnalisables : menu, titres de pages, modules, onglets, statuts (Identité Wimo, point 3). */
const GROUPS: { group: string; match: (key: string) => boolean }[] = [
  { group: 'menu', match: (k) => k.startsWith('nav.') || k.startsWith('merchantNav.') || k.startsWith('courier.nav.') },
  { group: 'statuses', match: (k) => /^(status|routeStatus|noteStatus|financialStatus|statusGroup)\./.test(k) },
  { group: 'modules', match: (k) => k.startsWith('settings.tabs.') || k.startsWith('settings.features.items.') && k.endsWith('.label') },
  { group: 'titles', match: (k) => /^[a-zA-Z]+(\.[a-zA-Z]+){0,2}\.title$/.test(k) },
];

function flatten(node: Tree, prefix = '', out: Record<string, string> = {}): Record<string, string> {
  for (const [key, value] of Object.entries(node)) {
    const path = prefix ? `${prefix}.${key}` : key;
    if (typeof value === 'string') out[path] = value;
    else flatten(value, path, out);
  }
  return out;
}

export default async function LabelSettingsPage() {
  const user = await getCurrentUser();
  if (!user?.permissions.includes('settings.read')) notFound();
  const [settings, t] = await Promise.all([getAppearanceSettings(), getTranslations('settings.labels')]);
  const catalogues = { fr: flatten(fr as Tree), ar: flatten(ar as Tree), en: flatten(en as Tree) };
  const rows: LabelRow[] = [];
  for (const [key, value] of Object.entries(catalogues.fr)) {
    const group = GROUPS.find((g) => g.match(key))?.group;
    if (!group || value.includes('{')) continue;
    rows.push({ key, group, defaults: { fr: value, ar: catalogues.ar[key] ?? value, en: catalogues.en[key] ?? value } });
  }
  return (
    <section className="flex flex-col gap-4">
      <div>
        <h2 className="text-lg font-semibold tracking-tight">{t('title')}</h2>
        <p className="text-muted-foreground mt-1 text-sm">{t('subtitle')}</p>
      </div>
      <LabelsScreen rows={rows} initial={settings.labels as Record<string, Record<string, string>>} canWrite={user.roles.includes('SUPER_ADMIN')} />
    </section>
  );
}
