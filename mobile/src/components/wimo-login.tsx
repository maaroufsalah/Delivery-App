import type { ReactNode } from 'react';
import { Image, KeyboardAvoidingView, Platform, ScrollView, Text, View } from '@/theme/rn-text';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import Svg, { Circle, Path } from 'react-native-svg';
import { BRAND_LOGO, BRAND_LOGO_RATIO } from '@/config/brand';
import { useTenantTheme } from '@/theme/tenant-theme';

/**
 * LA CONNEXION « WIMO » — chantier « Style Wimo sur le mobile » (Paramètres > Apparence > Style = Wimo).
 *
 * Une autre mise en page que la connexion classique : tout l'écran est bleu Wimo (la primaire de la société), le
 * logo sur une carte blanche, centré sur des cercles et une route stylisée, et le formulaire dans une feuille blanche arrondie qui
 * monte du bas. Les champs, les boutons et les gestes sont ceux de l'écran classique (passés en `children`).
 */
export function WimoLogin({
  title,
  subtitle,
  tagline,
  name,
  children,
}: {
  title: string;
  subtitle: string;
  tagline: string;
  name: string;
  children: ReactNode;
}) {
  const { tokens } = useTenantTheme();
  const insets = useSafeAreaInsets();
  const onBrand = tokens['primary-foreground'];

  return (
    <View testID="wimo-login" className="flex-1" style={{ backgroundColor: tokens.primary }}>
      <KeyboardAvoidingView behavior={Platform.OS === 'ios' ? 'padding' : undefined} className="flex-1">
        <ScrollView keyboardShouldPersistTaps="handled" contentContainerStyle={{ flexGrow: 1 }} bounces={false}>
          <View style={{ paddingTop: insets.top + 28, minHeight: 300 }} className="items-center justify-center px-8 pb-12">
            {/* Décor : deux cercles et une route en pointillés, blancs et très transparents. */}
            <View pointerEvents="none" style={{ position: 'absolute', top: 0, left: 0, right: 0, bottom: 0 }}>
              <Svg width="100%" height="100%" viewBox="0 0 360 320" preserveAspectRatio="xMidYMid slice">
                <Circle cx="320" cy="40" r="110" fill={onBrand} fillOpacity={0.08} />
                <Circle cx="30" cy="290" r="80" fill={onBrand} fillOpacity={0.07} />
                <Path
                  d="M-10 250 C 80 200, 140 280, 220 220 S 330 150, 380 190"
                  stroke={onBrand}
                  strokeOpacity={0.22}
                  strokeWidth={3}
                  strokeDasharray="10 10"
                  fill="none"
                />
              </Svg>
            </View>
            <View
              className="items-center justify-center rounded-[28px] px-6 py-5"
              // Le logo Wimo est bleu : posé sur une carte blanche, jamais sur le bleu.
              style={{ backgroundColor: '#FFFFFF', shadowColor: '#021A4A', shadowOpacity: 0.25, shadowRadius: 18, shadowOffset: { width: 0, height: 8 }, elevation: 8 }}
            >
              <Image
                source={BRAND_LOGO}
                accessibilityLabel={name}
                resizeMode="contain"
                style={{ height: 64, width: 64 * BRAND_LOGO_RATIO }}
              />
            </View>
            <Text className="mt-5 text-center text-[15px]" style={{ color: onBrand, opacity: 0.85 }}>
              {tagline}
            </Text>
          </View>

          <View
            className="flex-1 gap-6 rounded-t-[32px] px-6 pt-8"
            style={{ backgroundColor: tokens.card, paddingBottom: Math.max(insets.bottom, 16) + 16 }}
          >
            <View className="items-center gap-1">
              <View className="mb-3 h-1.5 w-12 rounded-full" style={{ backgroundColor: tokens.border }} />
              <Text className="text-[26px] font-bold" style={{ color: tokens.primary }}>
                {title}
              </Text>
              <Text className="text-center text-[15px] text-muted-foreground">{subtitle}</Text>
            </View>
            {children}
          </View>
        </ScrollView>
      </KeyboardAvoidingView>
    </View>
  );
}
