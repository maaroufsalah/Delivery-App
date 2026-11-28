/**
 * `expo-secure-store` pour la version WEB de l'application, qui ne sert qu'aux captures d'écran de la CI
 * (`scripts/ci-mobile-captures.sh`) : le module natif n'existe pas dans un navigateur. Branché par `metro.config.js`
 * pour la plateforme `web` seulement ; l'APK et les mises à jour OTA (Android) gardent le vrai coffre.
 */
export const WHEN_UNLOCKED_THIS_DEVICE_ONLY = 'WHEN_UNLOCKED_THIS_DEVICE_ONLY';
export type SecureStoreOptions = Record<string, unknown>;

export async function getItemAsync(key: string): Promise<string | null> {
  return globalThis.localStorage?.getItem(key) ?? null;
}

export async function setItemAsync(key: string, value: string): Promise<void> {
  globalThis.localStorage?.setItem(key, value);
}

export async function deleteItemAsync(key: string): Promise<void> {
  globalThis.localStorage?.removeItem(key);
}

export async function isAvailableAsync(): Promise<boolean> {
  return true;
}
