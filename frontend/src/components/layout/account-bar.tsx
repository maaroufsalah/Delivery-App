'use client';

import { Bell, Download, KeyRound, LogOut, Settings, UserRound } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useEffect, useState, useTransition } from 'react';
import { AppIcon } from '@/components/icons/app-icon';
import { Avatar, AvatarFallback } from '@/components/ui/avatar';
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu';
import { Link, useRouter } from '@/i18n/navigation';
import type { UserProfile } from '@/lib/api/auth';
import { logoutAction } from '@/lib/actions/auth';
import { unreadNotificationsAction } from '@/lib/actions/notifications-feed';
import { cn } from '@/lib/utils';
import { useCompanySettings } from '@/components/theme/company-settings-provider';

/** La cloche des notifications, avec le nombre de non lues (relu chaque minute et au retour sur l'onglet). */
export function NotificationBell() {
  const t = useTranslations('notificationCenter');
  const [unread, setUnread] = useState(0);
  useEffect(() => {
    let alive = true;
    const refresh = () => {
      if (document.visibilityState !== 'visible') return;
      void unreadNotificationsAction().then((count) => alive && setUnread(count));
    };
    refresh();
    const timer = window.setInterval(refresh, 60_000);
    document.addEventListener('visibilitychange', refresh);
    return () => {
      alive = false;
      window.clearInterval(timer);
      document.removeEventListener('visibilitychange', refresh);
    };
  }, []);
  return (
    <Link
      href="/notifications"
      aria-label={t('title')}
      className="hover:bg-accent focus-visible:ring-ring relative inline-flex size-9 items-center justify-center rounded-md outline-none focus-visible:ring-2"
    >
      <AppIcon icon={Bell} className="size-5" aria-hidden />
      {unread > 0 ? (
        <span className="bg-destructive text-destructive-foreground absolute -end-0.5 -top-0.5 min-w-4 rounded-full px-1 text-center text-[10px] leading-4 font-semibold tabular-nums">
          {unread > 99 ? '99+' : unread}
        </span>
      ) : null}
    </Link>
  );
}

/**
 * LE COMPTE EN HAUT À DROITE — chantier « Identité Wimo », point 1 (Apparence > Position du compte).
 * Avatar (initiales) et prénom ; au clic : nom complet, e-mail, Mon profil, Mot de passe, Paramètres, Déconnexion.
 */
export function AccountMenu({ user, showSettings }: { user: UserProfile; showSettings: boolean }) {
  const t = useTranslations('nav');
  const router = useRouter();
  const [pending, startTransition] = useTransition();
  const appUrl = useCompanySettings().settings.mobileAppUrl;
  const initials = `${user.firstName.at(0) ?? ''}${user.lastName.at(0) ?? ''}`.toUpperCase();

  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <button
          type="button"
          data-account-menu
          className="hover:bg-accent focus-visible:ring-ring ms-1 flex items-center gap-2 rounded-full py-1 ps-1 pe-2 outline-none focus-visible:ring-2 sm:pe-3"
          aria-label={t('account')}
        >
          <Avatar className="size-8">
            <AvatarFallback className="bg-primary text-primary-foreground text-xs font-semibold">{initials || '?'}</AvatarFallback>
          </Avatar>
          <span className="hidden max-w-32 truncate text-sm font-medium sm:inline">{user.firstName}</span>
        </button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end" className="min-w-60">
        <DropdownMenuLabel className="flex flex-col gap-0.5">
          <span className="truncate text-sm">
            {user.firstName} {user.lastName}
          </span>
          <span className="text-muted-foreground truncate text-xs font-normal">{user.email}</span>
        </DropdownMenuLabel>
        <DropdownMenuSeparator />
        <DropdownMenuItem asChild className="cursor-pointer gap-2">
          <Link href="/profile">
            <AppIcon icon={UserRound} className="size-4" aria-hidden />
            {t('profile')}
          </Link>
        </DropdownMenuItem>
        <DropdownMenuItem asChild className="cursor-pointer gap-2">
          <Link href="/settings/password">
            <AppIcon icon={KeyRound} className="size-4" aria-hidden />
            {t('password')}
          </Link>
        </DropdownMenuItem>
        {showSettings ? (
          <DropdownMenuItem asChild className="cursor-pointer gap-2">
            <Link href="/settings/company">
              <AppIcon icon={Settings} className="size-4" aria-hidden />
              {t('items.settings')}
            </Link>
          </DropdownMenuItem>
        ) : null}
        {appUrl ? (
          <DropdownMenuItem asChild className="cursor-pointer gap-2">
            <a href={appUrl} data-download-app>
              <AppIcon icon={Download} className="size-4" aria-hidden />
              {t('downloadApp')}
            </a>
          </DropdownMenuItem>
        ) : null}
        <DropdownMenuSeparator />
        <DropdownMenuItem
          className={cn('text-destructive focus:text-destructive cursor-pointer gap-2')}
          disabled={pending}
          onSelect={() =>
            startTransition(async () => {
              await logoutAction();
              router.replace('/login');
              router.refresh();
            })
          }
        >
          <AppIcon icon={LogOut} className="flip-rtl text-destructive size-4" aria-hidden />
          {t('logout')}
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
