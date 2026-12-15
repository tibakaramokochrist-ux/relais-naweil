import { router } from 'expo-router';
import { ScrollView, Text } from 'react-native';

import { Bouton, Carte, Sous, Titre, s } from '../ui.tsx';

export default function Accueil() {
  return (
    <ScrollView style={s.ecran} contentContainerStyle={s.contenu}>
      <Carte>
        <Titre>Qui utilise ce téléphone ?</Titre>
        <Sous>Tout reste sur le téléphone. Aucune connexion Internet n'est nécessaire.</Sous>
      </Carte>
      <Carte>
        <Text style={s.texte}>Corriger les copies, voir les erreurs de la classe, remettre à chaque élève son résultat par QR code.</Text>
        <Bouton titre="Je suis enseignant" onPress={() => router.push('/enseignant')} />
      </Carte>
      <Carte>
        <Text style={s.texte}>Recevoir mon résultat, comprendre ce qui bloque et suivre mon programme de révision.</Text>
        <Bouton titre="Je suis élève" onPress={() => router.push('/eleve')} />
      </Carte>
    </ScrollView>
  );
}
