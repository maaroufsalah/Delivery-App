'use client';

import { FEATURE_GROUPS, type FeatureKey } from '@delivery/shared';
import { Loader2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { toast } from 'sonner';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Switch } from '@/components/ui/switch';
import { updateFeaturesAction } from '@/lib/actions/features';
import type { FeatureSettings } from '@/lib/api/features';

/**
 * Paramètres > Fonctionnalités (administrateur). Un interrupteur cache une fonctionnalité partout (menus, pages,
 * boutons, champs, mobile) et ferme ses écritures dans l'API. Il ne supprime ni ne modifie aucune donnée, et ne
 * change aucun calcul : les montants restent identiques quel que soit le profil.
 */
export function FeaturesForm({
  settings,
  canWrite,
}: {
  settings: FeatureSettings;
  canWrite: boolean;
}) {
  const t = useTranslations('settings.features');
  const [current, setCurrent] = useState(settings);
  const [disabled, setDisabled] = useState<Set<FeatureKey>>(
    new Set(settings.features.filter((f) => !f.enabled).map((f) => f.key)),
  );
  const [saving, setSaving] = useState<string | null>(null);
  const dirty = current.features.some((f) => disabled.has(f.key) === f.enabled);

  async function save(
    body: { profile: 'complet' | 'essentiel-wimo' } | { disabled: FeatureKey[] },
    key: string,
  ) {
    setSaving(key);
    const result = await updateFeaturesAction(body);
    setSaving(null);
    if (!result.ok) {
      toast.error(t('error'));
      return;
    }
    setCurrent(result.data);
    setDisabled(new Set(result.data.features.filter((f) => !f.enabled).map((f) => f.key)));
    toast.success(t('saved'));
  }

  return (
    <div className="flex flex-col gap-4">
      <Card>
        <CardHeader>
          <CardTitle>{t('profiles.title')}</CardTitle>
          <CardDescription>
            {t('profiles.current', {
              profile: t(
                `profiles.${current.profile === 'custom' ? 'custom' : current.profile === 'complet' ? 'complete' : 'wimo'}`,
              ),
            })}
          </CardDescription>
        </CardHeader>
        <CardContent className="flex flex-wrap gap-2">
          {(['complet', 'essentiel-wimo'] as const).map((profile) => (
            <Button
              key={profile}
              type="button"
              variant={current.profile === profile ? 'default' : 'outline'}
              disabled={!canWrite || saving !== null}
              onClick={() => save({ profile }, profile)}
            >
              {saving === profile && <Loader2 className="size-4 animate-spin" aria-hidden />}
              {t(`profiles.${profile === 'complet' ? 'complete' : 'wimo'}`)}
            </Button>
          ))}
        </CardContent>
      </Card>

      <p className="text-muted-foreground text-sm">{t('moneyRule')}</p>

      {FEATURE_GROUPS.map((group) => {
        const items = current.features.filter((f) => f.group === group);
        if (items.length === 0) return null;
        return (
          <Card key={group}>
            <CardHeader>
              <CardTitle className="text-base">{t(`groups.${group}`)}</CardTitle>
            </CardHeader>
            <CardContent className="flex flex-col divide-y">
              {items.map((feature) => {
                const on = !disabled.has(feature.key);
                const id = `feature-${feature.key}`;
                return (
                  <div key={feature.key} className="flex items-start justify-between gap-4 py-3">
                    <label htmlFor={id} className="flex min-w-0 flex-col">
                      <span className="font-medium">{t(`items.${feature.key}.label`)}</span>
                      <span className="text-muted-foreground text-sm">
                        {t(`items.${feature.key}.hint`)}
                      </span>
                    </label>
                    <Switch
                      id={id}
                      checked={on}
                      disabled={!canWrite || saving !== null}
                      onCheckedChange={(checked) =>
                        setDisabled((previous) => {
                          const next = new Set(previous);
                          if (checked) next.delete(feature.key);
                          else next.add(feature.key);
                          return next;
                        })
                      }
                    />
                  </div>
                );
              })}
            </CardContent>
          </Card>
        );
      })}

      {canWrite && (
        <div className="flex justify-end">
          <Button
            type="button"
            disabled={!dirty || saving !== null}
            onClick={() => save({ disabled: [...disabled] }, 'custom')}
          >
            {saving === 'custom' && <Loader2 className="size-4 animate-spin" aria-hidden />}
            {t('save')}
          </Button>
        </div>
      )}
    </div>
  );
}
