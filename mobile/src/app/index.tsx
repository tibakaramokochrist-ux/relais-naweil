import { router } from 'expo-router';
import { Text, View } from 'react-native';

import { Logo } from '../composants/Logo.tsx';
import { useTheme } from '../theme.tsx';
import { Bouton, Carte, ChoixApparence, Duo, Page, Sous, Surtitre, Titre, useUi } from '../ui.tsx';

export default function Accueil() {
  const { choix, changerChoix } = useTheme();
  const { s } = useUi();

  return (
    <Page>
      <Carte style={s.hero}>
        <View style={s.ligne}>
          <Logo taille={64} />
          <View style={{ flex: 1, gap: 2 }}>
            <Text style={s.marque}>Relais</Text>
            <Sous>Corriger. Comprendre. Relancer.</Sous>
          </View>
        </View>
        <Sous>
          Le diagnostic qui relie l’enseignant, l’élève et la classe. Hors connexion, sur un simple téléphone.
        </Sous>
      </Carte>

      <Duo>
        <Carte>
          <Surtitre>Espace enseignant</Surtitre>
          <Titre>La classe en un regard</Titre>
          <Sous>
            Corriger les copies, voir les erreurs qui reviennent et remettre à chaque élève son résultat par QR code.
          </Sous>
          <Bouton titre="Je suis enseignant" onPress={() => router.push('/enseignant')} />
        </Carte>
        <Carte>
          <Surtitre>Espace élève</Surtitre>
          <Titre>Mon diagnostic, mon programme</Titre>
          <Sous>
            Scanne le QR de ton enseignant, comprends ce qui bloque et coche tes révisions du jour.
          </Sous>
          <Bouton titre="Je suis élève" onPress={() => router.push('/eleve')} discret />
        </Carte>
      </Duo>

      <Carte>
        <Titre>Apparence</Titre>
        <Sous>L’application suit le réglage du téléphone. Tu peux aussi choisir, et le choix est gardé.</Sous>
        <ChoixApparence valeur={choix} onChange={changerChoix} />
      </Carte>

      <View style={s.pied}>
        <View style={s.pointVert} />
        <Text style={s.sous}>Fonctionne sans Internet · les données restent sur ce téléphone.</Text>
      </View>
    </Page>
  );
}
