import { router } from 'expo-router';
import { ScrollView, Text, View } from 'react-native';

import { Bouton, Carte, Logo, POLICE, Sous, useLarge, useTheme } from '../ui.tsx';

export default function Accueil() {
  const { c, s } = useTheme();
  const large = useLarge();
  return (
    <ScrollView style={s.ecran} contentContainerStyle={s.contenu}>
      <View style={{ alignItems: 'center', gap: 10, paddingVertical: 18 }}>
        <Logo taille={84} />
        <Text style={{ fontFamily: POLICE.grasse, fontSize: 26, color: c.texte, textAlign: 'center' }}>
          Chaque erreur a une cause.{'\n'}
          <Text style={{ color: c.marque }}>Relais la retrouve.</Text>
        </Text>
        <Sous>Tout reste sur ce téléphone. Aucune connexion Internet n'est nécessaire.</Sous>
      </View>
      <View style={{ flexDirection: large ? 'row' : 'column', gap: 12 }}>
        <Carte style={{ flex: large ? 1 : undefined }}>
          <Text style={[s.titre, { color: c.accent }]}>Enseignant</Text>
          <Text style={s.texte}>Corriger les copies, voir les erreurs de la classe, remettre à chaque élève son résultat par QR code.</Text>
          <Bouton titre="Je suis enseignant" onPress={() => router.push('/enseignant')} />
        </Carte>
        <Carte style={{ flex: large ? 1 : undefined }}>
          <Text style={[s.titre, { color: c.marque }]}>Élève</Text>
          <Text style={s.texte}>Recevoir mon résultat, comprendre ce qui bloque et suivre mon programme de révision.</Text>
          <Bouton titre="Je suis élève" onPress={() => router.push('/eleve')} />
        </Carte>
      </View>
    </ScrollView>
  );
}
