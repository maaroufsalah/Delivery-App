'use client';

import { Loader2 } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useState } from 'react';
import { toast } from 'sonner';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { applyIdentityPresetAction, updateAppearanceAction } from '@/lib/actions/features';
import type { AppearanceSettings } from '@/lib/api/features';

type Field = 'accountPosition' | 'iconSet' | 'style';

const OPTIONS: Record<Field, readonly string[]> = {
  accountPosition: ['top', 'sidebar'],
  iconSet: ['classic', 'wimo'],
  style: ['classic', 'wimo'],
};

/**
 * Paramètres > Apparence de l'ESPACE (administrateur) — chantier « Identité Wimo ». Position du compte, jeu
 * d'icônes, style, et les préréglages « Classique » (rendu d'origine) et « Wimo ». Affichage seulement : aucune
 * règle métier ni aucun montant ne dépend de ces réglages.
 */
export function IdentityForm({ settings, canWrite }: { settings: AppearanceSettings; canWrite: boolean }) {
  const t = useTranslations('settings.identity');
  const [current, setCurrent] = useState(settings);
  const [saving, setSaving] = useState<string | null>(null);

  async function change(field: Field, value: string) {
    setSaving(field);
    const result = await updateAppearanceAction({ [field]: value });
    setSaving(null);
    if (!result.ok) return void toast.error(t('error'));
    setCurrent(result.data);
    toast.success(t('saved'));
  }

  const [appUrl, setAppUrl] = useState(settings.mobileAppUrl ?? '');

  async function saveAppUrl() {
    setSaving('mobileApp');
    const result = await updateAppearanceAction({ mobileAppUrl: appUrl });
    setSaving(null);
    if (!result.ok) return void toast.error(t('error'));
    setCurrent(result.data);
    setAppUrl(result.data.mobileAppUrl ?? '');
    toast.success(t('saved'));
  }

  // Le QR code est rendu par l'API (`/public/mobile-app/qr`) ; le lien en paramètre change l'image quand il change.
  const qrBase = (process.env.NEXT_PUBLIC_API_URL ?? '').replace(/\/$/, '');

  async function preset(name: 'classique' | 'wimo') {
    setSaving(name);
    const result = await applyIdentityPresetAction(name);
    setSaving(null);
    if (!result.ok) return void toast.error(t('error'));
    setCurrent(result.data);
    toast.success(t('presetApplied'));
  }

  return (
    <Card>
      <CardHeader>
        <CardTitle>{t('title')}</CardTitle>
        <CardDescription>{t('subtitle')}</CardDescription>
      </CardHeader>
      <CardContent className="flex flex-col gap-5">
        <div className="grid gap-4 sm:grid-cols-3">
          {(Object.keys(OPTIONS) as Field[]).map((field) => (
            <div key={field} className="flex flex-col gap-1.5">
              <Label htmlFor={`identity-${field}`}>{t(`${field}.label`)}</Label>
              <Select value={current[field]} disabled={!canWrite || saving !== null} onValueChange={(value) => change(field, value)}>
                <SelectTrigger id={`identity-${field}`} className="w-full">
                  <SelectValue />
                </SelectTrigger>
                <SelectContent>
                  {OPTIONS[field].map((option) => (
                    <SelectItem key={option} value={option}>
                      {t(`${field}.${option}` as Parameters<typeof t>[0])}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>
          ))}
        </div>
        <div data-mobile-app className="flex flex-col gap-3 border-t pt-4 sm:flex-row sm:items-start sm:gap-6">
          <div className="flex flex-1 flex-col gap-1.5">
            <Label htmlFor="identity-mobileApp">{t('mobileApp.label')}</Label>
            <div className="flex gap-2">
              <Input
                id="identity-mobileApp"
                type="url"
                inputMode="url"
                value={appUrl}
                maxLength={500}
                disabled={!canWrite || saving !== null}
                placeholder="https://…/app/wimo-delivery.apk"
                onChange={(event) => setAppUrl(event.target.value)}
              />
              {canWrite ? (
                <Button type="button" variant="outline" disabled={saving !== null || appUrl.trim() === (current.mobileAppUrl ?? '')} onClick={saveAppUrl}>
                  {saving === 'mobileApp' ? <Loader2 className="size-4 animate-spin" aria-hidden /> : null}
                  {t('mobileApp.save')}
                </Button>
              ) : null}
            </div>
            <p className="text-muted-foreground text-xs">{t('mobileApp.hint')}</p>
          </div>
          {current.mobileAppUrl ? (
            // eslint-disable-next-line @next/next/no-img-element -- image PNG servie par l'API, pas d'optimisation utile
            <img
              src={`${qrBase}/public/mobile-app/qr?u=${encodeURIComponent(current.mobileAppUrl)}`}
              alt={t('mobileApp.qr')}
              width={144}
              height={144}
              className="rounded-md border bg-white p-1"
            />
          ) : null}
        </div>
        {canWrite ? (
          <div className="flex flex-wrap items-center gap-2 border-t pt-4">
            <span className="text-muted-foreground me-2 text-sm">{t('presets')}</span>
            {(['classique', 'wimo'] as const).map((name) => (
              <Button key={name} type="button" variant="outline" disabled={saving !== null} onClick={() => preset(name)}>
                {saving === name ? <Loader2 className="size-4 animate-spin" aria-hidden /> : null}
                {t(`preset.${name}`)}
              </Button>
            ))}
          </div>
        ) : null}
      </CardContent>
    </Card>
  );
}
