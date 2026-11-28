/**
 * FONCTIONNALITÉS PARAMÉTRABLES — chantier « Configuration Wimo ».
 *
 * L'administrateur cache une fonctionnalité (Paramètres > Fonctionnalités) : elle disparaît du menu, des pages,
 * des boutons, colonnes, champs et tuiles, sur le web et le mobile (lus dans `GET /public/company`, champ
 * `features`, sans nouvel APK). L'API refuse ses écritures (404) et garde ses lectures.
 *
 * RÈGLE D'ARGENT : un interrupteur ne change que l'affichage et la saisie, jamais un calcul. Une donnée existante
 * d'une fonctionnalité cachée (un chèque, un client Pro…) reste comptée partout. Le catalogue fait foi côté API
 * (`FeatureCatalog.cs`) ; cette liste doit rester alignée.
 */
export const FEATURE_KEYS = [
  'proClients',
  'codPayouts',
  'vat',
  'bl',
  'cartons',
  'exchanges',
  'excelImports',
  'returnHandovers',
  'returnSlips',
  'courierSalary',
  'courierStock',
  'pettyCash',
  'cheques',
  'transferOrders',
  'warehouse',
  'claims',
  'announcements',
  'providers',
] as const;

export type FeatureKey = (typeof FEATURE_KEYS)[number];

/** `{ clé: activée }` ; une clé absente vaut « activée » (profil Complet, API plus ancienne). */
export type FeatureFlags = Partial<Record<FeatureKey, boolean>>;

export const FEATURE_GROUPS = [
  'clients',
  'operations',
  'returns',
  'couriers',
  'finance',
  'warehouse',
  'engagement',
  'integrations',
] as const;
export type FeatureGroup = (typeof FEATURE_GROUPS)[number];

export function isFeatureEnabled(flags: FeatureFlags | null | undefined, key: FeatureKey): boolean {
  return flags?.[key] !== false;
}

/**
 * Les écrans de chaque fonctionnalité, par préfixe de chemin (sans la locale) : back-office, espace vendeur et
 * espace livreur web. Un chemin caché redirige vers le tableau de bord ; une entrée de menu qui y mène disparaît.
 */
export const FEATURE_ROUTES: Readonly<Record<FeatureKey, readonly string[]>> = {
  proClients: ['/invoices-pro'],
  codPayouts: ['/cod-payouts'],
  vat: [],
  bl: ['/returns/bl'],
  cartons: [],
  exchanges: ['/exchanges'],
  excelImports: ['/parcels/import'],
  returnHandovers: ['/returns/handovers'],
  returnSlips: ['/returns/slips', '/returns/pending/slips'],
  courierSalary: [],
  courierStock: ['/courier-stock'],
  pettyCash: ['/petty-cash', '/me/petty-cash'],
  cheques: ['/cheques'],
  transferOrders: ['/transfer-orders'],
  warehouse: ['/products', '/stock', '/storage', '/orders', '/storage-requests'],
  claims: ['/claims', '/me/claims', '/settings/claims'],
  announcements: ['/news', '/feed', '/me/news'],
  providers: ['/settings/providers'],
};

function matches(path: string, prefix: string): boolean {
  return path === prefix || path.startsWith(`${prefix}/`);
}

/** La fonctionnalité qui possède ce chemin (`/fr/cheques/12` ou `/cheques/12`), sinon `null`. */
export function featureOfPath(
  path: string,
  locales: readonly string[] = ['fr', 'ar', 'en'],
): FeatureKey | null {
  const clean = path.split(/[?#]/)[0] ?? '';
  const segments = clean.split('/').filter(Boolean);
  const bare = `/${(segments[0] && locales.includes(segments[0]) ? segments.slice(1) : segments).join('/')}`;
  for (const key of FEATURE_KEYS) {
    if (FEATURE_ROUTES[key].some((prefix) => matches(bare, prefix))) return key;
  }
  return null;
}

/** Ce chemin est-il visible avec ces interrupteurs ? */
export function isPathEnabled(flags: FeatureFlags | null | undefined, path: string): boolean {
  const key = featureOfPath(path);
  return key === null || isFeatureEnabled(flags, key);
}
