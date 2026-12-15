// Apparence commune : palette claire/sombre, boutons, cartes, page responsive.
// Aucun kit d'interface : tout est écrit pour Relais.
import { useMemo, type ReactNode } from 'react';
import {
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  useWindowDimensions,
  View,
  type ScrollViewProps,
  type StyleProp,
  type ViewStyle,
} from 'react-native';

import { CHOIX_APPARENCE, LIBELLES_APPARENCE, type ChoixApparence } from './coeur/theme.ts';
import { useTheme, type Palette } from './theme.tsx';

export function stylesPour(C: Palette) {
  return StyleSheet.create({
    ecran: { flex: 1, backgroundColor: C.fond },
    contenu: { padding: 16, gap: 12, paddingBottom: 40 },
    contenuLarge: {
      paddingHorizontal: 28,
      paddingTop: 24,
      paddingBottom: 56,
      maxWidth: 880,
      width: '100%',
      alignSelf: 'center',
    },
    carte: {
      backgroundColor: C.carte,
      borderRadius: 16,
      padding: 16,
      borderWidth: 1,
      borderColor: C.bord,
      gap: 8,
    },
    hero: { backgroundColor: C.carteHaute, gap: 14, padding: 20 },
    ligne: { flexDirection: 'row', alignItems: 'center', gap: 14 },
    duo: { gap: 12 },
    duoLarge: { flexDirection: 'row', alignItems: 'stretch' },
    duoEnfant: { flex: 1 },
    bouton: {
      backgroundColor: C.action,
      borderRadius: 12,
      minHeight: 48,
      paddingVertical: 13,
      paddingHorizontal: 18,
      alignItems: 'center',
      justifyContent: 'center',
    },
    boutonDiscret: { backgroundColor: C.actionClaire },
    boutonTexte: { color: C.surAction, fontSize: 16, fontWeight: '700' },
    boutonTexteDiscret: { color: C.action },
    boutonPresse: { opacity: 0.8 },
    boutonDesactive: { opacity: 0.45 },
    titre: { fontSize: 20, fontWeight: '700', letterSpacing: -0.2, color: C.texte },
    marque: { fontSize: 32, fontWeight: '800', letterSpacing: -0.8, color: C.texte },
    surtitre: {
      fontSize: 11,
      fontWeight: '700',
      letterSpacing: 1.2,
      textTransform: 'uppercase',
      color: C.doux,
    },
    sous: { fontSize: 14, lineHeight: 20, color: C.doux },
    texte: { fontSize: 15, lineHeight: 21, color: C.texte },
    chips: { flexDirection: 'row', flexWrap: 'wrap', gap: 8 },
    chip: {
      minHeight: 44,
      paddingHorizontal: 18,
      borderRadius: 999,
      borderWidth: 1.5,
      borderColor: C.bord,
      backgroundColor: C.carte,
      alignItems: 'center',
      justifyContent: 'center',
    },
    chipActif: { backgroundColor: C.action, borderColor: C.action },
    chipTexte: { fontSize: 14, fontWeight: '600', color: C.texte },
    chipTexteActif: { color: C.surAction },
    pied: { flexDirection: 'row', alignItems: 'center', justifyContent: 'center', gap: 8, paddingTop: 4 },
    pointVert: { width: 8, height: 8, borderRadius: 4, backgroundColor: C.vert },
  });
}

export type Styles = ReturnType<typeof stylesPour>;

export function useUi() {
  const { couleurs } = useTheme();
  const { width } = useWindowDimensions();
  const s = useMemo(() => stylesPour(couleurs), [couleurs]);
  return { C: couleurs, s, large: width >= 720 };
}

/** Une page qui se centre et s'élargit sur tablette, sans jamais coller aux bords. */
export function Page({
  children,
  contenuStyle,
  style,
  ...reste
}: ScrollViewProps & { contenuStyle?: StyleProp<ViewStyle> }) {
  const { s, large } = useUi();
  return (
    <ScrollView
      {...reste}
      style={[s.ecran, style]}
      contentContainerStyle={[s.contenu, large && s.contenuLarge, contenuStyle]}
    >
      {children}
    </ScrollView>
  );
}

/** Deux cartes côte à côte sur tablette, l'une sous l'autre sur téléphone. */
export function Duo({ children }: { children: ReactNode }) {
  const { s, large } = useUi();
  return (
    <View style={[s.duo, large && s.duoLarge]}>
      {Array.isArray(children) ? (
        children.map((enfant, i) => (
          <View key={i} style={s.duoEnfant}>
            {enfant}
          </View>
        ))
      ) : (
        <View style={s.duoEnfant}>{children}</View>
      )}
    </View>
  );
}

export function Bouton(props: {
  titre: string;
  onPress: () => void;
  discret?: boolean;
  desactive?: boolean;
  style?: StyleProp<ViewStyle>;
}) {
  const { titre, onPress, discret, desactive, style } = props;
  const { s } = useUi();
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityState={{ disabled: Boolean(desactive) }}
      disabled={desactive}
      onPress={onPress}
      style={({ pressed }) => [
        s.bouton,
        discret && s.boutonDiscret,
        desactive && s.boutonDesactive,
        pressed && s.boutonPresse,
        style,
      ]}
    >
      <Text style={[s.boutonTexte, discret && s.boutonTexteDiscret]}>{titre}</Text>
    </Pressable>
  );
}

export function Carte({ children, style }: { children: ReactNode; style?: StyleProp<ViewStyle> }) {
  const { s } = useUi();
  return <View style={[s.carte, style]}>{children}</View>;
}

export function Titre({ children }: { children: ReactNode }) {
  const { s } = useUi();
  return (
    <Text accessibilityRole="header" style={s.titre}>
      {children}
    </Text>
  );
}

export function Surtitre({ children }: { children: ReactNode }) {
  const { s } = useUi();
  return <Text style={s.surtitre}>{children}</Text>;
}

export function Sous({ children }: { children: ReactNode }) {
  const { s } = useUi();
  return <Text style={s.sous}>{children}</Text>;
}

/** Choix manuel de l'apparence : Auto (téléphone), Clair ou Sombre. */
export function ChoixApparence({
  valeur,
  onChange,
}: {
  valeur: ChoixApparence;
  onChange: (choix: ChoixApparence) => void;
}) {
  const { s } = useUi();
  return (
    <View style={s.chips} accessibilityRole="radiogroup">
      {CHOIX_APPARENCE.map((c) => {
        const actif = c === valeur;
        return (
          <Pressable
            key={c}
            accessibilityRole="radio"
            accessibilityState={{ selected: actif }}
            accessibilityLabel={`Apparence ${LIBELLES_APPARENCE[c]}`}
            onPress={() => onChange(c)}
            style={[s.chip, actif && s.chipActif]}
          >
            <Text style={[s.chipTexte, actif && s.chipTexteActif]}>{LIBELLES_APPARENCE[c]}</Text>
          </Pressable>
        );
      })}
    </View>
  );
}
