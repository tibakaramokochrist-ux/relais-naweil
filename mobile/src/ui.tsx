// Apparence de Dabord-Relais sur téléphone : mêmes couleurs que l'application Windows
// (bleu nuit, bleu #3560FF, jaune #FFEE32), thème sombre et clair, police Atkinson Hyperlegible.
import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { Pressable, ScrollView, StyleSheet, Text, TextInput, useColorScheme, useWindowDimensions, View, type TextStyle, type ViewStyle } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';
import Svg, { Circle, Path, Rect } from 'react-native-svg';

import { choisirTheme, themeChoisi, type ChoixTheme } from './stockage.ts';

// Atkinson Hyperlegible (licence libre OFL) : chaque lettre se distingue (I l 1, O 0).
export const POLICE = { normale: 'Relais', grasse: 'Relais-Gras' };

export const PALETTES = {
  sombre: {
    fond: '#070B1A', carte: '#101838', creux: '#1A2452', texte: '#FFFFFF', doux: '#A9B2D6', bord: '#222D5C',
    accent: '#FFEE32', surAccent: '#0A1436', bleu: '#3560FF', accentClair: '#1A2452',
    ok: '#5BE39A', okClair: '#123326', moyen: '#FFB020', moyenClair: '#3A2A0A',
    alerte: '#FF7A6E', alerteClair: '#3A1714', heros: '#2C4FE0',
  },
  clair: {
    fond: '#F2F4FB', carte: '#FFFFFF', creux: '#E6EAF7', texte: '#0A1436', doux: '#525C86', bord: '#D8DEF0',
    accent: '#3560FF', surAccent: '#FFFFFF', bleu: '#3560FF', accentClair: '#E3E9FF',
    ok: '#0B7A45', okClair: '#DDF3E7', moyen: '#9A5200', moyenClair: '#FCEFD8',
    alerte: '#B3261E', alerteClair: '#FBE2DF', heros: '#3560FF',
  },
} as const;
export type Palette = { [K in keyof (typeof PALETTES)['sombre']]: string };
export const JAUNE = '#FFEE32';
export const NUIT = '#0A1436';

function styles(c: Palette) {
  return StyleSheet.create({
    ecran: { flex: 1, backgroundColor: c.fond },
    contenu: { padding: 16, gap: 14, paddingBottom: 40, width: '100%', maxWidth: 760, alignSelf: 'center' },
    carte: { backgroundColor: c.carte, borderRadius: 20, padding: 18, gap: 10 },
    titre: { fontSize: 19, color: c.texte, fontFamily: POLICE.grasse },
    grand: { fontSize: 30, color: c.texte, fontFamily: POLICE.grasse },
    sous: { fontSize: 14, color: c.doux, fontFamily: POLICE.normale, lineHeight: 20 },
    texte: { fontSize: 16, color: c.texte, fontFamily: POLICE.normale, lineHeight: 23 },
    gras: { fontFamily: POLICE.grasse },
    champ: { backgroundColor: c.creux, color: c.texte, borderRadius: 14, paddingHorizontal: 14, paddingVertical: 12, fontSize: 16, fontFamily: POLICE.normale },
  });
}
const PRETS = { clair: styles(PALETTES.clair), sombre: styles(PALETTES.sombre) };

type Theme = { mode: 'clair' | 'sombre'; c: Palette; s: (typeof PRETS)['clair']; changer: (t: ChoixTheme) => void };
const ContexteTheme = createContext<Theme | null>(null);

export function FournisseurTheme({ children }: { children: ReactNode }) {
  const systeme = useColorScheme();
  const [choix, setChoix] = useState<ChoixTheme>('sombre');
  useEffect(() => {
    themeChoisi().then((t) => setChoix(t === 'auto' ? 'sombre' : t));
  }, []);
  const valeur = useMemo<Theme>(() => {
    const mode = choix === 'auto' ? (systeme === 'light' ? 'clair' : 'sombre') : choix;
    return { mode, c: PALETTES[mode], s: PRETS[mode], changer: (t) => { setChoix(t); choisirTheme(t); } };
  }, [choix, systeme]);
  return <ContexteTheme.Provider value={valeur}>{children}</ContexteTheme.Provider>;
}

export function useTheme(): Theme {
  const t = useContext(ContexteTheme);
  if (!t) throw new Error('useTheme doit être utilisé dans FournisseurTheme');
  return t;
}

export const useLarge = () => useWindowDimensions().width >= 700;

/** Un écran qui défile, avec la marge du haut du téléphone (encoche). */
export function Ecran({ children, haut = true }: { children: ReactNode; haut?: boolean }) {
  const { s } = useTheme();
  const i = useSafeAreaInsets();
  return (
    <ScrollView style={s.ecran} contentContainerStyle={[s.contenu, { paddingTop: (haut ? i.top : 0) + 12 }]} keyboardShouldPersistTaps="handled">
      {children}
    </ScrollView>
  );
}

/** Titre de page, comme « Ma classe » ou « Aujourd'hui » dans Dabord. */
export function EnTete({ titre, sous, droite }: { titre: string; sous?: string; droite?: ReactNode }) {
  const { s } = useTheme();
  return (
    <View style={{ gap: 4 }}>
      <View style={{ flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: 8 }}>
        <Text accessibilityRole="header" style={[s.grand, { flexShrink: 1 }]}>{titre}</Text>
        {droite}
      </View>
      {sous ? <Text style={s.sous}>{sous}</Text> : null}
    </View>
  );
}

export function Bouton(props: { titre: string; onPress: () => void; discret?: boolean; bleu?: boolean; desactive?: boolean; style?: ViewStyle; petit?: boolean }) {
  const { titre, onPress, discret, bleu, desactive, style, petit } = props;
  const { c } = useTheme();
  const fond = discret ? c.creux : bleu ? c.bleu : JAUNE;
  const encre = discret ? c.texte : bleu ? '#FFFFFF' : NUIT;
  return (
    <Pressable
      accessibilityRole="button"
      disabled={desactive}
      onPress={onPress}
      style={({ pressed }) => [
        { backgroundColor: fond, borderRadius: 14, paddingVertical: petit ? 9 : 13, paddingHorizontal: petit ? 14 : 18, alignItems: 'center', justifyContent: 'center', minHeight: petit ? 38 : 48 },
        desactive && { opacity: 0.4 },
        pressed && { opacity: 0.8 },
        style,
      ]}
    >
      <Text style={{ color: encre, fontSize: petit ? 14 : 16, fontFamily: POLICE.grasse, textAlign: 'center' }}>{titre}</Text>
    </Pressable>
  );
}

export function Carte({ children, style }: { children: ReactNode; style?: ViewStyle }) {
  const { s } = useTheme();
  return <View style={[s.carte, style]}>{children}</View>;
}

export function Titre({ children, style }: { children: ReactNode; style?: TextStyle }) {
  const { s } = useTheme();
  return <Text accessibilityRole="header" style={[s.titre, style]}>{children}</Text>;
}

export function Sous({ children, style }: { children: ReactNode; style?: TextStyle }) {
  const { s } = useTheme();
  return <Text style={[s.sous, style]}>{children}</Text>;
}

export function Texte({ children, style, gras }: { children: ReactNode; style?: TextStyle; gras?: boolean }) {
  const { s } = useTheme();
  return <Text style={[s.texte, gras && s.gras, style]}>{children}</Text>;
}

/** Une puce à choisir (« Aujourd'hui », « 30 min », un onglet). */
export function Puce({ titre, choisie, onPress }: { titre: string; choisie?: boolean; onPress: () => void }) {
  const { c } = useTheme();
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityState={{ selected: !!choisie }}
      onPress={onPress}
      style={({ pressed }) => [{ backgroundColor: choisie ? c.bleu : c.creux, borderRadius: 18, paddingHorizontal: 14, paddingVertical: 8 }, pressed && { opacity: 0.8 }]}
    >
      <Text style={{ color: choisie ? '#FFFFFF' : c.texte, fontFamily: choisie ? POLICE.grasse : POLICE.normale, fontSize: 14 }}>{titre}</Text>
    </Pressable>
  );
}

export function Puces({ children }: { children: ReactNode }) {
  return <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 8 }}>{children}</View>;
}

/** Petite étiquette de couleur (état d'une notion, « démonstration »). */
export function Etiquette({ texte, fond, encre }: { texte: string; fond: string; encre: string }) {
  return (
    <View style={{ backgroundColor: fond, borderRadius: 12, paddingHorizontal: 10, paddingVertical: 4, alignSelf: 'flex-start' }}>
      <Text style={{ color: encre, fontFamily: POLICE.grasse, fontSize: 13 }}>{texte}</Text>
    </View>
  );
}

export function Champ(props: { valeur: string; changer: (t: string) => void; indice?: string; lignes?: number; style?: TextStyle; clavier?: 'default' | 'number-pad'; secret?: boolean }) {
  const { s, c } = useTheme();
  return (
    <TextInput
      value={props.valeur}
      onChangeText={props.changer}
      placeholder={props.indice}
      placeholderTextColor={c.doux}
      multiline={!!props.lignes}
      numberOfLines={props.lignes}
      keyboardType={props.clavier}
      secureTextEntry={props.secret}
      style={[s.champ, props.lignes ? { minHeight: 24 * props.lignes, textAlignVertical: 'top' } : null, props.style]}
    />
  );
}

/** Barre de progression. */
export function Barre({ part, couleur }: { part: number; couleur: string }) {
  const { c } = useTheme();
  return (
    <View style={{ height: 10, borderRadius: 5, backgroundColor: c.creux, overflow: 'hidden' }}>
      <View style={{ width: `${Math.max(0, Math.min(1, part)) * 100}%`, height: '100%', backgroundColor: couleur, borderRadius: 5 }} />
    </View>
  );
}

/** Le logo Relais. */
export function Logo({ taille = 40 }: { taille?: number }) {
  return (
    <Svg width={taille} height={taille} viewBox="0 0 512 512" accessibilityLabel="Logo Relais">
      <Rect width={512} height={512} rx={112} fill="#2E3A8C" />
      <Path d="M176 140 V372" stroke="#F7F1E8" strokeWidth={58} strokeLinecap="round" fill="none" />
      <Path d="M176 140 H262 A72 72 0 0 1 262 284 H176" stroke="#F7F1E8" strokeWidth={58} strokeLinecap="round" strokeLinejoin="round" fill="none" />
      <Path d="M308 346 L372 410" stroke="#EC7A4E" strokeWidth={58} strokeLinecap="round" fill="none" />
    </Svg>
  );
}

// Icônes au trait (24 × 24), dessinées ici : aucune police d'icônes à télécharger.
const TRACES: Record<string, string> = {
  maison: 'M3 11 12 3l9 8M5 9.5V21h5v-6h4v6h5V9.5',
  progres: 'M3 12h4l2-6 4 12 2-6h6',
  programme: 'M4 5h16v15H4zM4 10h16M9 3v4M15 3v4',
  cours: 'M2 9l10-5 10 5-10 5zM6 11v5c3 2 9 2 12 0v-5',
  reglages: 'M12 8a4 4 0 1 1 0 8 4 4 0 0 1 0-8zM12 2v3M12 19v3M4.9 4.9 7 7M17 17l2.1 2.1M2 12h3M19 12h3M4.9 19.1 7 17M17 7l2.1-2.1',
  classe: 'M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8zM2 21c0-4 3-6 7-6s7 2 7 6M17 11a3 3 0 1 0 0-6M22 21c0-3-2-5-5-5',
  crise: 'M12 3 2 21h20zM12 10v5M12 18v.5',
  jouer: 'M8 5v14l11-7z',
  poubelle: 'M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13',
  camera: 'M3 7h4l2-3h6l2 3h4v13H3zM12 17a4 4 0 1 0 0-8 4 4 0 0 0 0 8z',
  envoyer: 'M3 12 21 3l-6 18-3-8z',
  qr: 'M3 3h7v7H3zM14 3h7v7h-7zM3 14h7v7H3zM14 14h3v3h-3zM18 18h3v3h-3z',
  soleil: 'M12 7a5 5 0 1 1 0 10 5 5 0 0 1 0-10Zm0-5v2m0 16v2M4.9 4.9l1.4 1.4m11.4 11.4 1.4 1.4M2 12h2m16 0h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4',
  lune: 'M20 14.5A8 8 0 0 1 9.5 4a8 8 0 1 0 10.5 10.5Z',
  ia: 'M7 8h10v10H7zM12 4v4M4 12h3M17 12h3M10 12h.5M13.5 12h.5M10 15h4',
  prof: 'M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8zM2 21c0-4 3-6 7-6s7 2 7 6',
  etoile: 'M12 3l2.8 5.7 6.2.9-4.5 4.4 1.1 6.2L12 17.3 6.4 20.2l1.1-6.2L3 9.6l6.2-.9z',
  retour: 'M15 5l-7 7 7 7',
  crayon: 'M4 20h4L19 9l-4-4L4 16zM14 6l4 4',
};

export function Icone({ nom, taille = 22, couleur, plein }: { nom: string; taille?: number; couleur: string; plein?: boolean }) {
  return (
    <Svg width={taille} height={taille} viewBox="0 0 24 24">
      <Path d={TRACES[nom] ?? ''} stroke={couleur} strokeWidth={2} strokeLinecap="round" strokeLinejoin="round" fill={plein ? couleur : 'none'} />
    </Svg>
  );
}

/** Rond à cocher d'une tâche. */
export function Rond({ coche, onPress }: { coche: boolean; onPress: () => void }) {
  const { c } = useTheme();
  return (
    <Pressable accessibilityRole="checkbox" accessibilityState={{ checked: coche }} onPress={onPress} hitSlop={10}>
      <Svg width={30} height={30} viewBox="0 0 30 30">
        <Circle cx={15} cy={15} r={12.5} stroke={coche ? JAUNE : c.doux} strokeWidth={2.5} fill={coche ? JAUNE : 'none'} />
        {coche ? <Path d="M9.5 15.5l4 4 7-8.5" stroke={NUIT} strokeWidth={2.8} strokeLinecap="round" strokeLinejoin="round" fill="none" /> : null}
      </Svg>
    </Pressable>
  );
}

/** Bouton rond (lecture, poubelle). */
export function Rondelle({ icone, onPress, fort, label }: { icone: string; onPress: () => void; fort?: boolean; label: string }) {
  const { c } = useTheme();
  return (
    <Pressable accessibilityRole="button" accessibilityLabel={label} onPress={onPress} hitSlop={6}
      style={({ pressed }) => [{ width: 42, height: 42, borderRadius: 21, backgroundColor: fort ? JAUNE : 'transparent', alignItems: 'center', justifyContent: 'center' }, pressed && { opacity: 0.7 }]}>
      <Icone nom={icone} couleur={fort ? NUIT : c.doux} taille={20} plein={icone === 'jouer' && fort} />
    </Pressable>
  );
}

/** Passe du thème sombre au thème clair. */
export function BoutonTheme() {
  const { mode, changer, c } = useTheme();
  return (
    <Pressable accessibilityRole="button" accessibilityLabel="Changer de thème" onPress={() => changer(mode === 'clair' ? 'sombre' : 'clair')} hitSlop={12} style={{ padding: 6 }}>
      <Icone nom={mode === 'clair' ? 'lune' : 'soleil'} couleur={c.doux} />
    </Pressable>
  );
}
