// Espace élève : programme du jour (repris de Dabord) et résultats reçus.
import { router, useFocusEffect } from 'expo-router';
import { useCallback, useState } from 'react';
import { Pressable, ScrollView, Text, View } from 'react-native';

import { diagnostiquer } from '../../coeur/diagnostic.ts';
import { corriger } from '../../coeur/evaluation.ts';
import type { Paquet } from '../../coeur/paquet.ts';
import { cleJour, type Tache } from '../../coeur/programme.ts';
import { VueDiagnostic } from '../../composants/VueDiagnostic.tsx';
import { EVALUATIONS } from '../../donnees/index.ts';
import { enregistrerTaches, paquetsRecus, taches as lireTaches } from '../../stockage.ts';
import { Bouton, Carte, POLICE, Sous, Titre, useTheme } from '../../ui.tsx';

export default function EspaceEleve() {
  const { c, s } = useTheme();
  const [recus, setRecus] = useState<Paquet[]>([]);
  const [taches, setTaches] = useState<Tache[]>([]);

  useFocusEffect(
    useCallback(() => {
      paquetsRecus().then(setRecus);
      lireTaches().then(setTaches);
    }, []),
  );

  const basculer = async (id: string) => {
    const t = taches.map((x) => (x.id === id ? { ...x, finie: !x.finie, faites: x.finie ? 0 : x.minutes } : x));
    setTaches(t);
    await enregistrerTaches(t);
  };

  const aujourdhui = cleJour(new Date());
  const duJour = taches.filter((t) => t.pour <= aujourdhui && !t.finie);
  const plusTard = taches.filter((t) => t.pour > aujourdhui);

  return (
    <ScrollView style={s.ecran} contentContainerStyle={s.contenu}>
      <Bouton titre="Scanner le QR de mon enseignant" onPress={() => router.push('/eleve/scanner')} />

      <Carte>
        <Titre>Aujourd'hui</Titre>
        {duJour.length === 0 ? (
          <Sous>{taches.length ? 'Rien à faire aujourd’hui.' : 'Scanne ton résultat pour recevoir ton programme.'}</Sous>
        ) : (
          duJour.map((t) => <LigneTache key={t.id} t={t} onPress={() => basculer(t.id)} />)
        )}
      </Carte>

      {plusTard.length > 0 && (
        <Carte>
          <Titre>Les jours suivants</Titre>
          {plusTard.map((t) => (
            <LigneTache key={t.id} t={t} onPress={() => basculer(t.id)} />
          ))}
        </Carte>
      )}

      {recus.map((p) => {
        const ev = EVALUATIONS[p.evaluation];
        if (!ev) return null;
        const copie = corriger(ev, p.numero, p.reponses, p.douteuses);
        return (
          <View key={p.evaluation} style={{ gap: 12 }}>
            <Carte>
              <Titre>
                {ev.titre} : {copie.note}/{copie.sur}
              </Titre>
            </Carte>
            <VueDiagnostic ev={ev} diag={diagnostiquer(ev, copie)} />
          </View>
        );
      })}
    </ScrollView>
  );
}

function LigneTache({ t, onPress }: { t: Tache; onPress: () => void }) {
  const { c, s } = useTheme();
  return (
    <Pressable onPress={onPress} accessibilityRole="checkbox" accessibilityState={{ checked: t.finie }} style={{ flexDirection: 'row', gap: 10, alignItems: 'center', paddingVertical: 6 }}>
      <View
        style={{
          width: 24,
          height: 24,
          borderRadius: 6,
          borderWidth: 2,
          borderColor: c.accent,
          backgroundColor: t.finie ? c.accent : 'transparent',
        }}
      />
      <View style={{ flex: 1 }}>
        <Text style={[s.texte, t.finie && { textDecorationLine: 'line-through', color: c.doux }]}>{t.titre}</Text>
        <Sous>
          {t.pour} · {t.minutes} min
        </Sous>
      </View>
    </Pressable>
  );
}
