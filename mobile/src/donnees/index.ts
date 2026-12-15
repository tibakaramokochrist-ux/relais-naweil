// Les évaluations livrées avec l'application.
// Le téléphone de l'élève doit connaître l'évaluation pour recalculer son diagnostic
// à partir du paquet QR : on les embarque toutes dans l'application.
import type { Evaluation } from '../coeur/evaluation.ts';
import fractions6e01 from './fractions-6e-01.json';

export const EVALUATIONS: Record<string, Evaluation> = {
  [fractions6e01.id]: fractions6e01 as unknown as Evaluation,
};

export const LISTE_EVALUATIONS = Object.values(EVALUATIONS);
