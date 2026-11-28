'use server';

import { FEATURE_KEYS, type FeatureKey } from '@delivery/shared';
import { revalidatePath } from 'next/cache';
import { type ReferentialResult, toFailure } from '@/lib/actions/action-result';
import {
  type AppearanceSettings,
  applyIdentityPreset,
  type FeatureSettings,
  type PartnerAliases,
  updateAppearanceSettings,
  updateFeatureSettings,
  updateLabels,
  updatePartnerAliases,
} from '@/lib/api/features';

/** Paramètres > Fonctionnalités : un profil, ou la liste des fonctionnalités cachées. N'écrit que le réglage. */
export async function updateFeaturesAction(
  input: unknown,
): Promise<ReferentialResult<FeatureSettings>> {
  const body = input as { profile?: unknown; disabled?: unknown };
  let payload: { profile: 'complet' | 'essentiel-wimo' } | { disabled: FeatureKey[] };
  if (body?.profile === 'complet' || body?.profile === 'essentiel-wimo')
    payload = { profile: body.profile };
  else if (
    Array.isArray(body?.disabled) &&
    body.disabled.every((k) => (FEATURE_KEYS as readonly unknown[]).includes(k))
  )
    payload = { disabled: body.disabled as FeatureKey[] };
  else return { ok: false, error: 'invalid', code: 'VALIDATION_FAILED' };
  try {
    const saved = await updateFeatureSettings(payload);
    // Les interrupteurs sont lus par le layout racine (`/public/company`) : toutes les pages.
    revalidatePath('/', 'layout');
    return { ok: true, data: saved };
  } catch (error) {
    return toFailure(error, 'settings.features');
  }
}

/** Paramètres > Partenaires API : la table d'alias des états (ex. « Reçu par livreur » → 22). */
export async function updatePartnerAliasesAction(
  input: unknown,
): Promise<ReferentialResult<PartnerAliases>> {
  if (!Array.isArray(input)) return { ok: false, error: 'invalid', code: 'VALIDATION_FAILED' };
  const aliases = input
    .map((a) => a as { state?: unknown; id?: unknown })
    .filter((a) => typeof a.state === 'string' && a.state.trim() && Number.isInteger(a.id))
    .map((a) => ({ state: (a.state as string).trim(), id: a.id as number }));
  try {
    const saved = await updatePartnerAliases(aliases);
    revalidatePath('/[locale]/(app)/settings/partners', 'page');
    return { ok: true, data: saved };
  } catch (error) {
    return toFailure(error, 'settings.partners');
  }
}

const POSITIONS = ['top', 'sidebar'];
const SETS = ['classic', 'wimo'];

/** Paramètres > Apparence de l'espace : position du compte, jeu d'icônes, style. Affichage seulement. */
export async function updateAppearanceAction(input: unknown): Promise<ReferentialResult<AppearanceSettings>> {
  const body = (input ?? {}) as Record<string, unknown>;
  const payload: Record<string, string> = {};
  if (typeof body.accountPosition === 'string' && POSITIONS.includes(body.accountPosition)) payload.accountPosition = body.accountPosition;
  if (typeof body.iconSet === 'string' && SETS.includes(body.iconSet)) payload.iconSet = body.iconSet;
  if (typeof body.style === 'string' && SETS.includes(body.style)) payload.style = body.style;
  if (typeof body.mobileAppUrl === 'string' && body.mobileAppUrl.length <= 500) payload.mobileAppUrl = body.mobileAppUrl.trim();
  try {
    const saved = await updateAppearanceSettings(payload);
    revalidatePath('/', 'layout');
    return { ok: true, data: saved };
  } catch (error) {
    return toFailure(error, 'settings.appearance');
  }
}

/** Paramètres > Libellés : la table complète des libellés personnalisés. */
export async function updateLabelsAction(input: unknown): Promise<ReferentialResult<AppearanceSettings>> {
  if (typeof input !== 'object' || input === null) return { ok: false, error: 'invalid', code: 'VALIDATION_FAILED' };
  const labels: AppearanceSettings['labels'] = {};
  for (const [key, value] of Object.entries(input as Record<string, unknown>)) {
    if (!/^[A-Za-z0-9][A-Za-z0-9._-]*$/.test(key) || typeof value !== 'object' || value === null) continue;
    const entry = value as Record<string, unknown>;
    const pick = (locale: string) => (typeof entry[locale] === 'string' && (entry[locale] as string).trim() ? (entry[locale] as string).trim().slice(0, 160) : null);
    const label = { fr: pick('fr'), ar: pick('ar'), en: pick('en') };
    if (label.fr || label.ar || label.en) labels[key] = label;
  }
  try {
    const saved = await updateLabels(labels);
    revalidatePath('/', 'layout');
    return { ok: true, data: saved };
  } catch (error) {
    return toFailure(error, 'settings.labels');
  }
}

/** Préréglage d'identité : « classique » (rendu d'origine) ou « wimo » (ancien Wimo Laravel). */
export async function applyIdentityPresetAction(preset: unknown): Promise<ReferentialResult<AppearanceSettings>> {
  if (preset !== 'classique' && preset !== 'wimo') return { ok: false, error: 'invalid', code: 'VALIDATION_FAILED' };
  try {
    const saved = await applyIdentityPreset(preset);
    revalidatePath('/', 'layout');
    return { ok: true, data: saved };
  } catch (error) {
    return toFailure(error, 'settings.identityPreset');
  }
}
