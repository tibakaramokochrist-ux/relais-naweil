// Stockage local, sur le téléphone uniquement : rien ne part sur Internet.
import AsyncStorage from '@react-native-async-storage/async-storage';

import type { Paquet } from './coeur/paquet.ts';
import type { Tache } from './coeur/programme.ts';

const CLE_COPIES = 'relais.copies.';
const CLE_RECUS = 'relais.eleve.paquets';
const CLE_TACHES = 'relais.eleve.taches';

async function lire<T>(cle: string, defaut: T): Promise<T> {
  const brut = await AsyncStorage.getItem(cle);
  if (!brut) return defaut;
  try {
    return JSON.parse(brut) as T;
  } catch {
    return defaut;
  }
}

const ecrire = (cle: string, valeur: unknown) => AsyncStorage.setItem(cle, JSON.stringify(valeur));

// --- Côté enseignant : les copies saisies, par évaluation (numéro -> paquet) ---

export function copies(evaluation: string) {
  return lire<Record<string, Paquet>>(CLE_COPIES + evaluation, {});
}

export async function enregistrerCopie(p: Paquet) {
  const toutes = await copies(p.evaluation);
  toutes[p.numero] = p;
  await ecrire(CLE_COPIES + p.evaluation, toutes);
}

export async function supprimerCopie(evaluation: string, numero: string) {
  const toutes = await copies(evaluation);
  delete toutes[numero];
  await ecrire(CLE_COPIES + evaluation, toutes);
}

// --- Côté élève : les paquets reçus par QR et les tâches du programme ---

export const paquetsRecus = () => lire<Paquet[]>(CLE_RECUS, []);
export const taches = () => lire<Tache[]>(CLE_TACHES, []);
export const enregistrerTaches = (t: Tache[]) => ecrire(CLE_TACHES, t);

/** Ajoute un paquet reçu (remplace l'ancien de la même évaluation) et ses tâches. */
export async function recevoir(p: Paquet, nouvelles: Tache[]) {
  const recus = (await paquetsRecus()).filter((x) => x.evaluation !== p.evaluation);
  await ecrire(CLE_RECUS, [...recus, p]);
  const prefixe = `${p.evaluation}-`;
  const gardees = (await taches()).filter((t) => !t.id.startsWith(prefixe));
  await enregistrerTaches([...gardees, ...nouvelles]);
}

// --- Apparence : 'auto' suit le réglage du téléphone ---

export type ChoixTheme = 'auto' | 'clair' | 'sombre';
const CLE_THEME = 'relais.theme';
export const themeChoisi = () => lire<ChoixTheme>(CLE_THEME, 'auto');
export const choisirTheme = (t: ChoixTheme) => ecrire(CLE_THEME, t);
