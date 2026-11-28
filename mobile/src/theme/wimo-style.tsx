import { createContext, useContext } from 'react';

/**
 * LE STYLE « WIMO » SUR LE MOBILE — chantier « Style Wimo sur le mobile ».
 *
 * Paramètres > Apparence > Style (`/public/company`, `appearance.style`) : « classic » garde le rendu d'origine,
 * à l'identique ; « wimo » change l'AFFICHAGE seulement — police Poppins, surfaces bleutées, en-tête d'accueil,
 * connexion, barre basse. Aucun écran, aucune règle ni aucun calcul ne lit ce réglage.
 *
 * Ce module n'importe pas `react-native` : le substitut de `Text` (`rn-text.tsx`) le lit, et React Native y est
 * redirigé pour tout le code de l'application.
 */
export interface WimoStyle {
  /** Le style Wimo est-il choisi ? */
  wimo: boolean;
  /** Poppins est-elle chargée ? Tant qu'elle ne l'est pas, la police du système reste en place. */
  fonts: boolean;
}

export const WimoStyleContext = createContext<WimoStyle>({ wimo: false, fonts: false });

export function useWimoStyle(): boolean {
  return useContext(WimoStyleContext).wimo;
}

/** Les quatre graisses de Poppins chargées au démarrage (noms passés à `expo-font`). */
export const POPPINS = {
  regular: 'Poppins_400Regular',
  medium: 'Poppins_500Medium',
  semibold: 'Poppins_600SemiBold',
  bold: 'Poppins_700Bold',
} as const;

/** La famille Poppins d'une graisse (`fontWeight` ou classe `font-*`). */
export function poppinsOf(weight: string | number | undefined | null): string {
  switch (String(weight ?? '')) {
    case '500':
    case 'medium':
      return POPPINS.medium;
    case '600':
    case 'semibold':
      return POPPINS.semibold;
    case '700':
    case '800':
    case '900':
    case 'bold':
    case 'extrabold':
    case 'black':
      return POPPINS.bold;
    default:
      return POPPINS.regular;
  }
}

/**
 * Les surfaces Wimo, en clair : fond bleuté, cartes blanches, texte bleu nuit. La couleur d'accent reste la
 * primaire de la société (le bleu Wimo). En sombre, les jetons du thème font le fond, comme ailleurs.
 */
export const WIMO_LIGHT = {
  background: '#F1F5FC',
  card: '#FFFFFF',
  text: '#0B1A3A',
  muted: '#5A6886',
  border: '#E0E7F3',
} as const;

/** L'ombre des cartes Wimo : bleu nuit, douce, plus marquée que le filet du style classique. */
export const WIMO_SHADOW = {
  shadowColor: '#0A1F44',
  shadowOpacity: 0.08,
  shadowRadius: 14,
  shadowOffset: { width: 0, height: 6 },
  elevation: 3,
} as const;
