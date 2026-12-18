// Premier écran : « Bienvenue. Qui es-tu ? », comme dans Dabord-Relais.
// Le professeur et l'administrateur ont un code : un élève ne peut pas ouvrir la page de la classe.
import { Redirect } from 'expo-router';
import { useState } from 'react';
import { Alert, View } from 'react-native';

import { empreinte, useEtat, type Profil } from '../etat.tsx';
import { Bouton, BoutonTheme, Carte, Champ, Ecran, EnTete, Icone, JAUNE, Sous, Texte, Titre, useLarge, useTheme } from '../ui.tsx';

export const ACCUEIL: Record<Exclude<Profil, ''>, string> = { eleve: '/eleve', professeur: '/classe', admin: '/crise' };

export default function Accueil() {
  const { etat } = useEtat();
  if (etat.profil) return <Redirect href={ACCUEIL[etat.profil] as '/eleve'} />;
  return <ChoixProfil />;
}

export function ChoixProfil() {
  const { maj, etat } = useEtat();
  const { c } = useTheme();
  const large = useLarge();
  const [demande, setDemande] = useState<'professeur' | 'admin' | null>(null);
  const [code, setCode] = useState('');
  const [encore, setEncore] = useState('');

  const entrer = () => {
    if (!demande) return;
    if (!etat.code) {
      if (code.length < 4) return Alert.alert('Code trop court', 'Il faut au moins 4 caractères.');
      if (code !== encore) return Alert.alert('Les deux codes sont différents', 'Recommence.');
      maj((e) => ({ ...e, code: empreinte(code), profil: demande }));
    } else {
      if (empreinte(code) !== etat.code) return Alert.alert('Code faux', "Ce n'est pas le bon code.");
      maj((e) => ({ ...e, profil: demande }));
    }
  };

  const carte = (icone: string, titre: string, texte: string, bouton: string, action: () => void) => (
    <Carte style={{ flex: large ? 1 : undefined }}>
      <Icone nom={icone} taille={40} couleur={JAUNE} />
      <Titre style={{ fontSize: 24 }}>{titre}</Titre>
      <Sous>{texte}</Sous>
      <Bouton titre={bouton} onPress={action} style={{ alignSelf: 'flex-start' }} />
    </Carte>
  );

  return (
    <Ecran>
      <EnTete titre={"Bienvenue. Qui es-tu\u00A0?"} sous="Choisis une fois. Tu pourras changer dans les réglages." droite={<BoutonTheme />} />
      {demande ? (
        <Carte>
          <Titre>{demande === 'admin' ? 'Code administrateur' : 'Code du professeur'}</Titre>
          <Sous>
            {etat.code
              ? 'Tape ton code.'
              : 'Choisis ton code. Il protège la page de la classe. Garde-le pour toi : il sera demandé à chaque changement de profil.'}
          </Sous>
          <Champ valeur={code} changer={setCode} indice="Code" secret />
          {!etat.code ? <Champ valeur={encore} changer={setEncore} indice="Retape le même code" secret /> : null}
          <View style={{ flexDirection: 'row', gap: 10 }}>
            <Bouton titre="Entrer" onPress={entrer} />
            <Bouton titre="Annuler" discret onPress={() => { setDemande(null); setCode(''); setEncore(''); }} />
          </View>
        </Carte>
      ) : (
        <View style={{ gap: 14 }}>
          <View style={{ flexDirection: large ? 'row' : 'column', gap: 14 }}>
            {carte('prof', 'Élève', 'Ta journée, ton programme, tes progrès et ton rattrapage.', 'Je suis élève', () => maj((e) => ({ ...e, profil: 'eleve' })))}
            {carte('classe', 'Professeur', 'Corriger les copies, voir ce que ta classe a compris, aider chaque élève.', 'Je suis professeur', () => setDemande('professeur'))}
          </View>
          {carte('crise', 'Administrateur', "Tester l'application sur des pannes : la console de crise.", 'Je suis administrateur', () => setDemande('admin'))}
          <Texte style={{ color: c.doux, fontSize: 14 }}>
            Le professeur et l'administrateur ont un code : un élève ne peut pas ouvrir la page de la classe. Tout reste sur ce téléphone, sans Internet.
          </Texte>
        </View>
      )}
    </Ecran>
  );
}
