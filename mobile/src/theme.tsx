// Identité « Relais » : deux palettes, un choix manuel, et le suivi du téléphone.
// Les couleurs sont dans un seul endroit : les écrans ne codent jamais une couleur en dur.
import AsyncStorage from '@react-native-async-storage/async-storage';
import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { useColorScheme } from 'react-native';

import {
  choixValide,
  resoudreMode,
  type ChoixApparence,
  type Mode,
} from './coeur/theme.ts';

export interface Palette {
  fond: string;
  carte: string;
  carteHaute: string;
  texte: string;
  doux: string;
  bord: string;
  /** Couleur des actions principales (boutons). */
  action: string;
  /** Texte posé sur une action. */
  surAction: string;
  actionClaire: string;
  /** Couleur de mise en avant (soleil, repères). */
  vif: string;
  surVif: string;
  vifClaire: string;
  alerte: string;
  alerteClaire: string;
  moyen: string;
  moyenClaire: string;
  vert: string;
  vertClaire: string;
  ombre: string;
}

export const PALETTE_CLAIR: Palette = {
  fond: '#F7F1E3',
  carte: '#FFFFFF',
  carteHaute: '#FBF7EE',
  texte: '#172033',
  doux: '#5A6172',
  bord: '#E6DECC',
  action: '#16224A',
  surAction: '#FDF8EC',
  actionClaire: '#E7E3F2',
  vif: '#F2A93B',
  surVif: '#172033',
  vifClaire: '#FCEBCB',
  alerte: '#B3261E',
  alerteClaire: '#FBE4E2',
  moyen: '#8A5200',
  moyenClaire: '#FCEFD9',
  vert: '#196A4E',
  vertClaire: '#DBF0E7',
  ombre: 'rgba(23, 32, 51, 0.10)',
};

export const PALETTE_SOMBRE: Palette = {
  fond: '#0C1220',
  carte: '#151E33',
  carteHaute: '#1B263F',
  texte: '#F4EFE4',
  doux: '#A9B0C0',
  bord: '#27324B',
  action: '#F2A93B',
  surAction: '#172033',
  actionClaire: '#1E2B47',
  vif: '#F2A93B',
  surVif: '#172033',
  vifClaire: '#33290F',
  alerte: '#FF7A6B',
  alerteClaire: '#3A1D1B',
  moyen: '#F2C14E',
  moyenClaire: '#33270F',
  vert: '#4CC9A0',
  vertClaire: '#12302A',
  ombre: 'rgba(0, 0, 0, 0.45)',
};

const CLE_APPARENCE = 'relais.apparence';

interface ValeurTheme {
  mode: Mode;
  choix: ChoixApparence;
  couleurs: Palette;
  changerChoix: (choix: ChoixApparence) => void;
}

const Contexte = createContext<ValeurTheme | null>(null);

export function FournisseurTheme({ children }: { children: ReactNode }) {
  const systeme = useColorScheme();
  const [choix, setChoix] = useState<ChoixApparence>('auto');

  useEffect(() => {
    AsyncStorage.getItem(CLE_APPARENCE)
      .then((v) => setChoix(choixValide(v)))
      .catch(() => setChoix('auto'));
  }, []);

  const mode = resoudreMode(choix, systeme === 'dark' ? 'sombre' : 'clair');

  const valeur = useMemo<ValeurTheme>(
    () => ({
      mode,
      choix,
      couleurs: mode === 'sombre' ? PALETTE_SOMBRE : PALETTE_CLAIR,
      changerChoix: (prochain) => {
        setChoix(prochain);
        AsyncStorage.setItem(CLE_APPARENCE, prochain).catch(() => {});
      },
    }),
    [mode, choix],
  );

  return <Contexte.Provider value={valeur}>{children}</Contexte.Provider>;
}

export function useTheme(): ValeurTheme {
  const valeur = useContext(Contexte);
  if (!valeur) throw new Error('FournisseurTheme manquant autour de l’écran.');
  return valeur;
}
