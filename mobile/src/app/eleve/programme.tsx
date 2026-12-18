// « Programme » : les 7 prochains jours, cours, séances de travail et passions placés automatiquement
// (même calcul que Programme.Faire de Dabord : repas, trajets, rattrapage le jour prévu).
import { View } from 'react-native';

import { cle, dateLongue, heure, majuscule, programme, type Creneau } from '../../coeur/dabord.ts';
import { lineaire } from '../../coeur/formules.ts';
import { useEtat } from '../../etat.tsx';
import { Carte, Ecran, EnTete, Sous, Texte, Titre, useTheme } from '../../ui.tsx';

export default function Programme() {
  const { etat } = useEtat();
  const { c } = useTheme();
  const m = new Date();
  const { creneaux, alertes } = programme(etat.eleve.taches, m, etat.eleve.cours, etat.eleve.interets);
  const parJour = new Map<string, Creneau[]>();
  for (const x of creneaux) parJour.set(cle(x.jour), [...(parJour.get(cle(x.jour)) ?? []), x]);
  const couleur = { cours: c.bleu, etude: '#FFEE32', passion: c.ok };
  const mot = { cours: 'Cours', etude: 'Travail', passion: 'Passion' };
  return (
    <Ecran>
      <EnTete titre="Mon programme" sous="Tes cours, ton travail et tes passions, placés pour toi sur 7 jours. Le rattrapage tombe le jour prévu : c'est l'espacement qui fait retenir." />
      {alertes.map((a) => (
        <Carte key={a} style={{ backgroundColor: c.moyenClair }}>
          <Texte style={{ color: c.moyen }}>{a}</Texte>
        </Carte>
      ))}
      {[...parJour.entries()].map(([k, l]) => (
        <Carte key={k}>
          <Titre>{majuscule(dateLongue(l[0].jour))}</Titre>
          {l.map((x, i) => (
            <View key={i} style={{ flexDirection: 'row', gap: 12, alignItems: 'center' }}>
              <View style={{ width: 4, alignSelf: 'stretch', borderRadius: 2, backgroundColor: couleur[x.type] }} />
              <View style={{ width: 92 }}>
                <Texte gras style={{ fontSize: 14 }}>{heure(x.debut)} – {heure(x.fin)}</Texte>
                <Sous>{mot[x.type]}</Sous>
              </View>
              <View style={{ flex: 1 }}>
                <Texte>{lineaire(x.nom)}</Texte>
                {x.detail ? <Sous>{x.detail}</Sous> : null}
              </View>
            </View>
          ))}
        </Carte>
      ))}
      {creneaux.length === 0 ? (
        <Carte>
          <Sous>Rien de prévu. Ajoute tes cours (onglet Cours) et des choses à finir (Aujourd'hui) : ton programme se construit tout seul.</Sous>
        </Carte>
      ) : null}
    </Ecran>
  );
}
