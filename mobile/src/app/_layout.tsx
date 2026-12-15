import { Stack } from 'expo-router';
import { StatusBar } from 'expo-status-bar';

import { FournisseurTheme, useTheme } from '../theme.tsx';

function Navigation() {
  const { couleurs: C, mode } = useTheme();
  return (
    <>
      <StatusBar style={mode === 'sombre' ? 'light' : 'dark'} />
      <Stack
        screenOptions={{
          headerStyle: { backgroundColor: C.fond },
          headerTintColor: C.action,
          headerTitleStyle: { color: C.texte, fontWeight: '700' },
          headerShadowVisible: false,
          contentStyle: { backgroundColor: C.fond },
          headerBackTitle: 'Retour',
        }}
      >
        <Stack.Screen name="index" options={{ title: 'Relais' }} />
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

export default function Disposition() {
  return (
    <FournisseurTheme>
      <Navigation />
    </FournisseurTheme>
  );
}
