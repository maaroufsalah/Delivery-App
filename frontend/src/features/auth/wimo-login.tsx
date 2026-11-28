import { getTranslations } from 'next-intl/server';
import type { ReactNode } from 'react';
import { CompanyLogo } from '@/components/layout/company-logo';

/**
 * LA PAGE DE CONNEXION « WIMO » — chantier « Identité Wimo », point 4. Mise en page propre au style Wimo : panneau
 * bleu Wimo (logo, accroche, trois atouts, tracé de livraison) et formulaire sur fond clair, sans la carte centrée de
 * la page classique.
 */
export async function WimoLogin({ logo, logoBackground, name, children }: { logo: string; logoBackground: string | null; name: string; children: ReactNode }) {
  const t = await getTranslations('auth.login.wimo');
  return (
    <div data-login="wimo" className="grid min-h-dvh lg:grid-cols-[1.1fr_1fr]">
      <section className="relative hidden overflow-hidden bg-[color-mix(in_srgb,var(--primary)_88%,#021a4a)] p-12 text-white lg:flex lg:flex-col lg:justify-between">
        <div className="flex items-center gap-3">
          <span className="rounded-2xl bg-white p-2 shadow-lg">
            <CompanyLogo src={logo} background={logoBackground} size="md" />
          </span>
          <span className="text-xl font-semibold tracking-tight">{name}</span>
        </div>
        <div className="relative z-10 max-w-md">
          <h1 className="text-4xl leading-tight font-bold">{t('tagline')}</h1>
          <ul className="mt-8 flex flex-col gap-3 text-base text-white/90">
            {(['one', 'two', 'three'] as const).map((point) => (
              <li key={point} className="flex items-center gap-3">
                <span className="size-2 rounded-full bg-white" aria-hidden />
                {t(`points.${point}`)}
              </li>
            ))}
          </ul>
        </div>
        <p className="relative z-10 text-sm text-white/70">{t('footer')}</p>
        {/* Le tracé d'une tournée : quelques arrêts reliés, en filigrane. */}
        <svg viewBox="0 0 400 400" className="pointer-events-none absolute -end-24 -bottom-24 size-[28rem] opacity-20" aria-hidden>
          <path d="M40 340 C 120 300, 90 220, 170 200 S 260 120, 330 60" fill="none" stroke="white" strokeWidth="6" strokeLinecap="round" strokeDasharray="2 18" />
          {[
            [40, 340],
            [170, 200],
            [330, 60],
          ].map(([x, y]) => (
            <circle key={`${x}-${y}`} cx={x} cy={y} r="14" fill="white" />
          ))}
        </svg>
      </section>
      <section className="bg-background flex flex-col items-center justify-center px-6 py-12">
        <div className="mb-8 flex items-center gap-3 lg:hidden">
          <CompanyLogo src={logo} background={logoBackground} size="md" />
          <span className="text-lg font-semibold">{name}</span>
        </div>
        <div className="w-full max-w-sm">
          <h2 className="text-primary text-2xl font-bold">{t('title')}</h2>
          <p className="text-muted-foreground mt-1 mb-6 text-sm">{t('subtitle')}</p>
          {children}
        </div>
      </section>
    </div>
  );
}
