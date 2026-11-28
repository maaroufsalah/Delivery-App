'use server';

import { FEATURE_KEYS, type FeatureKey } from '@delivery/shared';
import { revalidatePath } from 'next/cache';
import { type ReferentialResult, toFailure } from '@/lib/actions/action-result';
import {
  type FeatureSettings,
  type PartnerAliases,
  updateFeatureSettings,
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
