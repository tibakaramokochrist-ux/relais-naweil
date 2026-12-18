// « Aujourd'hui » : ajouter une chose à finir, ce qu'il faut faire aujourd'hui d'abord, puis ensuite.
import { router } from 'expo-router';
import { useState } from 'react';
import { Text, View } from 'react-native';

import { aFaire, cle, ensuite, JOURS_COURTS, majuscule, nouvelleTache, numero, plusJours } from '../../coeur/dabord.ts';
import { flamme, recompense } from '../../coeur/eleve.ts';
import { useEtat } from '../../etat.tsx';
import { LigneTache } from '../../composants/LigneTache.tsx';
import { Bouton, Carte, Champ, Ecran, EnTete, Icone, JAUNE, Puce, Puces, Sous, Texte, Titre, useTheme } from '../../ui.tsx';

const DUREES = [15, 30, 45, 60, 120, 180];
const duree = (m: number) => (m < 60 ? `${m} min` : `${m / 60} h`);

export default function Aujourdhui() {
  const { etat, maj } = useEtat();
  const { c } = useTheme();
  const m = new Date();
  const [titre, setTitre] = useState('');
  const [jour, setJour] = useState(0);
  const [minutes, setMinutes] = useState(30);
  const taches = etat.eleve.taches;
  const maintenant = aFaire(taches, m);
  const apres = ensuite(taches, m);
  const jours = flamme(taches, m);

  const ajouter = () => {
    if (!titre.trim()) return;
    const pour = jour === 7 ? cle(plusJours(m, 10)) : cle(plusJours(m, jour));
    maj((e) => ({ ...e, eleve: { ...e.eleve, taches: [...e.eleve.taches, nouvelleTache({ titre: titre.trim(), pour, minutes })] } }));
    setTitre('');
  };

  return (
    <Ecran>
      <EnTete
        titre="Aujourd'hui"
        sous={recompense(taches, m)}
        droite={
          <View style={{ flexDirection: 'row', alignItems: 'center', gap: 6, backgroundColor: c.creux, borderRadius: 18, paddingHorizontal: 12, paddingVertical: 6 }}>
            <Text style={{ fontSize: 18 }}>🔥</Text>
            <Texte gras>{jours}</Texte>
          </View>
        }
      />
      <Carte>
        <View style={{ flexDirection: 'row', gap: 8 }}>
          <View style={{ flex: 1 }}>
            <Champ valeur={titre} changer={setTitre} indice="Ajoute une chose à finir" />
          </View>
          <Bouton titre="Ajouter" onPress={ajouter} />
        </View>
        <Sous>Pour</Sous>
        <Puces>
          {['Aujourd’hui', 'Demain', ...[2, 3, 4, 5, 6].map((k) => majuscule(JOURS_COURTS[numero(plusJours(m, k))])), 'Plus tard'].map((x, k) => (
            <Puce key={x} titre={x} choisie={jour === k} onPress={() => setJour(k)} />
          ))}
        </Puces>
        <Sous>Durée</Sous>
        <Puces>
          {DUREES.map((d) => (
            <Puce key={d} titre={duree(d)} choisie={minutes === d} onPress={() => setMinutes(d)} />
          ))}
        </Puces>
      </Carte>

      <Carte>
        <Titre>À faire aujourd'hui</Titre>
        {maintenant.length === 0 ? <Sous>Rien d'urgent. Tu peux avancer sur la suite, ou te reposer.</Sous> : maintenant.map((t) => <LigneTache key={t.id} t={t} />)}
        {apres.length ? <Titre style={{ marginTop: 8 }}>Ensuite</Titre> : null}
        {apres.slice(0, 12).map((t) => <LigneTache key={t.id} t={t} />)}
      </Carte>

      {taches.length === 0 ? (
        <Carte style={{ borderWidth: 2, borderColor: JAUNE }}>
          <View style={{ flexDirection: 'row', gap: 10, alignItems: 'center' }}>
            <Icone nom="qr" couleur={JAUNE} />
            <Titre>Tu as eu un contrôle ?</Titre>
          </View>
          <Sous>Scanne le code que ton professeur te montre : ton rattrapage se place tout seul dans ta semaine.</Sous>
          <Bouton titre="Recevoir mes résultats" onPress={() => router.push('/eleve/scanner')} />
        </Carte>
      ) : null}
    </Ecran>
  );
}
