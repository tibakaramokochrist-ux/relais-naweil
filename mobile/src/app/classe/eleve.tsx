// La copie d'un élève : ses réponses, la cause trouvée par l'IA (et pourquoi), et le choix du professeur,
// qui peut changer ou annuler la cause. La proposition de l'IA reste notée à côté.
import { router, useLocalSearchParams } from 'expo-router';
import { useState } from 'react';
import { View } from 'react-native';

import { lineaire } from '../../coeur/formules.ts';
import { jourCourt, useClasses } from '../../classes.ts';
import { useEtat } from '../../etat.tsx';
import { Bouton, Carte, Champ, Ecran, EnTete, Etiquette, Puce, Puces, Sous, Texte, Titre, useTheme } from '../../ui.tsx';

export default function CopieEleve() {
  const { classe, numero } = useLocalSearchParams<{ classe: string; numero: string }>();
  const b = useClasses().find((x) => x.id === classe);
  const e = b?.eleves.find((x) => x.numero === numero);
  const { etat, maj } = useEtat();
  const { c } = useTheme();
  const avis = etat.prof.avis[classe]?.[numero];
  const [choix, setChoix] = useState(avis?.notion ?? '');
  const [remarque, setRemarque] = useState(avis?.remarque ?? '');
  if (!b || !e) return null;

  const garder = (notion: string) =>
    maj((x) => ({ ...x, prof: { ...x.prof, avis: { ...x.prof.avis, [classe]: { ...x.prof.avis[classe], [numero]: { notion, remarque } } } } }));
  const revenir = () =>
    maj((x) => {
      const a = { ...x.prof.avis[classe] };
      delete a[numero];
      return { ...x, prof: { ...x.prof, avis: { ...x.prof.avis, [classe]: a } } };
    });

  return (
    <Ecran>
      <EnTete titre={`Élève ${e.numero}`} sous={`${e.note}/${e.sur} au contrôle « ${b.ev.titre} »${b.date ? `, ${jourCourt(b.date)}` : ''}`} />
      <Carte>
        <Titre>L'IA propose</Titre>
        {e.causeIa ? (
          <>
            <Texte gras>{lineaire(e.causeIa.nom)} ({e.causeIa.classe})</Texte>
            <Sous>Sûre à {Math.round(e.causeIa.certitude * 100)} %{e.causeIa.certaine ? '' : ' : piste à vérifier'}.</Sous>
            {e.diag.cause?.explique.length ? <Sous>Elle explique aussi : {e.diag.cause.explique.map(lineaire).join(', ')}.</Sous> : null}
          </>
        ) : (
          <Sous>Pas de lacune trouvée.</Sous>
        )}
        <Sous>Hypothèses comparées : {e.diag.hypotheses.map((h) => `${lineaire(h.hypothese)} ${Math.round(h.probabilite * 100)} %`).join(' · ')}</Sous>
      </Carte>

      <Carte>
        <Titre>Votre choix</Titre>
        <Sous>Vous connaissez l'élève : changez la cause si l'IA se trompe, ou annulez-la. Votre choix passe devant celui de l'IA dans son résultat.</Sous>
        <Puces>
          {Object.entries(b.ev.notions).map(([id, n]) => <Puce key={id} titre={`${lineaire(n.nom)} (${n.classe})`} choisie={choix === id} onPress={() => setChoix(id)} />)}
          <Puce titre="Aucune cause (annuler)" choisie={choix === 'aucune'} onPress={() => setChoix('aucune')} />
        </Puces>
        <Champ valeur={remarque} changer={setRemarque} indice="Un mot pour l'élève (facultatif)" lignes={2} />
        <View style={{ flexDirection: 'row', gap: 10, flexWrap: 'wrap' }}>
          <Bouton titre="Garder mon choix" onPress={() => choix && garder(choix)} desactive={!choix} />
          {avis ? <Bouton titre="Revenir à l'IA" discret onPress={() => { revenir(); setChoix(''); setRemarque(''); }} /> : null}
        </View>
        {avis ? <Etiquette texte={`Choisi par vous : ${avis.notion === 'aucune' ? 'aucune cause' : lineaire(b.ev.notions[avis.notion]?.nom ?? '')}`} fond={c.okClair} encre={c.ok} /> : null}
      </Carte>

      <Carte>
        <Titre>Ses réponses</Titre>
        {b.ev.questions.map((q, i) => {
          const r = e.reponses[i];
          const juste = r === q.bonne;
          return (
            <View key={q.n} style={{ flexDirection: 'row', gap: 8 }}>
              <Texte gras style={{ width: 28 }}>{q.n}</Texte>
              <Texte style={{ flex: 1, fontSize: 15 }}>
                {r ?? 'vide'} {juste ? '✓' : `✗ (bonne : ${q.bonne})`}
                {!juste && r && q.pieges[r] ? ` — ${lineaire(b.ev.erreurs[q.pieges[r]!] ?? '')}` : ''}
                {e.aVerifier.includes(q.n) ? ' — à vérifier' : ''}
              </Texte>
            </View>
          );
        })}
      </Carte>
      <Bouton titre="Montrer son code" onPress={() => router.push({ pathname: '/classe/qr', params: { classe, numero } })} />
    </Ecran>
  );
}
