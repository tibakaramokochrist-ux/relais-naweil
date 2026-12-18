// Console de crise de l'administrateur : les 7 scénarios du cahier des charges.
// Les mesures viennent du vrai programme, rejoué sur le PC (correcteur/crise.py) avec des données
// synthétiques ; le téléphone les montre, il ne les invente pas. Le scénario « Internet coupé » est
// aussi vrai ici : cette application ne se connecte jamais.
import { router } from 'expo-router';
import { useState } from 'react';
import { Pressable, View } from 'react-native';

import { CRISE } from '../donnees/index.ts';
import { Carte, Ecran, EnTete, Etiquette, Icone, Sous, Texte, Titre, useTheme } from '../ui.tsx';

// Titres avec leurs accents (le fichier du PC les écrit sans).
const TITRES: Record<string, string> = {
  'Coupure de courant pendant la correction': 'Coupure de courant pendant la correction',
  'Synchronisation interrompue': 'Synchronisation interrompue',
  "1 million d'utilisateurs, budget -80 %": "1 million d'élèves, budget −80 %",
  'Internet coupe et IA du fournisseur en panne': "Internet coupé et IA du fournisseur en panne",
  'Biais : crayon pale contre stylo fonce': 'Biais : crayon pâle contre stylo foncé',
  'Classe de 80 eleves': 'Classe de 80 élèves',
  '10 PC pour 300 eleves': '10 PC pour 300 élèves',
};

const valeur = (v: unknown) => (typeof v === 'number' ? v.toLocaleString('fr-FR') : typeof v === 'boolean' ? (v ? 'oui' : 'non') : String(v));

export default function Crise() {
  const { c } = useTheme();
  const [ouvert, setOuvert] = useState<string | null>(null);
  const l = Object.entries(CRISE);
  const tiennent = l.filter(([, s]) => s.tient).length;
  return (
    <Ecran>
      <EnTete
        titre="Console de crise"
        sous="Les pannes du cahier des charges, rejouées sur le vrai programme du PC avec des données synthétiques (élèves inventés)."
        droite={
          <Pressable accessibilityLabel="Réglages" onPress={() => router.push('/crise-reglages')} hitSlop={10}>
            <Icone nom="reglages" couleur={c.doux} />
          </Pressable>
        }
      />
      <Carte style={{ backgroundColor: c.heros }}>
        <Texte gras style={{ color: '#FFFFFF', fontSize: 34 }}>{tiennent} / {l.length}</Texte>
        <Sous style={{ color: '#DCE3FF' }}>scénarios où Relais tient. Touchez un scénario pour voir les mesures.</Sous>
      </Carte>
      {l.map(([nom, s]) => (
        <Pressable key={nom} onPress={() => setOuvert(ouvert === nom ? null : nom)}>
          <Carte>
            <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', gap: 8 }}>
              <Titre style={{ flex: 1 }}>{TITRES[nom] ?? nom}</Titre>
              <Etiquette texte={s.tient ? 'Tient' : 'Ne tient pas'} fond={s.tient ? c.okClair : c.alerteClair} encre={s.tient ? c.ok : c.alerte} />
            </View>
            {ouvert === nom ? (
              <View style={{ gap: 6 }}>
                <Texte>{s.explication}</Texte>
                {Object.entries(s.mesures).filter(([, v]) => typeof v !== 'object').map(([k, v]) => (
                  <Sous key={k}>{k.replace(/_/g, ' ')} : {valeur(v)}</Sous>
                ))}
                <Sous>Durée de l'essai sur le PC : {Math.round(s.duree_s)} s.</Sous>
              </View>
            ) : null}
          </Carte>
        </Pressable>
      ))}
      <Carte>
        <Titre>Vérifié aussi sur ce téléphone</Titre>
        <Sous>Hors connexion : l'application n'a besoin d'aucun réseau (aucune adresse Internet dans son code). Le diagnostic du téléphone redonne exactement celui du PC sur 240 copies d'essai.</Sous>
      </Carte>
    </Ecran>
  );
}
