// Captures d'écran de la recette, en CI (artefact), jamais sur un poste — chantier « Identité Wimo », point 5.
//   WEB=http://localhost:3000 API=http://localhost:5080/api ADMIN_EMAIL=… ADMIN_PASSWORD=… OUT=captures PHASE=avant \
//   NODE_PATH=<dossier où playwright est installé> node scripts/screenshots.cjs
// 8 écrans (connexion, tableau de bord, colis, fiche colis, circuits, factures, paramètres, menu du compte), en fr et
// en ar (RTL), 1440×900. PHASE nomme le sous-dossier (avant / apres).
const fs = require('node:fs');
const path = require('node:path');
const { chromium } = require('playwright');

const WEB = process.env.WEB ?? 'http://localhost:3000';
const API = process.env.API ?? 'http://localhost:5080/api';
const OUT = path.join(process.env.OUT ?? 'captures', process.env.PHASE ?? 'avant');

async function session() {
  const response = await fetch(`${API}/auth/login`, {
    method: 'POST',
    headers: { 'content-type': 'application/json' },
    body: JSON.stringify({ identifier: process.env.ADMIN_EMAIL, password: process.env.ADMIN_PASSWORD }),
  });
  if (!response.ok) throw new Error(`connexion ${response.status}`);
  const cookies = response.headers.getSetCookie().map((line) => {
    const [pair] = line.split(';');
    const index = pair.indexOf('=');
    return { name: pair.slice(0, index), value: pair.slice(index + 1), url: WEB };
  });
  const mobile = await fetch(`${API}/auth/login`, {
    method: 'POST',
    headers: { 'content-type': 'application/json', 'x-client': 'mobile' },
    body: JSON.stringify({ identifier: process.env.ADMIN_EMAIL, password: process.env.ADMIN_PASSWORD }),
  });
  const token = (await mobile.json()).accessToken;
  const parcels = await (await fetch(`${API}/parcels?pageSize=1`, { headers: { authorization: `Bearer ${token}`, 'x-client': 'mobile' } })).json();
  return { cookies, parcelCode: parcels.items?.[0]?.code ?? null };
}

async function shoot(page, file) {
  await page.waitForLoadState('networkidle').catch(() => undefined);
  await page.waitForTimeout(600);
  await page.screenshot({ path: path.join(OUT, file), fullPage: false });
  console.log('  capture', path.join(OUT, file));
}

(async () => {
  fs.mkdirSync(OUT, { recursive: true });
  const { cookies, parcelCode } = await session();
  const browser = await chromium.launch();
  for (const locale of ['fr', 'ar']) {
    const anonymous = await browser.newContext({ viewport: { width: 1440, height: 900 }, locale });
    const login = await anonymous.newPage();
    await login.goto(`${WEB}/${locale}/login`);
    await shoot(login, `${locale}-1-connexion.png`);
    await anonymous.close();

    const context = await browser.newContext({ viewport: { width: 1440, height: 900 }, locale });
    await context.addCookies(cookies);
    const page = await context.newPage();
    const screens = [
      ['2-tableau-de-bord', '/dashboard'],
      ['3-colis', '/parcels'],
      ['4-fiche-colis', parcelCode ? `/parcels/${parcelCode}` : '/parcels'],
      ['5-circuits', '/routes'],
      ['6-factures', '/invoices'],
      ['7-parametres', '/settings/appearance'],
    ];
    for (const [name, url] of screens) {
      await page.goto(`${WEB}/${locale}${url}`);
      await shoot(page, `${locale}-${name}.png`);
    }
    await page.goto(`${WEB}/${locale}/dashboard`);
    await page.waitForLoadState('networkidle').catch(() => undefined);
    const trigger = page.locator('[data-account-menu]').first();
    if (await trigger.count()) await trigger.click();
    else await page.getByRole('button', { name: /compte|account|حساب/i }).first().click().catch(() => undefined);
    await shoot(page, `${locale}-8-menu-du-compte.png`);
    await context.close();
  }
  await browser.close();
})().catch((error) => {
  console.error(error);
  process.exit(1);
});
