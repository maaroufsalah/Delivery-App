/* eslint-disable import/export -- substitut volontaire : `Text` et `TextInput` remplacent ceux de React Native */
import { createContext, forwardRef, useContext, type ComponentRef } from 'react';
import {
  StyleSheet,
  Text as NativeText,
  TextInput as NativeTextInput,
  type TextInputProps,
  type TextProps,
} from 'react-native';
import { poppinsOf, WimoStyleContext } from './wimo-style';

/**
 * POPPINS PARTOUT, SANS TOUCHER AUX ÉCRANS — chantier « Style Wimo sur le mobile ».
 *
 * React Native n'a pas de police par défaut réglable. Metro redirige donc `react-native` vers ce module pour le
 * code de l'application (`metro.config.js`) : tout est réexporté tel quel, sauf `Text` et `TextInput`, qui posent
 * la famille Poppins de la bonne graisse quand le style Wimo est choisi et la police chargée. En style classique,
 * ils rendent exactement le composant d'origine, avec les mêmes propriétés.
 *
 * La graisse vient du style (`fontWeight`) ou de la classe (`font-bold`…). Un texte imbriqué sans graisse à lui
 * hérite de la famille de son parent : on ne la repose pas. `fontWeight` est remis à « normal » : chaque graisse
 * est une famille à part, et Android l'épaissirait une seconde fois.
 */
export * from 'react-native';

const WEIGHT_CLASS = /(?:^|\s)font-(thin|extralight|light|normal|medium|semibold|bold|extrabold|black)(?:\s|$)/;
const NestedText = createContext(false);

type WithClass = { className?: string };

function familyOf(style: unknown, className: string | undefined, nested: boolean): string | null {
  const flat = (StyleSheet.flatten(style as never) ?? {}) as { fontFamily?: string; fontWeight?: string | number };
  if (flat.fontFamily) return null;
  const weight = flat.fontWeight ?? className?.match(WEIGHT_CLASS)?.[1];
  if (weight === undefined && nested) return null;
  return poppinsOf(weight);
}

export const Text = forwardRef<ComponentRef<typeof NativeText>, TextProps & WithClass>(function Text(props, ref) {
  const { wimo, fonts } = useContext(WimoStyleContext);
  const nested = useContext(NestedText);
  if (!wimo || !fonts) return <NativeText ref={ref} {...props} />;
  const family = familyOf(props.style, props.className, nested);
  const text = (
    <NativeText ref={ref} {...props} style={family ? [props.style, { fontFamily: family, fontWeight: 'normal' }] : props.style} />
  );
  return nested ? text : <NestedText.Provider value>{text}</NestedText.Provider>;
});

export const TextInput = forwardRef<ComponentRef<typeof NativeTextInput>, TextInputProps & WithClass>(
  function TextInput(props, ref) {
    const { wimo, fonts } = useContext(WimoStyleContext);
    if (!wimo || !fonts) return <NativeTextInput ref={ref} {...props} />;
    const family = familyOf(props.style, props.className, false);
    return (
      <NativeTextInput
        ref={ref}
        {...props}
        style={family ? [props.style, { fontFamily: family, fontWeight: 'normal' }] : props.style}
      />
    );
  },
);
