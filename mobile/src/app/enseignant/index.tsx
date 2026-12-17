import { router } from 'expo-router';
import { ScrollView } from 'react-native';

import { LISTE_EVALUATIONS } from '../../donnees/index.ts';
import { Bouton, Carte, POLICE, Sous, Titre, useTheme } from '../../ui.tsx';

export default function ChoixEvaluation() {
  const { c, s } = useTheme();
  return (
    <ScrollView style={s.ecran} contentContainerStyle={s.contenu}>
      {LISTE_EVALUATIONS.map((ev) => (
        <Carte key={ev.id}>
          <Titre>{ev.titre}</Titre>
          <Sous>
            {ev.niveau} · {ev.questions.length} questions · {Object.keys(ev.notions).length} notions
          </Sous>
          <Bouton titre="Ouvrir" onPress={() => router.push({ pathname: '/enseignant/[ev]', params: { ev: ev.id } })} />
        </Carte>
      ))}
    </ScrollView>
  );
}
