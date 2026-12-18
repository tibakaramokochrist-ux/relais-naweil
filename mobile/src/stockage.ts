// Le thème choisi (sombre ou clair), gardé sur le téléphone. Le reste des données est dans etat.tsx.
import AsyncStorage from '@react-native-async-storage/async-storage';

export type ChoixTheme = 'auto' | 'clair' | 'sombre';
const CLE_THEME = 'relais.theme';

export async function themeChoisi(): Promise<ChoixTheme> {
  const t = await AsyncStorage.getItem(CLE_THEME);
  return t === 'clair' || t === 'sombre' || t === 'auto' ? t : 'sombre';
}

export const choisirTheme = (t: ChoixTheme) => AsyncStorage.setItem(CLE_THEME, t);
