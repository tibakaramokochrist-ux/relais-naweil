import { useFonts } from 'expo-font';
import { Stack } from 'expo-router';
import { StatusBar } from 'expo-status-bar';
import { Text, View } from 'react-native';

import { BoutonTheme, FournisseurTheme, Logo, POLICE, useTheme } from '../ui.tsx';

export default function Disposition() {
  // Police chargée au démarrage (et non par le plugin de fabrication) pour marcher aussi dans Expo Go :
  // la démonstration sur iPhone passe par Expo Go, gratuit (budget zéro).
  const [pret] = useFonts({
    [POLICE.normale]: require('../../assets/polices/AtkinsonHyperlegible-Regular.ttf'),
    [POLICE.grasse]: require('../../assets/polices/AtkinsonHyperlegible-Bold.ttf'),
  });
  if (!pret) return null;
  return (
    <FournisseurTheme>
      <Pile />
    </FournisseurTheme>
  );
}

function TitreAccueil() {
  const { c } = useTheme();
  return (
    <View style={{ flexDirection: 'row', alignItems: 'center', gap: 10 }}>
      <Logo taille={30} />
      <Text style={{ fontFamily: POLICE.grasse, fontSize: 22, color: c.texte }}>
        relais<Text style={{ color: c.marque }}>.</Text>
      </Text>
    </View>
  );
}

function Pile() {
  const { c, mode } = useTheme();
  return (
    <>
      <StatusBar style={mode === 'sombre' ? 'light' : 'dark'} />
      <Stack
        screenOptions={{
          headerStyle: { backgroundColor: c.fond },
          headerShadowVisible: false,
          headerTintColor: c.accent,
          headerTitleStyle: { color: c.texte, fontFamily: POLICE.grasse },
          contentStyle: { backgroundColor: c.fond },
          headerBackTitle: 'Retour',
          headerRight: () => <BoutonTheme />,
        }}
      >
        <Stack.Screen name="index" options={{ headerTitle: () => <TitreAccueil /> }} />
        <Stack.Screen name="enseignant/index" options={{ title: 'Enseignant' }} />
        <Stack.Screen name="enseignant/[ev]/index" options={{ title: 'La classe' }} />
        <Stack.Screen name="enseignant/[ev]/saisie" options={{ title: 'Corriger une copie' }} />
        <Stack.Screen name="enseignant/[ev]/[numero]" options={{ title: 'Copie' }} />
        <Stack.Screen name="eleve/index" options={{ title: 'Élève' }} />
        <Stack.Screen name="eleve/scanner" options={{ title: 'Recevoir mes résultats' }} />
      </Stack>
    </>
  );
}
