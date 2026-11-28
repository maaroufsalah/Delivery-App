const { getDefaultConfig } = require('expo/metro-config');
const { withNativeWind } = require('nativewind/metro');
const path = require('node:path');

/**
 * Metro dans un MONOREPO pnpm — M1.
 *
 * Deux réglages, et ils ne sont pas cosmétiques :
 *
 *  1. `watchFolders` ajoute la racine, sinon `packages/shared` n'est pas
 *     surveillé : une correction de contrat n'arriverait jamais dans
 *     l'application sans redémarrer le bundler.
 *  2. `nodeModulesPaths` dit à Metro de remonter jusqu'à la racine. pnpm ne
 *     duplique pas les dépendances — elles vivent dans un magasin lié par
 *     symlinks — et le résolveur par défaut s'arrête au premier
 *     `node_modules` qu'il voit.
 *
 * `disableHierarchicalLookup` reste FAUX : le désactiver casse la résolution
 * des dépendances transitives de React Native, qui en dépendent.
 */
const projectRoot = __dirname;
const workspaceRoot = path.resolve(projectRoot, '../..');

const config = getDefaultConfig(projectRoot);

// AJOUTÉ aux défauts d'Expo, jamais substitué : `getDefaultConfig` en pose
// déjà, et les écraser retire des dossiers qu'Expo surveille pour ses propres
// besoins — `expo-doctor` le signale, à juste titre.
config.watchFolders = [...(config.watchFolders ?? []), workspaceRoot];
config.resolver.nodeModulesPaths = [
  path.resolve(projectRoot, 'node_modules'),
  path.resolve(workspaceRoot, 'node_modules'),
];

/*
 * POPPINS EN STYLE WIMO — chantier « Style Wimo sur le mobile ». Le code de l'application (`app/`, `src/`) qui
 * importe `react-native` reçoit `src/theme/rn-text.tsx` : le même module, à `Text` et `TextInput` près, qui posent
 * la police Poppins quand le style Wimo est choisi. Les dépendances (`node_modules`) et ce module lui-même gardent
 * React Native tel quel.
 */
const textShim = path.resolve(projectRoot, 'src/theme/rn-text.tsx');
const appDirs = [path.resolve(projectRoot, 'app') + path.sep, path.resolve(projectRoot, 'src') + path.sep];
const upstreamResolve = config.resolver.resolveRequest;
config.resolver.resolveRequest = (context, moduleName, platform) => {
  const origin = context.originModulePath ?? '';
  const native = moduleName === 'react-native' || (platform === 'web' && moduleName === 'react-native-web');
  if (native && origin !== textShim && appDirs.some((dir) => origin.startsWith(dir))) {
    return { type: 'sourceFile', filePath: textShim };
  }
  // Version web (captures de la CI seulement) : le coffre natif n'existe pas dans un navigateur.
  if (platform === 'web' && moduleName === 'expo-secure-store') {
    return { type: 'sourceFile', filePath: path.resolve(projectRoot, 'web/secure-store.ts') };
  }
  return (upstreamResolve ?? context.resolveRequest)(context, moduleName, platform);
};

module.exports = withNativeWind(config, { input: './src/theme/global.css' });
