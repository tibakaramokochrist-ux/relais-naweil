// La classe : les copies corrigées et les erreurs les plus fréquentes.
import { router, useFocusEffect, useLocalSearchParams } from 'expo-router';
import { useCallback, useMemo, useState } from 'react';
import { Pressable, Text, View } from 'react-native';

import { corriger } from '../../../coeur/evaluation.ts';
import type { Paquet } from '../../../coeur/paquet.ts';
import { EVALUATIONS } from '../../../donnees/index.ts';
import { copies } from '../../../stockage.ts';
import { Bouton, Carte, Page, Sous, Surtitre, Titre, useUi } from '../../../ui.tsx';

export default function Classe() {
  const { ev: id } = useLocalSearchParams<{ ev: string }>();
  const ev = EVALUATIONS[id];
  const { C, s } = useUi();
  const [lues, setLues] = useState<Record<string, Paquet>>({});

  useFocusEffect(
    useCallback(() => {
      copies(id).then(setLues);
    }, [id]),
  );

  const resultats = useMemo(
    () =>
      ev
        ? Object.values(lues)
            .map((p) => corriger(ev, p.numero, p.reponses, p.douteuses))
            .sort((a, b) => a.numero.localeCompare(b.numero))
        : [],
    [lues, ev],
  );

  const erreursClasse = useMemo(() => {
    if (!ev) return [];
    const parErreur: Record<string, Set<string>> = {};
    for (const r of resultats) for (const e of Object.keys(r.erreurs)) (parErreur[e] ??= new Set()).add(r.numero);
    return Object.entries(parErreur)
      .map(([e, eleves]) => ({ e, texte: ev.erreurs[e] ?? e, eleves: [...eleves] }))
      .sort((a, b) => b.eleves.length - a.eleves.length);
  }, [resultats, ev]);

  if (!ev) return <Page><Text style={s.texte}>Évaluation inconnue.</Text></Page>;
  const moyenne = resultats.length ? resultats.reduce((t, r) => t + r.note, 0) / resultats.length : 0;

  return (
    <Page>
      <Carte>
        <Surtitre>Classe</Surtitre>
        <Titre>{ev.titre}</Titre>
        <Sous>
          {resultats.length} copie(s){resultats.length ? ` · moyenne ${moyenne.toFixed(1)}/${ev.questions.length}` : ''}
        </Sous>
        <Bouton
          titre="Corriger une copie"
          onPress={() => router.push({ pathname: '/enseignant/[ev]/saisie', params: { ev: id } })}
        />
      </Carte>

      {erreursClasse.length > 0 && (
        <Carte>
          <Surtitre>Erreurs de la classe</Surtitre>
          <Titre>Ce qui revient le plus</Titre>
          {erreursClasse.slice(0, 5).map((x) => (
            <View key={x.e} style={{ marginTop: 4 }}>
              <Text style={s.texte}>{x.texte}</Text>
              <Sous>
                {x.eleves.length} élève(s) : {x.eleves.join(', ')}
              </Sous>
            </View>
          ))}
        </Carte>
      )}

      {resultats.length > 0 && (
        <View style={{ gap: 8 }}>
          <Surtitre>Copies corrigées</Surtitre>
          {resultats.map((r) => (
            <Pressable
              key={r.numero}
              accessibilityRole="button"
              accessibilityLabel={`Copie de l’élève ${r.numero}, ${r.note} sur ${r.sur}`}
              onPress={() => router.push({ pathname: '/enseignant/[ev]/[numero]', params: { ev: id, numero: r.numero } })}
            >
              <Carte style={{ flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between' }}>
                <Text style={[s.texte, { fontWeight: '600' }]}>Élève n° {r.numero}</Text>
                <Text style={{ color: r.a_verifier.length ? C.moyen : C.doux }}>
                  {r.a_verifier.length ? `${r.a_verifier.length} à vérifier · ` : ''}
                  <Text style={{ color: C.texte, fontWeight: '700' }}>
                    {r.note}/{r.sur}
                  </Text>
                </Text>
              </Carte>
            </Pressable>
          ))}
        </View>
      )}
    </Page>
  );
}
