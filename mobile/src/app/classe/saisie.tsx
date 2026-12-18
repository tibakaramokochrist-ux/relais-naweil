// Corriger une copie en touchant les lettres cochées par l'élève (voie qui marche sur tous les téléphones).
import { router, useLocalSearchParams } from 'expo-router';
import { useState } from 'react';
import { Alert, Pressable, Text, View } from 'react-native';

import { corriger, numeroValide, OPTIONS, type Option } from '../../coeur/evaluation.ts';
import { EVALUATIONS } from '../../donnees/index.ts';
import { useEtat } from '../../etat.tsx';
import { Bouton, Carte, Champ, Ecran, EnTete, POLICE, Sous, Titre, useTheme } from '../../ui.tsx';

export default function Saisie() {
  const { c } = useTheme();
  const { maj } = useEtat();
  const { ev: id } = useLocalSearchParams<{ ev: string }>();
  const ev = EVALUATIONS[id];
  const [numero, setNumero] = useState('');
  const [reponses, setReponses] = useState<(Option | null)[]>(() => ev.questions.map(() => null));
  const choisir = (i: number, o: Option) => setReponses((r) => r.map((x, j) => (j === i ? (x === o ? null : o) : x)));

  const valider = () => {
    if (!numeroValide(numero)) return Alert.alert('Numéro', 'Le numéro de l’élève a 3 chiffres, par exemple 007.');
    const copie = corriger(ev, numero, reponses);
    maj((e) => {
      const l = (e.prof.copies[id] ?? []).filter((x) => x.numero !== numero);
      return { ...e, prof: { ...e.prof, copies: { ...e.prof.copies, [id]: [...l, { numero, reponses: reponses.map((r) => r ?? '-').join(''), a_verifier: [] }] } } };
    });
    Alert.alert('Copie enregistrée', `Élève ${numero} : ${copie.note}/${copie.sur}. Elle apparaît dans « Ma classe · ${ev.titre} ».`);
    setNumero('');
    setReponses(ev.questions.map(() => null));
  };

  return (
    <Ecran>
      <EnTete titre="Corriger une copie" sous={ev.titre} />
      <Carte>
        <Titre>Numéro de l'élève</Titre>
        <Champ valeur={numero} changer={(t) => setNumero(t.replace(/\D/g, '').slice(0, 3))} indice="000" clavier="number-pad" style={{ fontSize: 26, letterSpacing: 8, fontFamily: POLICE.grasse }} />
        <Sous>Touchez la lettre cochée par l'élève ; encore une fois pour l'effacer (réponse vide).</Sous>
      </Carte>
      <Carte>
        {ev.questions.map((q, i) => (
          <View key={q.n} style={{ flexDirection: 'row', alignItems: 'center', gap: 8, paddingVertical: 3 }}>
            <Text style={{ width: 28, textAlign: 'right', fontFamily: POLICE.grasse, color: c.texte }}>{q.n}</Text>
            {OPTIONS.slice(0, q.options.length).map((o) => {
              const pris = reponses[i] === o;
              return (
                <Pressable key={o} accessibilityLabel={`Question ${q.n}, réponse ${o}`} onPress={() => choisir(i, o)}
                  style={{ width: 46, height: 46, borderRadius: 23, backgroundColor: pris ? '#FFEE32' : c.creux, alignItems: 'center', justifyContent: 'center' }}>
                  <Text style={{ color: pris ? '#0A1436' : c.texte, fontFamily: POLICE.grasse }}>{o}</Text>
                </Pressable>
              );
            })}
          </View>
        ))}
      </Carte>
      <Bouton titre="Corriger et enregistrer" onPress={valider} desactive={!numeroValide(numero)} />
      <Bouton titre="Retour à la classe" discret onPress={() => router.back()} />
    </Ecran>
  );
}
