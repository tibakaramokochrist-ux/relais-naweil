// Apparence commune : couleurs, boutons, cartes.
import type { ReactNode } from 'react';
import { Pressable, StyleSheet, Text, View, type ViewStyle } from 'react-native';

export const C = {
  fond: '#F6F4EF',
  carte: '#FFFFFF',
  texte: '#1E1E1E',
  doux: '#6B6B6B',
  accent: '#0F6E56',
  accentClair: '#DDEFE9',
  alerte: '#B3261E',
  alerteClair: '#FBE4E2',
  moyen: '#A15C00',
  moyenClair: '#FCEFD9',
  bord: '#E3DFD6',
};

export function Bouton(props: {
  titre: string;
  onPress: () => void;
  discret?: boolean;
  desactive?: boolean;
  style?: ViewStyle;
}) {
  const { titre, onPress, discret, desactive, style } = props;
  return (
    <Pressable
      accessibilityRole="button"
      disabled={desactive}
      onPress={onPress}
      style={({ pressed }) => [
        s.bouton,
        discret && s.boutonDiscret,
        desactive && { opacity: 0.4 },
        pressed && { opacity: 0.75 },
        style,
      ]}
    >
      <Text style={[s.boutonTexte, discret && { color: C.accent }]}>{titre}</Text>
    </Pressable>
  );
}

export function Carte({ children, style }: { children: ReactNode; style?: ViewStyle }) {
  return <View style={[s.carte, style]}>{children}</View>;
}

export function Titre({ children }: { children: ReactNode }) {
  return <Text style={s.titre}>{children}</Text>;
}

export function Sous({ children }: { children: ReactNode }) {
  return <Text style={s.sous}>{children}</Text>;
}

export const s = StyleSheet.create({
  ecran: { flex: 1, backgroundColor: C.fond },
  contenu: { padding: 16, gap: 12, paddingBottom: 40 },
  bouton: {
    backgroundColor: C.accent,
    borderRadius: 10,
    paddingVertical: 14,
    paddingHorizontal: 18,
    alignItems: 'center',
  },
  boutonDiscret: { backgroundColor: C.accentClair },
  boutonTexte: { color: '#fff', fontSize: 16, fontWeight: '600' },
  carte: {
    backgroundColor: C.carte,
    borderRadius: 12,
    padding: 14,
    borderWidth: 1,
    borderColor: C.bord,
    gap: 6,
  },
  titre: { fontSize: 18, fontWeight: '700', color: C.texte },
  sous: { fontSize: 14, color: C.doux },
  texte: { fontSize: 15, color: C.texte },
});
