// Réglages communs aux trois profils : thème, changer de profil, effacer les données.
import { router } from 'expo-router';
import { Alert, View } from 'react-native';

import { useEtat } from '../etat.tsx';
import { Bouton, Carte, Ecran, EnTete, Puce, Puces, Sous, Titre, useTheme } from '../ui.tsx';

export function Reglages() {
  const { etat, maj } = useEtat();
  const { mode, changer } = useTheme();
  const nom = { eleve: 'Élève', professeur: 'Professeur', admin: 'Administrateur', '': '' }[etat.profil];
  return (
    <Ecran>
      <EnTete titre="Réglages" sous={`Profil : ${nom}. Tout est gardé sur ce téléphone, rien ne part sur Internet.`} />
      <Carte>
        <Titre>Apparence</Titre>
        <Puces>
          <Puce titre="Sombre" choisie={mode === 'sombre'} onPress={() => changer('sombre')} />
          <Puce titre="Clair" choisie={mode === 'clair'} onPress={() => changer('clair')} />
        </Puces>
      </Carte>
      <Carte>
        <Titre>Profil</Titre>
        <Sous>Changer de profil ramène à l'écran « Qui es-tu ? ». Le professeur et l'administrateur redonnent leur code.</Sous>
        <Bouton titre="Changer de profil" discret onPress={() => { maj((e) => ({ ...e, profil: '' })); router.replace('/'); }} />
      </Carte>
      <Carte>
        <Titre>Mes données</Titre>
        <Sous>
          {etat.eleve.taches.length} tâche(s), {etat.eleve.bilans.length} contrôle(s) reçu(s), {Object.values(etat.prof.copies).flat().length} copie(s) corrigée(s) sur ce téléphone.
        </Sous>
        <View style={{ flexDirection: 'row' }}>
          <Bouton titre="Tout effacer" discret onPress={() =>
            Alert.alert('Tout effacer ?', 'Les tâches, les résultats reçus et les copies corrigées sur ce téléphone seront supprimés. On ne peut pas revenir en arrière.', [
              { text: 'Annuler', style: 'cancel' },
              { text: 'Effacer', style: 'destructive', onPress: () => maj((e) => ({ ...e, eleve: { taches: [], bilans: [], eleve: '', cours: [], interets: [] }, prof: { copies: {}, avis: {}, modifs: {}, montres: {} } })) },
            ])
          } />
        </View>
      </Carte>
      <Carte>
        <Titre>À propos</Titre>
        <Sous>Dabord-Relais, édition mobile. Projet Relais, NAWEIL Hackathon 2026. Sans compte, sans Internet, sans publicité.</Sous>
      </Carte>
    </Ecran>
  );
}
