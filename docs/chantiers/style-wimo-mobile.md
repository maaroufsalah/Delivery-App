# Chantier « Style Wimo sur le mobile » et lien fixe de l'application

Même fonctionnement, mêmes écrans, mêmes règles et mêmes calculs : seul l'affichage change, piloté par
Paramètres > Apparence > Style (`appearance.style`, lu sur `GET /public/company` au démarrage et à chaque retour au
premier plan). « Classique » rend l'application d'origine, à l'identique (SpeedyTrans) ; « Wimo » :

| Élément | Style Wimo | Fichier |
| --- | --- | --- |
| Police | Poppins (400, 500, 600, 700), chargée par `expo-font` au démarrage si le style Wimo est choisi | `src/theme/tenant-theme.tsx`, `src/theme/rn-text.tsx` |
| Palette | primaire de la société (bleu Wimo) ; en clair, fond `#F1F5FC`, texte `#0B1A3A`, secondaire `#5A6886`, filets `#E0E7F3` | `src/theme/wimo-style.tsx` |
| Connexion | écran bleu, logo sur carte blanche, cercles et route stylisée, formulaire dans une feuille blanche arrondie | `src/components/wimo-login.tsx` |
| Accueil livreur | bandeau bleu arrondi : « Bonjour, prénom », cloche, avatar ; « Votre journée » et les trois chiffres du jour en cartes horizontales | `app/(courier)/home.tsx` |
| Cartes et listes | coins 14 px, ombre bleu nuit (au lieu du seul filet) | `src/ui/surfaces.tsx` |
| Barre basse | fond bleu arrondi en haut, icônes blanches, onglet actif dans une pastille blanche, bouton Scanner blanc | `src/ui/bottom-bar.tsx` |
| Icônes | Phosphor (jeu d'icônes Wimo, chantier précédent) | `src/components/app-icon.tsx` |
| Splash et icône | ceux de Wimo (`assets/splash.png`, `icon.png`, `adaptive-icon.png`), vérifiés | `app.json` |

**Poppins partout.** React Native n'a pas de police par défaut réglable : les écrans importent `Text` et `TextInput`
de `@/theme/rn-text` (une ligne d'import par fichier) au lieu de `react-native`. Ce module réexporte tout React Native
et ne remplace que ces deux composants : en style classique ils rendent le composant d'origine avec les mêmes
propriétés ; en style Wimo ils posent la famille Poppins de la graisse demandée (`fontWeight` ou classe `font-*`).

**Livraison mobile.** Aucun changement natif : `expo-font` fait partie d'Expo (déjà dans l'APK) et les polices sont des
fichiers JavaScript/ressources de la mise à jour. Mise à jour OTA, canal `preview`, runtime 1.0.0 (APK versionCode 5).

**Captures.** La CI construit la version web de l'application (`expo export --platform web`, taille téléphone 390×844)
et capture 5 écrans (connexion, accueil livreur, colis, circuits, profil) en style Classique (`avant`) puis Wimo
(`apres`) : artefact `captures-mobile-wimo`. La version web ne sert qu'aux captures (`web/secure-store.ts` y remplace le
coffre natif).

## Lien fixe de l'application

- `https://new.wimodelivery.ma/app/wimo-delivery.apk` : servi par le web (`frontend/src/app/app/[file]/route.ts`) depuis
  `/opt/wimo-delivery/downloads` (volume en lecture seule), type `application/vnd.android.package-archive`,
  `Cache-Control: no-store`. À côté : `wimo-delivery-previous.apk` et `version.json` (`versionCode`, `build`, `date`,
  `size`, `sha256`). Trois noms permis, rien d'autre.
- Le workflow « Mobile APK » (option « publish », oui par défaut) télécharge l'APK du build EAS et le dépose par SSH avec
  une clé dédiée (secrets `APK_UPLOAD_*`) dont la seule commande permise est `deploy/apk-receive.sh` (`restrict`,
  commande forcée) : contrôle de taille et d'archive, rotation vers `-previous`, `version.json`, rien d'autre gardé.
- Une mise à jour OTA ne change pas le fichier : le lien ne change qu'à chaque nouvel APK.
- Le lien affiché vient d'un paramètre (Paramètres > Apparence > Application mobile, `mobileApp.url`) : bouton
  « Télécharger l'application » sur la page de connexion et dans le menu du compte, QR code du même lien
  (`GET /api/public/mobile-app/qr`). Vide : aucun bouton. Au passage en production, changer le paramètre, sans code.
