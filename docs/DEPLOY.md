# Déploiement — Wimo-Delivery (.NET)

## État de la recette

new./api-new.wimodelivery.ma est la **recette (UAT) de Wimo** : données réelles reprises de Wimo Laravel le 2026-11-28.
La production viendra plus tard sur un autre domaine, avec le même script de reprise.

| | |
| --- | --- |
| Mise en ligne | 2026-11-24 (bascule depuis NestJS) ; `e692511` le 2026-11-25 ; `b80f0aa` le 2026-11-27 ; `d762905`, `dede4cb`, `a551821` et `e1f2aa9` le 2026-11-28 ; **`690e40b` le 2026-11-28 à 19h55 UTC** |
| Domaines | https://new.wimodelivery.ma (web), https://api-new.wimodelivery.ma (API) ; nginx inchangé |
| Commit déployé | images `690e40b` (`main`, #32 : style Wimo du mobile, lien fixe de l'APK) ; checkout détaché dans `/opt/wimo-delivery/app-dotnet` ; précédent : `e1f2aa9` |
| Images | `wimo-delivery-dotnet-api:690e40b` (contient `LegacyImport.dll`), `wimo-delivery-dotnet-web:690e40b` ; celles de `e1f2aa9` et `a551821` sont gardées (rollback) |
| Pile Docker | projet `wimo-delivery-dotnet` : `deploy/docker-compose.prod.yml` + `/opt/wimo-delivery/app-dotnet.env` (600, hors Git) |
| Ports | web `127.0.0.1:3102`, api `127.0.0.1:3103` |
| Base | `wimo_dotnet` (conteneur `wimo-delivery-dotnet-postgres-1`, volume `wimo-delivery-dotnet-postgres-data`) ; pièces jointes : volume `wimo-delivery-dotnet-uploads-data` |
| Migrations EF | `InitialSchema`, `RemittanceOneOpenPerCourier`, `CarryOverNegativeInvoices`, `20261127235229_LegacyImport`, **`20261128123414_PartnerApi`** (additive : `partners`, `partner_calls`) |
| Recette | `690e40b` : CI verte (pile complète : `recette.sh` et `recette-fonctionnalites.sh` PASS, captures mobiles) ; sur la recette : `/app/wimo-delivery.apk` 200 (sha256 identique), `/api/health` 200, bouton de téléchargement présent ; `recette.sh` non rejoué sur le VPS (pas de super-admin de recette, affichage seulement). `e1f2aa9`, 2026-11-28, profils Essentiel Wimo et identité Wimo : `scripts/recette.sh --cleanup` PASS **66/66**, `scripts/recette-fonctionnalites.sh` PASS **57/57** (menu et pages de chaque interrupteur ; profil d'origine remis), `scripts/recette-partenaires.sh` PASS. Tout ce que les passages ont créé est supprimé, super-admin de recette supprimé, `SEED_ADMIN_*` vidés |
| Sauvegarde | quotidienne 03h30 (root, `/etc/cron.d/wimo-delivery-backup` → `/opt/wimo-delivery/backup.sh` → `app-dotnet/deploy/backup.sh`), dumps `backups/wimo_dotnet_*.dump` vérifiés par `pg_restore -l`, rotation 14 jours |
| Ancienne pile NestJS | **retirée** le 2026-11-28 : dump final `backups/wimo_nestjs_final_20261128_121804.dump` (559 Ko, 91 tables, sha256 `a91bac40923a8ef7…`), puis conteneurs, images, volumes (base et pièces jointes, vide) et réseau supprimés ; le retour à NestJS n'est plus possible que par restauration de ce dump |
| Dumps | avant `690e40b` : `backups/wimo_dotnet_avant-690e40b_20261128_205228.dump` (sha256 `bfbfd9571b2a621d…`) ; avant `e1f2aa9` : `backups/wimo_dotnet_avant-e1f2aa9_20261128_160343.dump` (sha256 `44993d6df4b51d5a…`) ; avant `a551821` : `backups/wimo_dotnet_avant-a551821_20261128_140019.dump` (sha256 `b2c4d65c86b74905…`) ; avant `dede4cb` : `backups/wimo_dotnet_avant-dede4cb_20261128_131801.dump` (sha256 `23d2e228deca6159…`) ; avant la reprise rafraîchie : `backups/wimo_dotnet_avant-reprise-laravel_20261128_132644.dump` ; avant `d762905` : `backups/wimo_dotnet_avant-d762905_20261128_011819.dump` ; avant la première reprise : `backups/wimo_dotnet_avant-reprise-laravel_20261128_013530.dump` |
| Disque | 2026-11-28 : 5,9 Go libres (92 %) au départ ; pile NestJS retirée, images `e692511` et `b80f0aa` supprimées, `docker builder prune -f` : **17 Go libres (78 %)** après le déploiement. Le reste appartient aux autres projets du VPS (non touchés) |

### Configuration Wimo (2026-11-28, `dede4cb`)

- **Profil « Essentiel Wimo » appliqué** (Paramètres > Fonctionnalités, réglage `features.disabled`). Caché : Client Pro et
  factures Pro, bons de versement, TVA, BL, cartons, imports Excel, modes salaire livreur, stock livreur, petite caisse,
  chèques, ordres de virement, prestataires (jetons). Visible : le menu de Wimo Laravel (tableau de bord, colis et
  échanges, bons de dépôt et de ramassage, circuits, retours, facturation clients et livreurs, caisses, warehouse,
  comptes, réclamations, référentiel, actualités). Revenir au profil « Complet » : un clic, aucune donnée touchée.
- **Données existantes d'une fonctionnalité cachée : aucune** (0 client Pro, 0 taux de TVA, 20 livreurs tous à la
  commission, 0 chèque, 0 bon de versement, 0 OV, 0 mouvement de petite caisse, 0 BL, 0 colis multi-cartons, 0 jeton
  prestataire). Frais de ramassage et d'échec : 0, repris de Laravel, inchangés.
- **Contrôle d'argent : zéro écart.** `scripts/money-snapshot.sh` avant et après le profil (209 lignes : par client COD,
  frais, factures et règlements ; par livreur caisses, lignes, commissions, relevés ; totaux OV, BV, chèques, petite
  caisse ; facturables de chaque client, solde de chaque livreur, tableaux de bord financiers calculés par l'API),
  `diff` vide. Fichiers sous `.runtime/argent/` (700).
- **Reprise rafraîchie** (13h26 UTC, `reprise-laravel.sh`) : la recette des données reprises comparait à la production
  Laravel en direct, qui avait créé 28 colis et 2 factures depuis 01h35 ; contrôles d'argent zéro écart, puis
  `recette-reprise.sh` PASS. Un échantillon (facture 209) ne diffère que par l'ordre de sa liste de colis (mêmes 92).
- **API partenaires** : 10 partenaires repris avec leurs jetons Laravel (empreintes comparées une à une : identiques),
  tous actifs : Riyalto Express, Amadex, Sonarpin (ex-Boraq, route `boraq` gardée), Trendlivraison (`trend`), Livre24,
  Metalivraison, JM Pro Marrakech, Ibex Agadir, Sonarpin Tanger, Colivraison24. Relancer : `sh app-dotnet/deploy/reprise-partenaires.sh`.
  Journal et alias : Paramètres > Partenaires API. Bascule de `wimodelivery.ma` : voir plus bas (nginx non touché).
- **API partenaires toujours active** (`a551821`) : `/api/partner/*` et ses alias ne dépendent d'aucun interrupteur
  (« Prestataires » ne cache que l'écran des jetons). Un état partenaire valide est toujours appliqué : flux habituel,
  sinon correction de statut de l'administrateur (le colis quitte ses circuits ouverts ; argent, RF- et frais d'échec
  habituels) ; colis remboursé, facturé, versé ou remis en caisse confirmée : 409 avec le motif. « Retourné » sur un
  colis d'un circuit parti (4 cas JmproMarrakech) : 200. Rejouer sur la pile déployée (aucun colis réel touché) :
  `PSQL="docker exec -i wimo-delivery-dotnet-postgres-1 psql -U wimo -d wimo_dotnet" API=https://api-new.wimodelivery.ma/api bash app-dotnet/scripts/recette-partenaires.sh`

### Identité Wimo (2026-11-28, `e1f2aa9`)

- **Préréglage d'identité « Wimo » appliqué** (Paramètres > Apparence > Préréglages) : compte en haut à droite (cloche,
  langue, thème, avatar et prénom), icônes Wimo (Phosphor), style Wimo (barre bleue, cartes, en-têtes de tableaux clairs,
  Poppins, page de connexion propre), 29 libellés de l'ancien Wimo Laravel (liste : `docs/chantiers/identite-wimo.md`).
  Revenir au rendu d'origine : préréglage « Classique ». Affichage seulement.
- **Contrôle d'argent : zéro écart** (`money-snapshot.sh` avant / après le préréglage, 209 lignes, `diff` vide).
- **Menus et interrupteurs** : pages cachées redirigées côté serveur, réglages relus toutes les 10 s (le menu ne garde
  plus d'entrée d'une fonctionnalité cachée) ; vérifié par `scripts/recette-fonctionnalites.sh` (CI et recette).
- **Captures** avant / après (8 écrans, fr et ar) : artefact `captures-identite-wimo` du run CI
  https://github.com/maaroufsalah/Delivery-App/actions/runs/46162114064 (30 jours).

### Style Wimo du mobile et lien fixe de l'application (2026-11-28, `690e40b`)

- **Mobile, style Wimo** (piloté par Paramètres > Apparence > Style, déjà « Wimo » sur la recette ; « Classique »
  inchangé) : police Poppins, surfaces bleutées, connexion propre à Wimo, en-tête d'accueil bleu (salutation, chiffres
  du jour en cartes horizontales), cartes à coins et ombres différents, barre basse bleue à pastille active. Splash et
  icône : ceux de Wimo (vérifiés). Détail : `docs/chantiers/style-wimo-mobile.md`.
- **Mise à jour OTA** (aucun changement natif) : workflow « Mobile OTA », canal `preview`, runtime 1.0.0, groupe
  `5366404f-1c21-41a3-b35a-787dc928680e`, run https://github.com/maaroufsalah/Delivery-App/actions/runs/46183444497 ;
  l'APK versionCode 5 la reçoit au prochain lancement.
- **Captures** avant (Classique) / après (Wimo), 5 écrans (connexion, accueil livreur, colis, circuits, profil) :
  artefact `captures-mobile-wimo` du run CI https://github.com/maaroufsalah/Delivery-App/actions/runs/46182324587 (30 jours).
- **Lien fixe de l'application : https://new.wimodelivery.ma/app/wimo-delivery.apk** (versionCode 5, build
  `131a4d87`, 127 Mo, sha256 `98983d0c9d2901c0…`), avec `/app/version.json` ; servi par le web depuis
  `/opt/wimo-delivery/downloads` (volume en lecture seule), `application/vnd.android.package-archive`, `no-store`.
  Le workflow « Mobile APK » (option « publish ») y dépose chaque nouvel APK : l'ancien devient
  `wimo-delivery-previous.apk`, rien d'autre n'est gardé. Clé de dépôt dédiée (secrets `APK_UPLOAD_KEY`,
  `APK_UPLOAD_KNOWN_HOSTS`, `APK_UPLOAD_TARGET`, `APK_UPLOAD_PORT`), limitée par `authorized_keys` de `deploy-wimo`
  (`restrict`, commande forcée `app-dotnet/deploy/apk-receive.sh`) : toute autre commande est refusée (vérifié).
  Une mise à jour OTA ne change pas le fichier.
- **Paramètre « Application mobile »** (Paramètres > Apparence, réglage `mobileApp.url`) =
  `https://new.wimodelivery.ma/app/wimo-delivery.apk` : bouton « Télécharger l'application » sur la page de connexion
  et dans le menu du compte, QR code du même lien (`/api/public/mobile-app/qr`). Au passage en production : changer ce
  paramètre, sans code ; vide = aucun bouton.

### Reprise Wimo Laravel (2026-11-28, 01h35 UTC)

Source : dump Laravel `wimo-laravel_20261128_013530.sql.gz` (mysqldump `--single-transaction`, lecture seule ; aucune
écriture ni aucun redémarrage de `/opt/wimo-wimo`). Données personnelles : uniquement sous
`/opt/wimo-delivery/.runtime/laravel-reprise/` (700) — dumps, CSV, rapports `rapport-dry-run.md` et `rapport-apply.md`,
relevés de contrôle. Correspondance des tables et des 38 statuts : `docs/migration/laravel-mapping.md`.

| Entité | Laravel (lues) | Importées | Rejetées (raison) |
| --- | ---: | ---: | --- |
| Colis | 2 193 | 2 029 | 164 supprimés dans Laravel |
| Historique des statuts | 10 274 | 9 969 | 305 de colis supprimés |
| Bons de ramassage et de dépôt | 492 | 488 | 4 de vendeurs supprimés |
| Circuits | 634 | 634 | — (48 gardés ouverts, colis encore en cours ; les autres clos) |
| Factures clients | 184 | 184 | — |
| Règlements | 181 | 176 | 5 de factures supprimées dans Laravel (ids 1 à 5) |
| Factures livreurs (relevés) | 1 | 1 | — |
| Recettes (caisses) | 276 | 276 | — (2 brouillons plus anciens d'un même livreur → « Annulé ») |
| Échanges ECH- | 10 | 7 | 3 dont le colis ou l'origine est supprimé |
| Comptes | 83 | 59 | 11 supprimés, 10 partenaires API, 2 e-mails en double, 1 vendeur sans fiche |
| Vendeurs / livreurs | 40 / 26 | 34 / 20 | supprimés ou sans compte |
| Villes / quartiers | 464 / 10 164 | 455 / 9 540 | 9 villes supprimées ; quartiers de villes supprimées, doublons fusionnés |
| Remises / grilles livreur / tarifs | 184 / 345 / 5 711 | 162 / 320 / 443 | sans prix, doublons, villes supprimées |
| Compteurs de colis (jour, départ, arrivée) | — | 1 257 | factures, circuits, bons, recettes : codes Laravel aléatoires, aucun compteur à repositionner |

- **Contrôles d'argent : zéro écart** (133 lignes) contre une copie MariaDB isolée du même dump : par client, nombre,
  COD, frais et net des factures, règlements, COD et frais des colis ; par livreur, encaissé, commissions et net des
  recettes, factures livreur ; colis par statut. Rejoués après les tests fonctionnels : toujours zéro écart.
- **Échantillons : 26/26 identiques** champ par champ (10 colis dont 2 échanges et 2 retours, 5 clients, 5 livreurs,
  3 factures, 3 circuits).
- **Statuts tranchés au plus proche** : 36 « 3eme appel + SMS » → 33 (4 colis) ; 15 → 16 et 30 → 7 (aucun colis).
- **Mots de passe** : empreintes bcrypt `$2y$` copiées telles quelles, vérifiées puis refaites en argon2id à la première
  connexion ; `wimo@gmail.com` reste l'administrateur principal (mot de passe inchangé).
- **Réglages repris de Laravel** : frais de ramassage et frais d'échec à 0 (comme Wimo Laravel) ; la validation d'un bon
  n'ouvre donc plus de facture brouillon avec des frais de ramassage.
- **Documents importés** : factures validées ou payées, règlements, caisses reçues, relevé livreur validé, circuits et
  bons clos portent `importedAt` et ne se modifient pas ; les brouillons Laravel restent vivants dans .NET.

**Relancer la reprise** (rafraîchir la recette, ou la future production) : sur le VPS, depuis `/opt/wimo-delivery`,

```bash
sh app-dotnet/deploy/reprise-laravel.sh               # dump frais, copie isolée, sauvegarde, essai, application, contrôles
sh app-dotnet/deploy/reprise-laravel.sh --dry-run-only # essai à blanc seul
```

Relançable sans doublon (`legacy_mappings`) : une relance ne réécrit que ce qui a changé côté Laravel. Un écart d'argent
restaure la sauvegarde prise juste avant et arrête le script. Puis rejouer la recette des données importées :

```bash
PSQL="docker exec -i wimo-delivery-dotnet-postgres-1 psql -U wimo -d wimo_dotnet" API=https://api-new.wimodelivery.ma/api   ADMIN_EMAIL=… ADMIN_PASSWORD=… bash app-dotnet/scripts/recette-reprise.sh
```

### Rollback (exact)

```bash
ssh wimo-vps
cd /opt/wimo-delivery
docker compose -p wimo-delivery-dotnet -f app-dotnet/deploy/docker-compose.prod.yml --env-file app-dotnet.env stop api web
# Pile NestJS retirée le 2026-11-28 : la relancer demande de reconstruire ses images et de restaurer
# backups/wimo_nestjs_final_20261128_121804.dump. Le retour arrière normal est le commit .NET précédent (ci-dessous).
curl -s https://api-new.wimodelivery.ma/health
```

Les données écrites dans la pile .NET depuis la bascule ne remontent pas dans l'ancienne base.

Revenir au commit .NET précédent (`e1f2aa9`, images gardées) :

```bash
cd /opt/wimo-delivery/app-dotnet && git checkout -q --detach e1f2aa9
sed -i 's/^APP_VERSION=.*/APP_VERSION=e1f2aa9/' ../app-dotnet.env
docker compose -p wimo-delivery-dotnet -f deploy/docker-compose.prod.yml --env-file ../app-dotnet.env up -d --no-build api web
```

### Redéployer un nouveau commit

```bash
cd /opt/wimo-delivery/app-dotnet && git fetch -q origin main && git checkout -q --detach <sha>
sed -i 's/^APP_VERSION=.*/APP_VERSION=<sha court>/' ../app-dotnet.env
C="docker compose -p wimo-delivery-dotnet -f deploy/docker-compose.prod.yml --env-file ../app-dotnet.env"
$C build api && $C build web       # l'un après l'autre : mémoire du VPS
$C up -d --no-build                # migrations EF appliquées au démarrage de l'API
```

Le VPS ne commite ni ne pousse jamais.

### Rejouer la recette

Elle demande un super-admin temporaire.
1. Mettre `SEED_ADMIN_EMAIL=recette-admin@wimodelivery.ma` et un `SEED_ADMIN_PASSWORD` dans `app-dotnet.env`, puis `up -d api` (le seed crée le compte).
2. Lancer sur le VPS :
   ```bash
   CLEANUP_PSQL="docker exec -i wimo-delivery-dotnet-postgres-1 psql -U wimo -d wimo_dotnet"    API=https://api-new.wimodelivery.ma/api WEB=https://new.wimodelivery.ma ADMIN_EMAIL=… ADMIN_PASSWORD=…    bash app-dotnet/scripts/recette.sh --cleanup
   ```
   Tout ce que le passage crée est supprimé en base, et les compteurs reviennent à leur valeur d'avant si personne n'a numéroté pendant le passage.
3. Supprimer ensuite le super-admin de recette (`users`, `user_roles`, `refresh_sessions`, `audit_logs` de ce compte), puis vider `SEED_ADMIN_*` et `up -d api`.

## API partenaires : bascule de wimodelivery.ma (à appliquer au passage en production)

L'API .NET sert déjà le contrat Laravel (`/api/partner/colis/state`, `/api/partner/colis/states`, anciennes routes
`riyalto|amadex|boraq|trend`, plus `sonarpin`), avec les jetons repris (`deploy/reprise-partenaires.sh`). Les partenaires
n'ont rien à changer : seul le vhost de `wimodelivery.ma` (aujourd'hui Laravel) doit envoyer `/api/partner/` à l'API
.NET. **Rien n'est appliqué** : nginx et le DNS restent intacts tant que la production n'est pas basculée ; le diff est
à montrer avant toute modification de `/etc/nginx`.

```nginx
# Dans le server { } de wimodelivery.ma (HTTPS), AVANT le location / de Laravel :
location ^~ /api/partner/ {
    proxy_pass http://127.0.0.1:3103;          # API .NET : /api/partner/... tel quel
    proxy_http_version 1.1;
    proxy_set_header Host $host;
    proxy_set_header X-Real-IP $remote_addr;
    proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;   # débit 60/min par adresse réelle
    proxy_set_header X-Forwarded-Proto $scheme;
    proxy_read_timeout 30s;
}
```

Avant la bascule : relancer `sh app-dotnet/deploy/reprise-partenaires.sh` (jetons frais), vérifier
`curl -s -H "Authorization: Bearer <jeton>" https://api-new.wimodelivery.ma/api/partner/colis/states` (35 états), puis
`nginx -t && systemctl reload nginx`. Retour arrière : retirer le bloc et recharger nginx (Laravel reprend la main).

## Ce qui reste

1. **APK Wimo** : construit le 2026-11-28 sur `main` `a551821` (workflow « Mobile APK », typecheck puis EAS, profil
   `preview`, API `https://api-new.wimodelivery.ma`) : build `131a4d87-03dd-4dce-9ba5-ccd6b3b3324d`, versionCode 5,
   version 1.0.0. APK : https://expo.dev/artifacts/eas/p9lMu4RRUenNMQPYVjJdRCEJFTL7N53Dn8ZiQvfjMNs.apk
   (fiche : https://expo.dev/accounts/maaroufsalaheddine/projects/wimo-delivery/builds/131a4d87-03dd-4dce-9ba5-ccd6b3b3324d).
   Reconstruire : Actions > Mobile APK > Run workflow. Les fonctionnalités cachées se lisent au démarrage, sans nouvel APK.
   **Mise à jour OTA** (sans réinstallation, JavaScript seulement, même runtime 1.0.0) : workflow « Mobile OTA »
   (typecheck puis `eas update`, canal `preview`). Publiée le 2026-11-28 sur `main` `e1f2aa9` (icônes Wimo, libellés,
   fonctionnalités) : groupe `99755956-ac00-4aea-bdf9-05f32e70d2a3`, run
   https://github.com/maaroufsalah/Delivery-App/actions/runs/46163824011 ; l'APK versionCode 5 la reçoit au prochain
   lancement. Aucun changement natif : pas de nouvel APK. Le 2026-11-28 sur `690e40b` (style Wimo du mobile) : groupe
   `5366404f-1c21-41a3-b35a-787dc928680e`. **Lien fixe** : https://new.wimodelivery.ma/app/wimo-delivery.apk (voir
   « Style Wimo du mobile »).
2. **Pile NestJS** : retirée le 2026-11-28 (dump final gardé). Reste : supprimer `backup-nestjs.sh` et nettoyer la
   rotation des anciens `backups/wimo_*.dump`.
3. **Bascule future vers app.wimodelivery.ma** :
   - certificat et vhost nginx (diff à montrer avant toute modification de `/etc/nginx`) ;
   - `WEB_ORIGIN` et `PUBLIC_API_URL` ;
   - reconstruction de l'image web (`NEXT_PUBLIC_API_URL` est figé au build).
4. **`LUCKYPENNY_LICENSE_KEY`** (licence MediatR / AutoMapper) : absente de `app-dotnet.env`. Sans elle, l'API tourne mais journalise un avertissement de licence. À renseigner, puis `up -d api`.
5. **Lint web** : `frontend/scripts/check-messages.mjs` échoue sur 15 tirets cadratins des catalogues de traduction (hérités de Speedy, déjà présents avant `e692511`) — à corriger dans un chantier dédié.
