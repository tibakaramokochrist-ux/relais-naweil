// Une tâche de l'élève : cocher, retirer, commencer (avec sa méthode et son exercice si demandé).
import { router } from 'expo-router';
import { Alert, View } from 'react-native';

import { cle, majuscule, quand, type Tache } from '../coeur/dabord.ts';
import { lineaire } from '../coeur/formules.ts';
import { useEtat } from '../etat.tsx';
import { Rond, Rondelle, Sous, Texte, useTheme } from '../ui.tsx';

const duree = (m: number) => (m < 60 ? `${m} min` : m % 60 ? `${Math.floor(m / 60)} h ${m % 60}` : `${m / 60} h`);

export function LigneTache({ t, details }: { t: Tache; details?: boolean }) {
  const { maj } = useEtat();
  const { c } = useTheme();
  const finir = () =>
    maj((e) => ({ ...e, eleve: { ...e.eleve, taches: e.eleve.taches.map((x) => (x.id === t.id ? { ...x, finie: !x.finie, finieLe: x.finie ? '' : cle(new Date()) } : x)) } }));
  const effacer = () =>
    Alert.alert('Retirer cette tâche ?', t.titre, [
      { text: 'Annuler', style: 'cancel' },
      { text: 'Retirer', style: 'destructive', onPress: () => maj((e) => ({ ...e, eleve: { ...e.eleve, taches: e.eleve.taches.filter((x) => x.id !== t.id) } })) },
    ]);
  return (
    <View style={{ gap: 6, paddingVertical: 6 }}>
      <View style={{ flexDirection: 'row', alignItems: 'center', gap: 12 }}>
        <Rond coche={t.finie} onPress={finir} />
        <View style={{ flex: 1 }}>
          <Texte gras style={t.finie ? { textDecorationLine: 'line-through', color: c.doux } : undefined}>{lineaire(t.titre)}</Texte>
          <Sous>{majuscule(quand(t.pour, new Date()))}, {duree(Math.max(5, t.minutes - t.faites))}</Sous>
        </View>
        <Rondelle icone="poubelle" label="Retirer" onPress={effacer} />
        {!t.finie ? <Rondelle icone="jouer" fort label="Commencer" onPress={() => router.push({ pathname: '/concentration', params: { id: t.id } })} /> : null}
      </View>
      {details && t.explication ? (
        <View style={{ marginLeft: 42, gap: 2 }}>
          <Texte style={{ fontSize: 15 }}>{lineaire(t.explication)}</Texte>
          {t.exercice ? <Sous>Exercice : {lineaire(t.exercice)}</Sous> : null}
        </View>
      ) : null}
    </View>
  );
}
