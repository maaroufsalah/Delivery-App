'use client';

import { Loader2, Plus, Trash2 } from 'lucide-react';
import { useLocale, useTranslations } from 'next-intl';
import { useState } from 'react';
import { toast } from 'sonner';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@/components/ui/select';
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table';
import { Link, usePathname, useRouter } from '@/i18n/navigation';
import { updatePartnerAliasesAction } from '@/lib/actions/features';
import type { PartnerAliases, PartnerCallPage, PartnerItem } from '@/lib/api/features';

/**
 * Paramètres > Partenaires API (administrateur) : les partenaires de l'API `partner/*` (jamais leur jeton : le
 * préfixe seul), le journal de chaque requête (accepté / refusé et motif exact), la table d'alias des états.
 */
export function PartnersScreen({
  partners,
  calls,
  aliases,
  filters,
  canWrite,
}: {
  partners: PartnerItem[];
  calls: PartnerCallPage;
  aliases: PartnerAliases;
  filters: { partnerId?: string; code?: string; accepted?: string };
  canWrite: boolean;
}) {
  const t = useTranslations('settings.partners');
  const locale = useLocale();
  const router = useRouter();
  const pathname = usePathname();
  const [code, setCode] = useState(filters.code ?? '');
  const [rows, setRows] = useState(aliases.aliases.map((a) => ({ state: a.state, id: a.id })));
  const [saving, setSaving] = useState(false);
  const date = (value: string | null) =>
    value
      ? new Intl.DateTimeFormat(locale, {
          dateStyle: 'short',
          timeStyle: 'medium',
          timeZone: 'Africa/Casablanca',
        }).format(new Date(value))
      : '—';

  function filter(next: Record<string, string | undefined>) {
    const params = new URLSearchParams();
    for (const [key, value] of Object.entries({ ...filters, ...next }))
      if (value) params.set(key, value);
    router.push(`${pathname}?${params.toString()}`);
  }

  async function saveAliases() {
    setSaving(true);
    const result = await updatePartnerAliasesAction(rows);
    setSaving(false);
    if (!result.ok) {
      toast.error(t('aliases.error'));
      return;
    }
    setRows(result.data.aliases.map((a) => ({ state: a.state, id: a.id })));
    toast.success(t('aliases.saved'));
  }

  const pages = Math.max(1, Math.ceil(calls.total / calls.pageSize));

  return (
    <div className="flex flex-col gap-6">
      <Card>
        <CardHeader>
          <CardTitle>{t('list.title')}</CardTitle>
          <CardDescription>{t('list.subtitle')}</CardDescription>
        </CardHeader>
        <CardContent className="overflow-x-auto">
          <Table>
            <TableHeader>
              <TableRow>
                <TableHead>{t('list.name')}</TableHead>
                <TableHead>{t('list.routes')}</TableHead>
                <TableHead>{t('list.token')}</TableHead>
                <TableHead>{t('list.lastCall')}</TableHead>
                <TableHead className="text-end">{t('list.calls')}</TableHead>
                <TableHead className="text-end">{t('list.refused')}</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {partners.length === 0 && (
                <TableRow>
                  <TableCell colSpan={6} className="text-muted-foreground text-center">
                    {t('list.empty')}
                  </TableCell>
                </TableRow>
              )}
              {partners.map((partner) => (
                <TableRow key={partner.id}>
                  <TableCell>
                    <div className="flex items-center gap-2 font-medium">
                      {partner.name}
                      {!partner.isActive && <Badge variant="secondary">{t('list.inactive')}</Badge>}
                    </div>
                  </TableCell>
                  <TableCell className="font-mono text-xs">
                    {[partner.slug, ...partner.legacySlugs].join(', ')}
                  </TableCell>
                  <TableCell className="font-mono text-xs">
                    {partner.tokenPrefix ? `${partner.tokenPrefix}…` : '—'}
                  </TableCell>
                  <TableCell>{date(partner.lastCallAt)}</TableCell>
                  <TableCell className="text-end tabular-nums">{partner.callsLast7Days}</TableCell>
                  <TableCell className="text-end tabular-nums">
                    {partner.refusedLast7Days}
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle>{t('journal.title')}</CardTitle>
          <CardDescription>{t('journal.subtitle', { total: String(calls.total) })}</CardDescription>
        </CardHeader>
        <CardContent className="flex flex-col gap-3">
          <div className="flex flex-wrap gap-2">
            <Select
              value={filters.partnerId ?? 'all'}
              onValueChange={(value) =>
                filter({ partnerId: value === 'all' ? undefined : value, page: undefined })
              }
            >
              <SelectTrigger className="w-48">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="all">{t('journal.allPartners')}</SelectItem>
                {partners.map((p) => (
                  <SelectItem key={p.id} value={p.id}>
                    {p.name}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
            <Select
              value={filters.accepted ?? 'all'}
              onValueChange={(value) =>
                filter({ accepted: value === 'all' ? undefined : value, page: undefined })
              }
            >
              <SelectTrigger className="w-40">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                <SelectItem value="all">{t('journal.allResults')}</SelectItem>
                <SelectItem value="true">{t('journal.accepted')}</SelectItem>
                <SelectItem value="false">{t('journal.refused')}</SelectItem>
              </SelectContent>
            </Select>
            <form
              className="flex gap-2"
              onSubmit={(event) => {
                event.preventDefault();
                filter({ code: code.trim() || undefined, page: undefined });
              }}
            >
              <Input
                value={code}
                onChange={(event) => setCode(event.target.value)}
                placeholder={t('journal.code')}
                className="w-48"
              />
              <Button type="submit" variant="outline">
                {t('journal.search')}
              </Button>
            </form>
          </div>
          <div className="overflow-x-auto">
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>{t('journal.at')}</TableHead>
                  <TableHead>{t('journal.partner')}</TableHead>
                  <TableHead>{t('journal.parcel')}</TableHead>
                  <TableHead>{t('journal.received')}</TableHead>
                  <TableHead>{t('journal.status')}</TableHead>
                  <TableHead>{t('journal.result')}</TableHead>
                  <TableHead>{t('journal.reason')}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {calls.items.length === 0 && (
                  <TableRow>
                    <TableCell colSpan={7} className="text-muted-foreground text-center">
                      {t('journal.empty')}
                    </TableCell>
                  </TableRow>
                )}
                {calls.items.map((call) => (
                  <TableRow key={call.id}>
                    <TableCell className="whitespace-nowrap">{date(call.at)}</TableCell>
                    <TableCell>{call.partnerName ?? '—'}</TableCell>
                    <TableCell className="font-mono text-xs">
                      {call.parcelCode ? (
                        <Link href={`/parcels/${call.parcelCode}`}>{call.parcelCode}</Link>
                      ) : (
                        '—'
                      )}
                    </TableCell>
                    <TableCell>
                      <div className="max-w-56 truncate" title={call.comment ?? undefined}>
                        {call.state ?? '—'}
                      </div>
                      {call.comment && (
                        <div className="text-muted-foreground max-w-56 truncate text-xs">
                          {call.comment}
                        </div>
                      )}
                    </TableCell>
                    <TableCell className="whitespace-nowrap tabular-nums">
                      {call.fromStatusId ?? '—'} → {call.toStatusId ?? '—'}
                    </TableCell>
                    <TableCell>
                      <Badge variant={call.accepted ? 'default' : 'destructive'}>
                        {call.httpStatus} {call.outcome}
                      </Badge>
                    </TableCell>
                    <TableCell className="text-muted-foreground max-w-72 text-xs break-words">
                      {call.reason ?? ''}
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </div>
          {pages > 1 && (
            <div className="flex items-center justify-end gap-2 text-sm">
              <Button
                variant="outline"
                size="sm"
                disabled={calls.page <= 1}
                onClick={() => filter({ page: String(calls.page - 1) })}
              >
                {t('journal.previous')}
              </Button>
              <span className="tabular-nums">
                {calls.page} / {pages}
              </span>
              <Button
                variant="outline"
                size="sm"
                disabled={calls.page >= pages}
                onClick={() => filter({ page: String(calls.page + 1) })}
              >
                {t('journal.next')}
              </Button>
            </div>
          )}
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle>{t('aliases.title')}</CardTitle>
          <CardDescription>{t('aliases.subtitle')}</CardDescription>
        </CardHeader>
        <CardContent className="flex flex-col gap-2">
          {rows.map((row, index) => (
            <div key={index} className="flex flex-wrap items-center gap-2">
              <Input
                value={row.state}
                disabled={!canWrite}
                className="w-64"
                aria-label={t('aliases.state')}
                onChange={(event) =>
                  setRows((all) =>
                    all.map((r, i) => (i === index ? { ...r, state: event.target.value } : r)),
                  )
                }
              />
              <Select
                value={String(row.id)}
                disabled={!canWrite}
                onValueChange={(value) =>
                  setRows((all) =>
                    all.map((r, i) => (i === index ? { ...r, id: Number(value) } : r)),
                  )
                }
              >
                <SelectTrigger className="w-72" aria-label={t('aliases.target')}>
                  <SelectValue />
                </SelectTrigger>
                <SelectContent>
                  {aliases.states.map((state) => (
                    <SelectItem key={state.id} value={String(state.id)}>
                      {state.id} — {state.label}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
              {canWrite && (
                <Button
                  type="button"
                  variant="ghost"
                  size="icon"
                  aria-label={t('aliases.remove')}
                  onClick={() => setRows((all) => all.filter((_, i) => i !== index))}
                >
                  <Trash2 className="size-4" aria-hidden />
                </Button>
              )}
            </div>
          ))}
          {canWrite && (
            <div className="flex flex-wrap justify-between gap-2 pt-2">
              <Button
                type="button"
                variant="outline"
                onClick={() =>
                  setRows((all) => [...all, { state: '', id: aliases.states[0]?.id ?? 3 }])
                }
              >
                <Plus className="size-4" aria-hidden />
                {t('aliases.add')}
              </Button>
              <Button type="button" disabled={saving} onClick={saveAliases}>
                {saving && <Loader2 className="size-4 animate-spin" aria-hidden />}
                {t('aliases.save')}
              </Button>
            </div>
          )}
        </CardContent>
      </Card>
    </div>
  );
}
