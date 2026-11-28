'use client';

import { Loader2, RotateCcw, Search } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useMemo, useState } from 'react';
import { toast } from 'sonner';
import { Button } from '@/components/ui/button';
import { Card, CardContent } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { updateLabelsAction } from '@/lib/actions/features';

export interface LabelRow {
  key: string;
  group: string;
  defaults: { fr: string; ar: string; en: string };
}

type Locale = 'fr' | 'ar' | 'en';
type Overrides = Record<string, Partial<Record<Locale, string | null>>>;

const LOCALES: Locale[] = ['fr', 'ar', 'en'];

/**
 * Paramètres > Libellés — chantier « Identité Wimo », point 3. Les textes du menu, des titres de pages, des modules
 * et des statuts, modifiables en fr, ar et en ; « Réinitialiser » rend le texte par défaut. Lus par le web et le
 * mobile depuis l'API (sans nouvel APK).
 */
export function LabelsScreen({ rows, initial, canWrite }: { rows: LabelRow[]; initial: Overrides; canWrite: boolean }) {
  const t = useTranslations('settings.labels');
  const [overrides, setOverrides] = useState<Overrides>(initial);
  const [query, setQuery] = useState('');
  const [onlyChanged, setOnlyChanged] = useState(false);
  const [saving, setSaving] = useState(false);
  const groupLabel: Record<string, string> = {
    menu: t('groups.menu'),
    statuses: t('groups.statuses'),
    modules: t('groups.modules'),
    titles: t('groups.titles'),
  };

  const visible = useMemo(() => {
    const q = query.trim().toLowerCase();
    return rows.filter((row) => {
      if (onlyChanged && !overrides[row.key]) return false;
      if (!q) return true;
      const own = overrides[row.key] ?? {};
      return [row.key, row.defaults.fr, row.defaults.ar, row.defaults.en, own.fr, own.ar, own.en].some((text) => text?.toLowerCase().includes(q));
    });
  }, [rows, overrides, query, onlyChanged]);

  const set = (key: string, locale: Locale, value: string) =>
    setOverrides((all) => {
      const next = { ...all, [key]: { ...all[key], [locale]: value } };
      if (LOCALES.every((l) => !next[key]?.[l]?.trim())) delete next[key];
      return next;
    });

  const reset = (key: string) =>
    setOverrides((all) => {
      const next = { ...all };
      delete next[key];
      return next;
    });

  async function save() {
    setSaving(true);
    const result = await updateLabelsAction(overrides);
    setSaving(false);
    if (!result.ok) return void toast.error(t('error'));
    setOverrides(result.data.labels as Overrides);
    toast.success(t('saved', { count: String(Object.keys(result.data.labels).length) }));
  }

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center gap-2">
        <div className="relative w-full sm:w-80">
          <Search className="text-muted-foreground absolute start-2.5 top-2.5 size-4" aria-hidden />
          <Input value={query} onChange={(event) => setQuery(event.target.value)} placeholder={t('search')} className="ps-8" />
        </div>
        <Button type="button" variant={onlyChanged ? 'default' : 'outline'} size="sm" onClick={() => setOnlyChanged((v) => !v)}>
          {t('onlyChanged', { count: String(Object.keys(overrides).length) })}
        </Button>
        {canWrite ? (
          <Button type="button" className="ms-auto" disabled={saving} onClick={save}>
            {saving ? <Loader2 className="size-4 animate-spin" aria-hidden /> : null}
            {t('save')}
          </Button>
        ) : null}
      </div>
      <p className="text-muted-foreground text-sm">{t('count', { shown: String(visible.length), total: String(rows.length) })}</p>
      <div className="flex flex-col gap-2">
        {visible.slice(0, 300).map((row) => {
          const own = overrides[row.key];
          return (
            <Card key={row.key} className={own ? 'border-primary/50' : undefined}>
              <CardContent className="flex flex-col gap-2 py-3">
                <div className="flex items-center gap-2">
                  <code className="text-muted-foreground truncate text-xs" title={row.key}>
                    {row.key}
                  </code>
                  <span className="text-muted-foreground text-xs">· {groupLabel[row.group] ?? row.group}</span>
                  {own && canWrite ? (
                    <Button type="button" variant="ghost" size="sm" className="ms-auto h-7 gap-1" onClick={() => reset(row.key)}>
                      <RotateCcw className="size-3.5" aria-hidden />
                      {t('reset')}
                    </Button>
                  ) : null}
                </div>
                <div className="grid gap-2 sm:grid-cols-3">
                  {LOCALES.map((locale) => (
                    <Input
                      key={locale}
                      dir={locale === 'ar' ? 'rtl' : 'ltr'}
                      lang={locale}
                      aria-label={`${row.key} (${locale})`}
                      disabled={!canWrite}
                      value={own?.[locale] ?? ''}
                      placeholder={row.defaults[locale]}
                      onChange={(event) => set(row.key, locale, event.target.value)}
                    />
                  ))}
                </div>
              </CardContent>
            </Card>
          );
        })}
        {visible.length > 300 ? <p className="text-muted-foreground text-center text-sm">{t('refine')}</p> : null}
      </div>
    </div>
  );
}
