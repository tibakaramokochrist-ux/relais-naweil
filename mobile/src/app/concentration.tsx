// Séance de concentration (Concentration.cs de Dabord) : un minuteur sur la tâche, la méthode et l'exercice
// sous les yeux, puis « J'ai fini » ou « Pause ». Sur Android, l'application ne bloque pas les autres
// applications (Dabord le fait sur Windows) : elle demande de poser le téléphone en mode silencieux.
import { router, useLocalSearchParams } from 'expo-router';
import { useEffect, useState } from 'react';
import { Text, View } from 'react-native';

import { cle } from '../coeur/dabord.ts';
import { lineaire } from '../coeur/formules.ts';
import { useEtat } from '../etat.tsx';
import { Bouton, Carte, Ecran, JAUNE, NUIT, POLICE, Sous, Texte, Titre, useTheme } from '../ui.tsx';

export default function Concentration() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const { etat, maj } = useEtat();
  const { c } = useTheme();
  const t = etat.eleve.taches.find((x) => x.id === id);
  const [secondes, setSecondes] = useState(0);
  const [marche, setMarche] = useState(true);
  const [fini, setFini] = useState(false);
  useEffect(() => {
    if (!marche) return;
    const h = setInterval(() => setSecondes((s) => s + 1), 1000);
    return () => clearInterval(h);
  }, [marche]);
  if (!t) return null;
  const voulu = Math.max(5, t.minutes - t.faites) * 60;
  const reste = Math.max(0, voulu - secondes);
  const mm = String(Math.floor(reste / 60)).padStart(2, '0');
  const ss = String(reste % 60).padStart(2, '0');

  const garder = (finie: boolean) => {
    const minutes = Math.round(secondes / 60);
    maj((e) => ({
      ...e,
      eleve: { ...e.eleve, taches: e.eleve.taches.map((x) => (x.id === t.id ? { ...x, faites: x.faites + minutes, finie: finie || x.finie, finieLe: finie ? cle(new Date()) : x.finieLe } : x)) },
    }));
  };

  if (fini)
    return (
      <Ecran>
        <Carte style={{ backgroundColor: JAUNE, alignItems: 'center', paddingVertical: 32 }}>
          <Text style={{ fontSize: 56 }}>🎉</Text>
          <Titre style={{ color: NUIT, fontSize: 26, textAlign: 'center' }}>Bravo, c'est fait !</Titre>
          <Texte style={{ color: NUIT, textAlign: 'center' }}>« {lineaire(t.titre)} » est fini. Ta flamme continue.</Texte>
        </Carte>
        <Bouton titre="Revenir à ma journée" onPress={() => router.replace('/eleve')} />
      </Ecran>
    );

  return (
    <Ecran>
      <Sous>Concentration</Sous>
      <Titre style={{ fontSize: 24 }}>{lineaire(t.titre)}</Titre>
      <Carte style={{ alignItems: 'center', paddingVertical: 28, backgroundColor: c.heros }}>
        <Text style={{ fontFamily: POLICE.grasse, fontSize: 64, color: '#FFFFFF', fontVariant: ['tabular-nums'] }}>{mm}:{ss}</Text>
        <Sous style={{ color: '#DCE3FF' }}>{marche ? 'Pose ton téléphone en silencieux. Une seule chose à la fois.' : 'En pause.'}</Sous>
      </Carte>
      {t.explication ? (
        <Carte>
          <Titre>La méthode</Titre>
          <Texte>{lineaire(t.explication)}</Texte>
          {t.exercice ? <Sous>Exercice : {lineaire(t.exercice)}</Sous> : null}
        </Carte>
      ) : null}
      <View style={{ flexDirection: 'row', gap: 10, flexWrap: 'wrap' }}>
        <Bouton titre="J'ai fini" onPress={() => { garder(true); setFini(true); }} />
        <Bouton titre={marche ? 'Pause' : 'Reprendre'} discret onPress={() => setMarche(!marche)} />
        <Bouton titre="Arrêter" discret onPress={() => { garder(false); router.back(); }} />
      </View>
    </Ecran>
  );
}
