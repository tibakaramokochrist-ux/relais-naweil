// Corriger une copie en saisissant ses réponses.
// C'est la voie de secours, qui marche sur tous les téléphones.
// La lecture automatique par la caméra (repères ArUco, comme correcteur/lecture.py)
// viendra remplir ce même écran : voir README, « Lecture des feuilles ».
import { router, useLocalSearchParams } from 'expo-router';
import { useState } from 'react';
import { Alert, Pressable, ScrollView, Text, TextInput, View } from 'react-native';

import { OPTIONS, corriger, numeroValide, type Option } from '../../../coeur/evaluation.ts';
import { EVALUATIONS } from '../../../donnees/index.ts';
import { enregistrerCopie } from '../../../stockage.ts';
import { Bouton, Carte, POLICE, Sous, Titre, useTheme } from '../../../ui.tsx';

export default function Saisie() {
  const { c, s } = useTheme();
  const { ev: id } = useLocalSearchParams<{ ev: string }>();
  const ev = EVALUATIONS[id];
  const [numero, setNumero] = useState('');
  const [reponses, setReponses] = useState<(Option | null)[]>(() => ev.questions.map(() => null));

  const choisir = (i: number, o: Option) =>
    setReponses((r) => r.map((x, j) => (j === i ? (x === o ? null : o) : x)));

  const valider = async () => {
    if (!numeroValide(numero)) {
      Alert.alert('Numéro', 'Le numéro de l’élève a 3 chiffres, par exemple 007.');
      return;
    }
    const p = { evaluation: id, numero, reponses, douteuses: [] };
    await enregistrerCopie(p);
    const c = corriger(ev, numero, reponses);
    router.replace({ pathname: '/enseignant/[ev]/[numero]', params: { ev: id, numero } });
    Alert.alert('Copie enregistrée', `Élève ${numero} : ${c.note}/${c.sur}`);
  };

  return (
    <ScrollView style={s.ecran} contentContainerStyle={s.contenu} keyboardShouldPersistTaps="handled">
      <Carte>
        <Titre>Numéro de l'élève</Titre>
        <TextInput
          value={numero}
          onChangeText={(t) => setNumero(t.replace(/\D/g, '').slice(0, 3))}
          keyboardType="number-pad"
          placeholder="000"
          maxLength={3}
          style={{ fontFamily: POLICE.grasse, fontSize: 28, letterSpacing: 8, borderBottomWidth: 2, borderColor: c.accent, paddingVertical: 4, color: c.texte }}
        />
        <Sous>Touchez une lettre pour la choisir, encore une fois pour l'effacer.</Sous>
      </Carte>

      <Carte>
        {ev.questions.map((q, i) => (
          <View key={q.n} style={{ flexDirection: 'row', alignItems: 'center', gap: 8, paddingVertical: 4 }}>
            <Text style={[s.texte, { width: 28, textAlign: 'right', fontFamily: POLICE.grasse }]}>{q.n}</Text>
            {OPTIONS.map((o) => {
              const pris = reponses[i] === o;
              return (
                <Pressable
                  key={o}
                  accessibilityLabel={`Question ${q.n}, réponse ${o}`}
                  onPress={() => choisir(i, o)}
                  style={{
                    width: 44,
                    height: 44,
                    borderRadius: 22,
                    borderWidth: 2,
                    borderColor: pris ? c.accent : c.bord,
                    backgroundColor: pris ? c.accent : c.carte,
                    alignItems: 'center',
                    justifyContent: 'center',
                  }}
                >
                  <Text style={{ color: pris ? c.surAccent : c.texte, fontFamily: POLICE.grasse }}>{o}</Text>
                </Pressable>
              );
            })}
          </View>
        ))}
      </Carte>

      <Bouton titre="Corriger et enregistrer" onPress={valider} desactive={!numeroValide(numero)} />
    </ScrollView>
  );
}
