import { Stack } from 'expo-router';
import { StatusBar } from 'expo-status-bar';

import { C } from '../ui.tsx';

export default function Disposition() {
  return (
    <>
      <StatusBar style="dark" />
      <Stack
        screenOptions={{
          headerStyle: { backgroundColor: C.fond },
          headerTintColor: C.accent,
          headerTitleStyle: { color: C.texte },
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
