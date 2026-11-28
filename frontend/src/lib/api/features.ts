import type { FeatureGroup, FeatureKey } from '@delivery/shared';
import { apiFetch } from '@/lib/http';

/** Paramètres > Fonctionnalités : `GET/PUT /settings/features` (écriture réservée à l'administrateur). */
export interface FeatureSettingsItem {
  key: FeatureKey;
  group: FeatureGroup;
  enabled: boolean;
  blocksWrites: boolean;
}

export interface FeatureSettings {
  profile: 'complet' | 'essentiel-wimo' | 'custom';
  features: FeatureSettingsItem[];
  profiles: { key: 'complet' | 'essentiel-wimo'; disabled: FeatureKey[] }[];
}

export type FeatureSettingsPayload =
  { profile: 'complet' | 'essentiel-wimo' } | { disabled: FeatureKey[] };

export async function getFeatureSettings(): Promise<FeatureSettings> {
  return apiFetch<FeatureSettings>('/settings/features');
}

export async function updateFeatureSettings(
  body: FeatureSettingsPayload,
): Promise<FeatureSettings> {
  return apiFetch<FeatureSettings>('/settings/features', { method: 'PUT', body });
}

/** Paramètres > Partenaires API : partenaires, journal des requêtes, alias d'états. */
export interface PartnerItem {
  id: string;
  slug: string;
  name: string;
  legacySlugs: string[];
  isActive: boolean;
  tokenPrefix: string | null;
  hasPreviousToken: boolean;
  lastCallAt: string | null;
  callsLast7Days: number;
  refusedLast7Days: number;
}

export interface PartnerCall {
  id: string;
  at: string;
  partnerId: string | null;
  partnerName: string | null;
  route: string;
  ip: string | null;
  parcelCode: string | null;
  state: string | null;
  normalized: string | null;
  legacyStatusId: number | null;
  fromStatusId: number | null;
  toStatusId: number | null;
  accepted: boolean;
  outcome: string;
  reason: string | null;
  httpStatus: number;
  comment: string | null;
  durationMs: number;
}

export interface PartnerCallPage {
  items: PartnerCall[];
  total: number;
  page: number;
  pageSize: number;
}

export interface PartnerAliases {
  aliases: { state: string; id: number; label: string | null }[];
  states: { id: number; label: string; state: string }[];
}

export async function getPartners(): Promise<PartnerItem[]> {
  return apiFetch<PartnerItem[]>('/settings/partners');
}

export async function getPartnerCalls(
  query: Record<string, string | undefined>,
): Promise<PartnerCallPage> {
  const params = new URLSearchParams();
  for (const [key, value] of Object.entries(query)) if (value) params.set(key, value);
  return apiFetch<PartnerCallPage>(`/settings/partners/calls?${params.toString()}`);
}

export async function getPartnerAliases(): Promise<PartnerAliases> {
  return apiFetch<PartnerAliases>('/settings/partners/aliases');
}

export async function updatePartnerAliases(
  aliases: { state: string; id: number }[],
): Promise<PartnerAliases> {
  return apiFetch<PartnerAliases>('/settings/partners/aliases', {
    method: 'PUT',
    body: { aliases },
  });
}

/** Paramètres > Apparence (espace) et Libellés : `GET/PUT /settings/appearance`, `PUT /settings/labels`, préréglages. */
export interface AppearanceSettings {
  accountPosition: 'top' | 'sidebar';
  iconSet: 'classic' | 'wimo';
  style: 'classic' | 'wimo';
  labels: Record<string, { fr?: string | null; ar?: string | null; en?: string | null }>;
  presets: string[];
  /** Le lien de téléchargement de l'application mobile, `null` = pas de bouton. */
  mobileAppUrl: string | null;
}

export async function getAppearanceSettings(): Promise<AppearanceSettings> {
  return apiFetch<AppearanceSettings>('/settings/appearance');
}

export async function updateAppearanceSettings(body: Partial<Pick<AppearanceSettings, 'accountPosition' | 'iconSet' | 'style'>> & { mobileAppUrl?: string }): Promise<AppearanceSettings> {
  return apiFetch<AppearanceSettings>('/settings/appearance', { method: 'PUT', body });
}

export async function updateLabels(labels: AppearanceSettings['labels']): Promise<AppearanceSettings> {
  return apiFetch<AppearanceSettings>('/settings/labels', { method: 'PUT', body: { labels } });
}

export async function applyIdentityPreset(preset: 'classique' | 'wimo'): Promise<AppearanceSettings> {
  return apiFetch<AppearanceSettings>('/settings/identity-preset', { method: 'POST', body: { preset } });
}
