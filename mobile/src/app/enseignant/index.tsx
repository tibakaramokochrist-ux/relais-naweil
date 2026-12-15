import { router } from 'expo-router';

import { LISTE_EVALUATIONS } from '../../donnees/index.ts';
import { Bouton, Carte, Page, Sous, Surtitre, Titre } from '../../ui.tsx';

export default function ChoixEvaluation() {
  return (
    <Page>
      <Carte>
        <Surtitre>Évaluations disponibles</Surtitre>
        <Titre>Choisir le contrôle à corriger</Titre>
        <Sous>Chaque contrôle utilise la même feuille-réponse, photocopiée pour toute la classe.</Sous>
      </Carte>

      {LISTE_EVALUATIONS.map((ev) => (
        <Carte key={ev.id}>
          <Surtitre>{ev.niveau}</Surtitre>
          <Titre>{ev.titre}</Titre>
          <Sous>
            {ev.questions.length} questions · {Object.keys(ev.notions).length} notions
          </Sous>
          <Bouton
            titre="Ouvrir"
            onPress={() => router.push({ pathname: '/enseignant/[ev]', params: { ev: ev.id } })}
          />
        </Carte>
      ))}
    </Page>
  );
}
