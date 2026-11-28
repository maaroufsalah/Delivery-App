// Captures du MOBILE en CI (version web de l'application, taille téléphone) — chantier « Style Wimo sur le mobile ».
// 5 écrans : connexion, accueil livreur, colis, circuits, profil. PHASE nomme le sous-dossier (avant / apres).
//   APP=http://localhost:8081 COURIER_EMAIL=… COURIER_PASSWORD=… OUT=captures-mobile PHASE=avant \
//   NODE_PATH=<dossier où playwright est installé> node scripts/mobile-screenshots.cjs
const fs = require('node:fs');
const path = require('node:path');
const { chromium } = require('playwright');

const APP = process.env.APP ?? 'http://localhost:8081';
const OUT = path.join(process.env.OUT ?? 'captures-mobile', process.env.PHASE ?? 'avant');

async function shoot(page, file) {
  await page.waitForLoadState('networkidle').catch(() => undefined);
  await page.waitForTimeout(1500);
  await page.screenshot({ path: path.join(OUT, file), fullPage: false });
  console.log('  capture', path.join(OUT, file));
}

(async () => {
  fs.mkdirSync(OUT, { recursive: true });
  const browser = await chromium.launch();
  const context = await browser.newContext({
    viewport: { width: 390, height: 844 },
    deviceScaleFactor: 2,
    isMobile: true,
    hasTouch: true,
    locale: 'fr-FR',
  });
  const page = await context.newPage();
  page.on('pageerror', (error) => console.log('  erreur page :', error.message));
  page.on('console', (message) => {
    if (['warning', 'error'].includes(message.type())) console.log(`  console ${message.type()} :`, message.text().slice(0, 300));
  });
  await page.goto(`${APP}/login`);
  await page.locator('input').first().waitFor({ timeout: 60_000 });
  await shoot(page, '1-connexion.png');
  // Contrôle de la police : la famille calculée d'un titre, et les polices chargées par la page.
  const fonts = await page.evaluate(async () => {
    await document.fonts.ready;
    const title = [...document.querySelectorAll('div')].find((node) => node.childElementCount === 0 && /Connexion|Bienvenue/.test(node.textContent ?? ''));
    return { title: title ? getComputedStyle(title).fontFamily : null, loaded: [...document.fonts].filter((f) => f.status === 'loaded').map((f) => f.family) };
  });
  console.log('  police :', JSON.stringify(fonts));

  const inputs = page.locator('input');
  await inputs.nth(0).fill(process.env.COURIER_EMAIL ?? '');
  await inputs.nth(1).fill(process.env.COURIER_PASSWORD ?? '');
  await page.getByText('Se connecter', { exact: true }).last().click();
  await page.waitForURL(/\/home/, { timeout: 60_000 }).catch(() => undefined);
  await shoot(page, '2-accueil-livreur.png');
  const homeFont = await page.evaluate(() => {
    const node = [...document.querySelectorAll('div')].find((el) => el.childElementCount === 0 && (el.textContent ?? '').trim() === 'Que veux-tu faire ?');
    return node ? { family: getComputedStyle(node).fontFamily, inline: node.getAttribute('style'), cls: node.className } : null;
  });
  console.log('  police accueil :', JSON.stringify(homeFont), JSON.stringify(await page.evaluate(() => [...document.fonts].map((f) => `${f.family}:${f.status}`))));

  for (const [name, route] of [
    ['3-colis', '/parcels'],
    ['4-circuits', '/circuits'],
    ['5-profil', '/profile'],
  ]) {
    await page.goto(`${APP}${route}`);
    await shoot(page, `${name}.png`);
  }
  await browser.close();
})().catch((error) => {
  console.error(error);
  process.exit(1);
});
