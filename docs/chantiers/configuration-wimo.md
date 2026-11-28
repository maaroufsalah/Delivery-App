# Chantier « Configuration Wimo » : fonctionnalités paramétrables + API partenaires

> 2026-11-28, branche `feat/configuration`. Recette : new./api-new.wimodelivery.ma.

## 0. Disque du VPS

- Pile NestJS de Wimo-Delivery retirée : dump final `backups/wimo_nestjs_final_20261128_121804.dump` (559 Ko, 91 tables,
  `pg_restore -l` vérifié, sha256 `a91bac40…`), puis conteneurs `wimo-delivery-{web,api,postgres}-1`, images
  `wimo-delivery-{api,web}:latest`, volumes `wimo-delivery-postgres-data` et `wimo-delivery-uploads-data` (vide), réseau
  `wimo-delivery_net` supprimés. Images .NET `e692511` supprimées ; `docker builder prune -f`.
- Jamais touchés : `/opt/wimo-wimo`, volumes `wimo-delivery-dotnet-*`, piles des autres projets du VPS.

## 1. Fonctionnalités paramétrables

- Catalogue (API `FeatureCatalog.cs`, web/mobile `packages/shared/src/features.ts`) : `proClients`, `codPayouts`, `vat`,
  `bl`, `cartons`, `exchanges`, `excelImports`, `returnHandovers`, `returnSlips`, `courierSalary`, `courierStock`,
  `pettyCash`, `cheques`, `transferOrders`, `warehouse`, `claims`, `announcements`, `providers`.
- Réglage `features.disabled` (absent = profil « Complet »). `GET /settings/features` (`settings.read`),
  `PUT /settings/features` `{profile}` ou `{disabled}` (super-admin). `features` publié dans `GET /public/company` : le web
  et le mobile le lisent au démarrage (mobile : avec la marque, rafraîchie au retour au premier plan, sans APK).
- API : `FeatureGateMiddleware` répond `404 Cannot POST /api/…` aux écritures d'une fonctionnalité cachée ; les lectures
  restent ouvertes (calculs, exports, tableaux de bord).
- Web : menus (back-office, vendeur, livreur), onglets de Paramètres et barre du bas filtrés ; une page cachée renvoie au
  tableau de bord (`FeatureRouteGuard`) ; éléments cachés : case, badge et carte Client Pro et TVA Pro, TVA de
  Paramètres > Finance, mode de rémunération (formulaire, colonne, relevés), saisie d'un chèque à la livraison et option
  « chèque » du paiement attendu, cartons (formulaire, compteurs), BL (case, cartes colis et livreur), échanges (bouton,
  carte), imports Excel (colis, produits, commandes, tarifs), ordres de virement (3 boutons), lien BV d'un colis, lien
  stock livreur, bandeau d'actualités, tuile petite caisse.
- Mobile : tuile et entrée petite caisse, BL, réclamations, actualités (livreur) ; réclamations, onglet warehouse,
  actions rapides réclamation et produit (vendeur).
- **Règle d'argent** : aucun moteur de calcul ne lit le réglage. Test `FeaturesContractTests` : pour chacune des 10
  fonctionnalités monétaires cachées, puis pour le profil Essentiel Wimo, une livraison, la clôture et la confirmation de
  sa caisse RF- et sa facture émise donnent exactement les montants du profil Complet.

## 2. Profil « Essentiel Wimo »

Caché : Client Pro et factures Pro, bons de versement, TVA, BL, cartons, imports Excel, modes salaire livreur, stock
livreur, petite caisse, chèques, ordres de virement, prestataires (jetons). Visible : tout le menu de Wimo Laravel
(tableau de bord, colis et échanges, bons de dépôt et de ramassage, circuits, gestion des retours, facturation clients et
livreurs, caisses, warehouse, comptes, réclamations, référentiel, actualités).

## 3. API partenaires

- `POST /api/partner/colis/state`, `GET /api/partner/colis/states`, anciennes routes `/api/partner/{riyalto|amadex|boraq|trend}/colis/state`
  (+ `sonarpin`) : mêmes champs (`code`, `state`, `comment`, `date`, lus en requête, formulaire ou JSON), mêmes corps
  (`{"success":false,"error":"unauthorized"|"validation"|"invalid_state"|"colis_not_found"|…}`, `accepted_states`,
  `note: already_applied`), mêmes codes HTTP, encodage `json_encode` ; jeton `Bearer` seul (actif ou précédent),
  60 requêtes par minute et par adresse.
- 35 états (libellés de production), normalisation Laravel, alias modifiables dans Paramètres > Partenaires API (défaut :
  ceux de Laravel). Chaque requête est évaluée seule.
- L'état s'applique par les chemins .NET : circuit en cours du livreur du colis (encaissement exact, commission, RF-),
  sinon correction de statut (bons, circuits, frais d'échec alignés), dans la même transaction ; l'historique est signé
  par le compte technique du partenaire. Commentaire nettoyé (balises, entités HTML, 255 caractères).
- Journal `partner_calls` : chaque requête (y compris jeton absent, débit dépassé), partenaire, colis, libellé reçu et
  normalisé, statut avant / après, issue et motif exact, durée.
- Rejeu des requêtes réelles de `laravel.log` (148 cas distincts, sans code colis ni adresse) : réponses identiques, avec
  le profil Complet comme avec Essentiel Wimo (l'API `partner/*` ne dépend d'aucun interrupteur ; « Prestataires » ne
  cache que l'écran des jetons).

### Écarts avec Laravel

1. (Corrigé le 2026-11-28, chantier « Avant go Wimo ».) Un état partenaire valide est toujours appliqué : par le flux
   habituel, sinon par la correction de statut de l'administrateur (le colis quitte ses circuits ouverts ; argent, RF- et
   frais d'échec habituels). « Retourné » sur un colis d'un circuit parti (4 cas JmproMarrakech) répond donc 200.
2. Seule exception : un colis dont l'argent est figé (remboursé, facturé, versé par BV, remis en caisse confirmée) répond
   `409 {"error":"state_refused","reason":"parcel-invoiced"|…}`, journalisé.
3. Colis supprimés : introuvables (Laravel les trouvait encore). Code comparé sans casse (comme MySQL).
4. `statut_date` : l'heure de réception, pas le champ `date` (gardé pour « Reporté »).
5. Partenaires : les 10 comptes Laravel à `partner_slug` sont repris (dont JmproMarrakech, IbexAgadir, SoanrpinTanger,
   Colivraison24, absents de la liste des 6 mais actifs dans les journaux), pour ne couper personne.

## 4. Livraison (2026-11-28)

- PR #26 (CI verte : api, recette), fusionnée en `dede4cb` ; déployée sur la recette (dump avant
  `wimo_dotnet_avant-dede4cb_20261128_131801.dump`), migration `PartnerApi` appliquée.
- `recette.sh --cleanup` PASS 66/66, `recette-reprise.sh` PASS 47/47 après la reprise rafraîchie (la production Laravel
  avait créé 28 colis et 2 factures depuis le dump de 01h35 ; contrôles d'argent de la reprise : zéro écart).
- Instantané d'argent avant / après le profil Essentiel Wimo (209 lignes) : **zéro écart**.
- Partenaires : 10 repris, jetons identiques à Laravel (empreintes comparées), tous actifs.
- Disque : 5,9 Go → 17 Go libres (objectif 20 Go non atteint : le reste appartient aux autres projets du VPS).
