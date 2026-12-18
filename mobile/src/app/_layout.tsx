import { useFonts } from 'expo-font';
import { Stack } from 'expo-router';
import { StatusBar } from 'expo-status-bar';
import { SafeAreaProvider } from 'react-native-safe-area-context';

import { FournisseurEtat, useEtat } from '../etat.tsx';
import { FournisseurTheme, useTheme } from '../ui.tsx';

export default function Disposition() {
  const [pret] = useFonts({
    Relais: require('../../assets/polices/AtkinsonHyperlegible-Regular.ttf'),
    'Relais-Gras': require('../../assets/polices/AtkinsonHyperlegible-Bold.ttf'),
  });
  if (!pret) return null;
  return (
    <SafeAreaProvider>
      <FournisseurTheme>
        <FournisseurEtat>
          <Pile />
        </FournisseurEtat>
      </FournisseurTheme>
    </SafeAreaProvider>
  );
}

function Pile() {
  const { c, mode } = useTheme();
  const { pret } = useEtat();
  if (!pret) return null;
  return (
    <>
      <StatusBar style={mode === 'sombre' ? 'light' : 'dark'} />
      <Stack screenOptions={{ headerShown: false, contentStyle: { backgroundColor: c.fond }, animation: 'fade' }} />
    </>
  );
}
