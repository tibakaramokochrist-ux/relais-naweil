// Tout ce que l'application garde, sur le téléphone seulement (rien ne part sur Internet) :
// le profil, les données de l'élève (comme Dabord) et celles du professeur.
import AsyncStorage from '@react-native-async-storage/async-storage';
import { createContext, useCallback, useContext, useEffect, useRef, useState, type ReactNode } from 'react';

import type { Avis, Modifs } from './coeur/classe.ts';
import type { Cours, Interet } from './coeur/dabord.ts';
import type { Donnees } from './coeur/paquetPc.ts';

export type Profil = '' | 'eleve' | 'professeur' | 'admin';

export interface Etat {
  profil: Profil;
  /** Empreinte du code du professeur et de l'administrateur ("" : pas encore choisi). */
  code: string;
  eleve: Donnees & { cours: Cours[]; interets: Interet[] };
  prof: {
    /** Copies corrigées sur ce téléphone, par sujet. */
    copies: Record<string, { numero: string; reponses: string; a_verifier: number[] }[]>;
    /** Choix du professeur sur les causes, par classe. */
    avis: Record<string, Avis>;
    /** Questions modifiées par le professeur (devoirs, interrogation, contrôle suivant). */
    modifs: Modifs;
    /** Élèves dont le QR a été montré, par classe. */
    montres: Record<string, string[]>;
  };
}

const VIDE: Etat = {
  profil: '',
  code: '',
  eleve: { taches: [], bilans: [], eleve: '', cours: [], interets: [] },
  prof: { copies: {}, avis: {}, modifs: {}, montres: {} },
};

const CLE = 'relais.dabord.v1';

/** Empreinte simple d'un code (le code lui-même n'est jamais gardé). */
export function empreinte(code: string): string {
  let h = 2166136261;
  for (const ch of `relais:${code}`) {
    h ^= ch.charCodeAt(0);
    h = Math.imul(h, 16777619) >>> 0;
  }
  return h.toString(16);
}

type Ctx = { etat: Etat; pret: boolean; maj: (f: (e: Etat) => Etat) => void };
const Contexte = createContext<Ctx | null>(null);

export function FournisseurEtat({ children }: { children: ReactNode }) {
  const [etat, setEtat] = useState<Etat>(VIDE);
  const [pret, setPret] = useState(false);
  const dernier = useRef(etat);
  useEffect(() => {
    AsyncStorage.getItem(CLE).then((brut) => {
      try {
        const lu = brut ? (JSON.parse(brut) as Partial<Etat>) : {};
        const e = { ...VIDE, ...lu, eleve: { ...VIDE.eleve, ...lu.eleve }, prof: { ...VIDE.prof, ...lu.prof } };
        dernier.current = e;
        setEtat(e);
      } finally {
        setPret(true);
      }
    });
  }, []);
  const maj = useCallback((f: (e: Etat) => Etat) => {
    const e = f(dernier.current);
    dernier.current = e;
    setEtat(e);
    AsyncStorage.setItem(CLE, JSON.stringify(e));
  }, []);
  return <Contexte.Provider value={{ etat, pret, maj }}>{children}</Contexte.Provider>;
}

export function useEtat(): Ctx {
  const c = useContext(Contexte);
  if (!c) throw new Error('useEtat doit être utilisé dans FournisseurEtat');
  return c;
}
