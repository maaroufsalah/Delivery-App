# Chantier « Identité Wimo » : menu, icônes, libellés, compte en haut à droite

> 2026-11-28, branche `feat/identite-wimo`. Affichage seulement : aucune règle métier ni aucun calcul ne lit ces réglages.

## 0. Bug du menu (profil Essentiel Wimo)

- **Cause** : les interrupteurs n'étaient lus qu'au rendu initial. Le layout racine (avec le menu) n'est pas re-rendu
  pendant la navigation, et `/public/company` restait 60 s en cache côté web ; le profil ayant été appliqué par l'API, ce
  cache n'était pas invalidé. Un onglet ouvert avant le profil gardait Factures clients pro, Chèques reçus, Bons de
  versement, Ordres de virement et Petite caisse jusqu'à un rechargement complet (le rendu serveur, lui, était juste).
- **Correction** : redirection côté serveur des pages cachées (`proxy.ts`, cache 10 s), réglages relus par le navigateur
  (retour sur l'onglet, chaque minute) et à chaque rendu serveur, cache web 10 s ; tuile OV et bloc chèques des tableaux
  de bord financiers soumis à leur interrupteur.
- **Test** : `scripts/recette-fonctionnalites.sh` (job CI `recette`) : tous les interrupteurs coupés, pour chacun ni
  entrée de menu ni page accessible (redirection vers le tableau de bord), puis profil Complet : tout revient.

## 1-4. Paramètres ajoutés (Paramètres > Apparence, section « Apparence de l'espace », administrateur)

| Réglage | Valeurs | Défaut | Classique | Wimo |
| --- | --- | --- | --- | --- |
| Position du compte (`appearance.accountPosition`) | En haut à droite / En bas du menu | haut à droite | bas du menu | haut à droite |
| Jeu d'icônes (`appearance.iconSet`) | Classique (Lucide) / Wimo (Phosphor, bicolore) | Classique | Classique | Wimo |
| Style (`appearance.style`) | Classique / Wimo | Classique | Classique | Wimo |
| Libellés (`labels.overrides`, onglet Libellés) | par clé, fr / ar / en | aucun | aucun | préréglage ci-dessous |

- Compte en haut à droite : cloche (badge des non lues), langue, thème, avatar et prénom ; menu : nom, e-mail, Mon
  profil, Mot de passe, Paramètres, Déconnexion (rouge). Le pied de la barre ne garde que « Réduire le menu ».
- Icônes : une table unique `packages/shared/src/icon-map.ts` (85 icônes, aucune tirelire) pour le menu, les onglets
  Paramètres, les cartes du tableau de bord, les boutons d'action (composant `Button`), la cloche et le compte ; sur le
  mobile : tuiles, menus « Plus », barre du bas, lignes de liste.
- Style Wimo : barre latérale bleu Wimo, sections en majuscules espacées, cartes à coins plus serrés et ombre bleutée,
  en-têtes de tableaux non pleins (texte bleu sur fond clair), police Poppins (Google Fonts via `next/font`), page de
  connexion propre (panneau bleu, logo, accroche, formulaire à droite).
- Préréglages : `POST /settings/identity-preset` `classique` (rendu d'origine, aucun libellé) ou `wimo`.
- Web et mobile lisent tout dans `GET /public/company` (`appearance`, `labels`) : le mobile sans nouvel APK.

## Libellés changés par le préréglage Wimo (noms de l'ancien Wimo Laravel)

| Clé | Avant | Wimo (fr) |
| --- | --- | --- |
| `nav.sections.billing` | Facturation & règlement | Facturation et règlement |
| `nav.sections.returns` | Retours | Gestion des retours |
| `nav.items.routes` | Circuits | Boxes |
| `routes.title` | Circuits | Boxes |
| `nav.items.clients` | Clients | Gestion clients |
| `nav.items.couriers` | Livreurs | Gestion livreurs |
| `accounts.couriers.title` | Livreurs | Gestion livreurs |
| `nav.items.storage` | Entreposages | Entreposage |
| `warehouse.storage.title` | Entreposages | Entreposage |
| `nav.items.remittances` | Caisse | Recettes livreurs |
| `nav.items.payments` | Règlements | Historique des règlements |
| `finance.payments.title` | Règlements | Historique des règlements |
| `nav.items.pricing` | Tarifs | Tarifications |
| `referential.pricing.title` | Tarifs | Tarifications |
| `nav.items.returnsPending` | Colis à retourner | Chercher le retour |
| `returns.pending.title` | Colis à retourner | Chercher le retour |
| `nav.items.returnHandovers` | Remises des livreurs | Retours livreurs |
| `nav.items.returnSlips` | Bons de retour | Retours clients |
| `public.track.title` | Suivre un colis | Suivi |
| `status.picked-up` | Colis ramassé | Colis Ramassée |
| `status.shipped` | Expédié | Expedié |
| `status.no-answer-1` | 1er appel sans réponse | 1er appel Pas de réponse |
| `status.no-answer-2` | 2e appel sans réponse | 2eme appel Pas de réponse |
| `status.no-answer-3` | 3e appel sans réponse | 3eme appel Pas de réponse |
| `status.no-answer-1-sms` | 1er appel sans réponse + SMS | 1er appel Pas de réponse + SMS |
| `status.no-answer-2-sms` | 2e appel sans réponse + SMS | 2eme appel Pas de réponse + SMS |
| `status.recovered-by-courier` | Récupéré par le livreur | Récupéré par livreur |
| `status.voicemail` | Boîte vocale | Boite vocale |
| `status.wrong-destination` | Envoi erroné (faute destination) | Envoi erroné (Faute destination) |

« Traking » de Laravel devient « Suivi » (`public.track.title`). Les valeurs ar et en du préréglage ne sont posées que là
où le nom Wimo change le sens (Boxes, Gestion clients, Gestion livreurs, Gestion des retours, Recettes livreurs, Suivi) ;
ailleurs, le texte par défaut de la langue reste.
