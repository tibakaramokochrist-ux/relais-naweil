// Apparence Relais : thème clair et sombre, police, composants communs.
// Les couleurs viennent de design/couleurs.json (fichier couleurs.ts fabriqué, contrastes vérifiés).
import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { Pressable, StyleSheet, Text, useColorScheme, useWindowDimensions, View, type ViewStyle } from 'react-native';
import Svg, { Path, Rect } from 'react-native-svg';

import { LOGO, PALETTES, type Palette } from './couleurs.ts';
import { choisirTheme, themeChoisi, type ChoixTheme } from './stockage.ts';

// Atkinson Hyperlegible (licence libre OFL) : dessinée pour les lecteurs fragiles, chaque lettre se distingue (I l 1, O 0).
export const POLICE = { normale: 'Relais', grasse: 'Relais-Gras' };

function styles(c: Palette) {
  return StyleSheet.create({
    ecran: { flex: 1, backgroundColor: c.fond },
    contenu: { padding: 16, gap: 12, paddingBottom: 40, width: '100%', maxWidth: 720, alignSelf: 'center' },
    bouton: { backgroundColor: c.accent, borderRadius: 12, paddingVertical: 14, paddingHorizontal: 18, alignItems: 'center', minHeight: 48, justifyContent: 'center' },
    boutonDiscret: { backgroundColor: c.accentClair },
    boutonTexte: { color: c.surAccent, fontSize: 16, fontFamily: POLICE.grasse },
    carte: { backgroundColor: c.carte, borderRadius: 16, padding: 16, borderWidth: 1, borderColor: c.bord, gap: 8 },
    titre: { fontSize: 19, color: c.texte, fontFamily: POLICE.grasse },
    sous: { fontSize: 14, color: c.doux, fontFamily: POLICE.normale, lineHeight: 20 },
    texte: { fontSize: 16, color: c.texte, fontFamily: POLICE.normale, lineHeight: 23 },
    gras: { fontFamily: POLICE.grasse },
  });
}

const PRETS = { clair: styles(PALETTES.clair), sombre: styles(PALETTES.sombre) };

type Theme = {
  mode: 'clair' | 'sombre';
  choix: ChoixTheme;
  c: Palette;
  s: (typeof PRETS)['clair'];
  changer: (t: ChoixTheme) => void;
};

const ContexteTheme = createContext<Theme | null>(null);

export function FournisseurTheme({ children }: { children: ReactNode }) {
  const systeme = useColorScheme();
  const [choix, setChoix] = useState<ChoixTheme>('auto');
  useEffect(() => {
    themeChoisi().then(setChoix);
  }, []);
  const valeur = useMemo<Theme>(() => {
    const mode = choix === 'auto' ? (systeme === 'dark' ? 'sombre' : 'clair') : choix;
    return {
      mode,
      choix,
      c: PALETTES[mode],
      s: PRETS[mode],
      changer: (t) => {
        setChoix(t);
        choisirTheme(t);
      },
    };
  }, [choix, systeme]);
  return <ContexteTheme.Provider value={valeur}>{children}</ContexteTheme.Provider>;
}

export function useTheme(): Theme {
  const t = useContext(ContexteTheme);
  if (!t) throw new Error('useTheme doit être utilisé dans FournisseurTheme');
  return t;
}

/** Écran large (tablette, téléphone couché) : on passe certaines listes sur deux colonnes. */
export function useLarge() {
  return useWindowDimensions().width >= 700;
}

export function Bouton(props: { titre: string; onPress: () => void; discret?: boolean; desactive?: boolean; style?: ViewStyle }) {
  const { titre, onPress, discret, desactive, style } = props;
  const { s, c } = useTheme();
  return (
    <Pressable
      accessibilityRole="button"
      disabled={desactive}
      onPress={onPress}
      style={({ pressed }) => [s.bouton, discret && s.boutonDiscret, desactive && { opacity: 0.4 }, pressed && { opacity: 0.8 }, style]}
    >
      <Text style={[s.boutonTexte, discret && { color: c.accent }]}>{titre}</Text>
    </Pressable>
  );
}

export function Carte({ children, style }: { children: ReactNode; style?: ViewStyle }) {
  const { s } = useTheme();
  return <View style={[s.carte, style]}>{children}</View>;
}

export function Titre({ children }: { children: ReactNode }) {
  const { s } = useTheme();
  return <Text accessibilityRole="header" style={s.titre}>{children}</Text>;
}

export function Sous({ children }: { children: ReactNode }) {
  const { s } = useTheme();
  return <Text style={s.sous}>{children}</Text>;
}

/** Le logo Relais : mêmes tracés que design/logo.svg. */
export function Logo({ taille = 40 }: { taille?: number }) {
  return (
    <Svg width={taille} height={taille} viewBox="0 0 512 512" accessibilityLabel="Logo Relais">
      <Rect width={512} height={512} rx={112} fill={LOGO.indigo} />
      <Path d="M176 140 V372" stroke={LOGO.sable} strokeWidth={58} strokeLinecap="round" fill="none" />
      <Path d="M176 140 H262 A72 72 0 0 1 262 284 H176" stroke={LOGO.sable} strokeWidth={58} strokeLinecap="round" strokeLinejoin="round" fill="none" />
      <Path d="M308 346 L372 410" stroke={LOGO.terre} strokeWidth={58} strokeLinecap="round" fill="none" />
    </Svg>
  );
}

/** Bouton d'en-tête : passe de clair à sombre (et revient au réglage du téléphone en appui long). */
export function BoutonTheme() {
  const { mode, choix, changer, c } = useTheme();
  const suivant = mode === 'clair' ? 'sombre' : 'clair';
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={`Passer en mode ${suivant}. Appui long : suivre le téléphone.`}
      onPress={() => changer(suivant)}
      onLongPress={() => changer('auto')}
      hitSlop={12}
      style={{ padding: 6 }}
    >
      <Svg width={24} height={24} viewBox="0 0 24 24">
        {mode === 'clair' ? (
          <Path d="M20 14.5A8 8 0 0 1 9.5 4a8 8 0 1 0 10.5 10.5Z" fill={c.accent} />
        ) : (
          <Path
            d="M12 7a5 5 0 1 1 0 10 5 5 0 0 1 0-10Zm0-5v2m0 16v2M4.9 4.9l1.4 1.4m11.4 11.4 1.4 1.4M2 12h2m16 0h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4"
            stroke={c.accent}
            strokeWidth={2}
            strokeLinecap="round"
            fill={choix === 'auto' ? 'none' : c.accent}
          />
        )}
      </Svg>
    </Pressable>
  );
}
