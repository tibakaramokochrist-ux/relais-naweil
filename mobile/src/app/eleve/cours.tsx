// « Cours » : l'emploi du temps de la semaine et les passions (temps voulu par semaine).
import { useState } from 'react';
import { Alert, View } from 'react-native';

import { heure, JOURS, majuscule } from '../../coeur/dabord.ts';
import { useEtat } from '../../etat.tsx';
import { Bouton, Carte, Champ, Ecran, EnTete, Puce, Puces, Rondelle, Sous, Texte, Titre } from '../../ui.tsx';

const lireHeure = (t: string) => {
  const m = /^(\d{1,2})(?:[h:](\d{2}))?$/.exec(t.trim());
  return m ? Number(m[1]) * 60 + Number(m[2] ?? 0) : NaN;
};

export default function Cours() {
  const { etat, maj } = useEtat();
  const [nom, setNom] = useState('');
  const [salle, setSalle] = useState('');
  const [jour, setJour] = useState(1);
  const [debut, setDebut] = useState('8h');
  const [fin, setFin] = useState('10h');
  const [passion, setPassion] = useState('');
  const [minutes, setMinutes] = useState(120);

  const ajouter = () => {
    const a = lireHeure(debut), b = lireHeure(fin);
    if (!nom.trim() || !(a < b)) return Alert.alert('Cours', 'Donne un nom, et une heure de début avant la fin (par exemple 8h et 10h).');
    maj((e) => ({ ...e, eleve: { ...e.eleve, cours: [...e.eleve.cours, { nom: nom.trim(), type: '', prof: '', salle: salle.trim(), date: '', jour, debut: a, fin: b }] } }));
    setNom('');
    setSalle('');
  };
  const cours = [...etat.eleve.cours].sort((x, y) => x.jour - y.jour || x.debut - y.debut);

  return (
    <Ecran>
      <EnTete titre="Mes cours" sous="Ton emploi du temps : ton travail se place autour, avec le temps du trajet et des repas." />
      <Carte>
        <Champ valeur={nom} changer={setNom} indice="Matière (ex. Mathématiques)" />
        <Champ valeur={salle} changer={setSalle} indice="Salle (facultatif)" />
        <Puces>
          {[1, 2, 3, 4, 5, 6].map((j) => (
            <Puce key={j} titre={majuscule(JOURS[j])} choisie={jour === j} onPress={() => setJour(j)} />
          ))}
        </Puces>
        <View style={{ flexDirection: 'row', gap: 8 }}>
          <View style={{ flex: 1 }}>
            <Champ valeur={debut} changer={setDebut} indice="Début (8h)" />
          </View>
          <View style={{ flex: 1 }}>
            <Champ valeur={fin} changer={setFin} indice="Fin (10h)" />
          </View>
        </View>
        <Bouton titre="Ajouter le cours" onPress={ajouter} />
      </Carte>
      <Carte>
        <Titre>Ma semaine</Titre>
        {cours.length === 0 ? <Sous>Aucun cours pour l'instant.</Sous> : null}
        {cours.map((x, i) => (
          <View key={i} style={{ flexDirection: 'row', alignItems: 'center', gap: 10 }}>
            <View style={{ flex: 1 }}>
              <Texte gras>{x.nom}</Texte>
              <Sous>{majuscule(JOURS[x.jour])}, {heure(x.debut)} – {heure(x.fin)}{x.salle ? `, ${x.salle}` : ''}</Sous>
            </View>
            <Rondelle icone="poubelle" label="Retirer" onPress={() => maj((e) => ({ ...e, eleve: { ...e.eleve, cours: e.eleve.cours.filter((y) => y !== x) } }))} />
          </View>
        ))}
      </Carte>
      <Carte>
        <Titre>Mes passions</Titre>
        <Sous>Le sport, la musique, le dessin… Ton programme leur garde du temps chaque semaine, après le travail.</Sous>
        <Champ valeur={passion} changer={setPassion} indice="Ma passion" />
        <Puces>
          {[60, 120, 180, 300].map((x) => <Puce key={x} titre={`${x / 60} h / semaine`} choisie={minutes === x} onPress={() => setMinutes(x)} />)}
        </Puces>
        <Bouton titre="Ajouter" discret onPress={() => {
          if (!passion.trim()) return;
          maj((e) => ({ ...e, eleve: { ...e.eleve, interets: [...e.eleve.interets, { nom: passion.trim(), minutesParSemaine: minutes }] } }));
          setPassion('');
        }} />
        {etat.eleve.interets.map((x, i) => (
          <View key={i} style={{ flexDirection: 'row', alignItems: 'center' }}>
            <Texte style={{ flex: 1 }}>{x.nom} : {x.minutesParSemaine / 60} h par semaine</Texte>
            <Rondelle icone="poubelle" label="Retirer" onPress={() => maj((e) => ({ ...e, eleve: { ...e.eleve, interets: e.eleve.interets.filter((y) => y !== x) } }))} />
          </View>
        ))}
      </Carte>
    </Ecran>
  );
}
