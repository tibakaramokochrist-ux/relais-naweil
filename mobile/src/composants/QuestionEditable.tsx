// Une question proposée par l'IA, que le professeur relit et peut modifier (éditeur de Dabord-Relais).
// La proposition de l'IA reste gardée : « Revenir à l'IA » la remet.
import { useState } from 'react';
import { Pressable, Text, View } from 'react-native';

import { appliquer, type QuestionFaite } from '../coeur/classe.ts';
import { lineaire } from '../coeur/formules.ts';
import { useEtat } from '../etat.tsx';
import { Bouton, Champ, Etiquette, POLICE, Sous, Texte, useTheme } from '../ui.tsx';

const L = ['A', 'B', 'C', 'D'];

export function QuestionEditable({ q: qIa, numero, erreurs, corrige = true }: { q: QuestionFaite; numero: number; erreurs: Record<string, string>; corrige?: boolean }) {
  const { etat, maj } = useEtat();
  const { c } = useTheme();
  const q = appliquer(qIa, etat.prof.modifs);
  const [edition, setEdition] = useState(false);
  const [texte, setTexte] = useState(q.texte);
  const [options, setOptions] = useState(q.options);
  const [bonne, setBonne] = useState(q.bonne);

  const enregistrer = () => {
    maj((e) => ({ ...e, prof: { ...e.prof, modifs: { ...e.prof.modifs, [q.cle]: { texte, options, bonne } } } }));
    setEdition(false);
  };
  const revenir = () => {
    maj((e) => {
      const modifs = { ...e.prof.modifs };
      delete modifs[q.cle];
      return { ...e, prof: { ...e.prof, modifs } };
    });
    setTexte(qIa.texte);
    setOptions(qIa.options);
    setBonne(qIa.bonne);
    setEdition(false);
  };

  if (edition)
    return (
      <View style={{ gap: 8, backgroundColor: c.creux, borderRadius: 14, padding: 12 }}>
        <Sous>Question {numero} : l'énoncé</Sous>
        <Champ valeur={texte} changer={setTexte} lignes={2} style={{ backgroundColor: c.carte }} />
        <Sous>Les réponses (touchez la lettre de la bonne réponse)</Sous>
        {options.map((o, i) => (
          <View key={i} style={{ flexDirection: 'row', gap: 8, alignItems: 'center' }}>
            <Pressable accessibilityLabel={`Bonne réponse ${L[i]}`} onPress={() => setBonne(i)}
              style={{ width: 36, height: 36, borderRadius: 18, alignItems: 'center', justifyContent: 'center', backgroundColor: bonne === i ? c.ok : c.carte }}>
              <Text style={{ fontFamily: POLICE.grasse, color: bonne === i ? '#0A1436' : c.texte }}>{L[i]}</Text>
            </Pressable>
            <View style={{ flex: 1 }}>
              <Champ valeur={o} changer={(t) => setOptions(options.map((x, k) => (k === i ? t : x)))} style={{ backgroundColor: c.carte }} />
            </View>
          </View>
        ))}
        <View style={{ flexDirection: 'row', gap: 8, flexWrap: 'wrap' }}>
          <Bouton titre="Enregistrer" petit onPress={enregistrer} />
          <Bouton titre="Annuler" petit discret onPress={() => setEdition(false)} />
          {q.par === 'professeur' ? <Bouton titre="Revenir à l'IA" petit discret onPress={revenir} /> : null}
        </View>
      </View>
    );

  return (
    <View style={{ gap: 6, paddingVertical: 4 }}>
      <View style={{ flexDirection: 'row', gap: 8, alignItems: 'flex-start' }}>
        <Texte gras style={{ width: 26 }}>{numero}.</Texte>
        <Texte style={{ flex: 1 }}>{lineaire(q.texte)}</Texte>
        <Pressable accessibilityRole="button" onPress={() => { setTexte(q.texte); setOptions(q.options); setBonne(q.bonne); setEdition(true); }} hitSlop={8}>
          <Text style={{ color: c.bleu, fontFamily: POLICE.grasse }}>Modifier</Text>
        </Pressable>
      </View>
      <View style={{ marginLeft: 34, gap: 3 }}>
        {q.options.map((o, i) => (
          <Texte key={i} style={{ fontSize: 15, color: corrige && i === q.bonne ? c.ok : c.texte }} gras={corrige && i === q.bonne}>
            {L[i]}) {lineaire(o)}{corrige && i === q.bonne ? '  ✓' : ''}
          </Texte>
        ))}
        {corrige
          ? Object.entries(q.pieges).map(([i, code]) => (
              <Sous key={i}>Si {L[Number(i)]} : {lineaire(erreurs[code] ?? code)}.</Sous>
            ))
          : null}
        <Etiquette texte={q.par === 'professeur' ? 'Modifié par vous' : "Proposé par l'IA"} fond={q.par === 'professeur' ? c.okClair : c.creux} encre={q.par === 'professeur' ? c.ok : c.doux} />
      </View>
    </View>
  );
}
