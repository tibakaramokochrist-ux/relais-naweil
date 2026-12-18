// L'espace de l'élève : la même navigation que Dabord (Aujourd'hui, Progrès, Programme, Cours, Réglages),
// en barre du bas comme sur un téléphone.
import { router, Slot, usePathname } from 'expo-router';
import { Pressable, Text, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';

import { Icone, JAUNE, NUIT, POLICE, useTheme } from '../../ui.tsx';

const ONGLETS = [
  { chemin: '/eleve', titre: "Aujourd'hui", icone: 'maison' },
  { chemin: '/eleve/progres', titre: 'Progrès', icone: 'progres' },
  { chemin: '/eleve/programme', titre: 'Programme', icone: 'programme' },
  { chemin: '/eleve/cours', titre: 'Cours', icone: 'cours' },
  { chemin: '/eleve/reglages', titre: 'Réglages', icone: 'reglages' },
] as const;

export default function EspaceEleve() {
  const { c } = useTheme();
  const chemin = usePathname();
  const bas = useSafeAreaInsets().bottom;
  return (
    <View style={{ flex: 1, backgroundColor: c.fond }}>
      <View style={{ flex: 1 }}>
        <Slot />
      </View>
      <View style={{ flexDirection: 'row', backgroundColor: c.carte, paddingTop: 8, paddingBottom: bas + 8, borderTopLeftRadius: 20, borderTopRightRadius: 20 }}>
        {ONGLETS.map((o) => {
          const ici = chemin === o.chemin || (o.chemin === '/eleve' && chemin === '/eleve/index');
          return (
            <Pressable key={o.chemin} accessibilityRole="tab" accessibilityState={{ selected: ici }} onPress={() => router.replace(o.chemin)} style={{ flex: 1, alignItems: 'center', gap: 4 }}>
              <View style={{ width: 52, height: 32, borderRadius: 16, backgroundColor: ici ? JAUNE : 'transparent', alignItems: 'center', justifyContent: 'center' }}>
                <Icone nom={o.icone} couleur={ici ? NUIT : c.doux} taille={20} />
              </View>
              <Text style={{ fontSize: 11, color: ici ? c.texte : c.doux, fontFamily: ici ? POLICE.grasse : POLICE.normale }}>{o.titre}</Text>
            </Pressable>
          );
        })}
      </View>
    </View>
  );
}
