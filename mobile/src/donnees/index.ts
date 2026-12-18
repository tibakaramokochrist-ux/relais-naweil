// Ce que l'application embarque : les sujets, leurs rattrapages, les classes de démonstration
// (élèves inventés) et les résultats de la console de crise mesurés sur le PC.
import type { Evaluation } from '../coeur/evaluation.ts';
import type { Ressources } from '../coeur/paquetPc.ts';
import analyseTle01 from './analyse-tle-01.json';
import classesDemo from './classes-demo.json';
import crise from './crise.json';
import fractions6e01 from './fractions-6e-01.json';
import ressFractions from './ressources-fractions.json';
import ressTerminale from './ressources-terminale-analyse.json';

export const EVALUATIONS: Record<string, Evaluation> = {
  [fractions6e01.id]: fractions6e01 as unknown as Evaluation,
  [analyseTle01.id]: analyseTle01 as unknown as Evaluation,
};

export const LISTE_EVALUATIONS = Object.values(EVALUATIONS);

/** Les rattrapages qui vont avec chaque sujet. */
export const RESSOURCES: Record<string, Ressources> = {
  [fractions6e01.id]: ressFractions as unknown as Ressources,
  [analyseTle01.id]: ressTerminale as unknown as Ressources,
};

export interface ClasseDemo {
  classe: string;
  evaluation: string;
  date: string;
  demo: boolean;
  eleves: { numero: string; reponses: string; a_verifier: number[] }[];
}

export const CLASSES_DEMO = classesDemo as unknown as ClasseDemo[];

export interface ScenarioCrise {
  tient: boolean;
  mesures: Record<string, unknown>;
  explication: string;
  duree_s: number;
}

export const CRISE = crise as unknown as Record<string, ScenarioCrise>;
