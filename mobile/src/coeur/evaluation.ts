// Évaluations et correction d'une copie.
// Même règles que correcteur/scanner.py (fonction corriger), réécrites en TypeScript
// pour tourner sur le téléphone, sans réseau.

export type Option = 'A' | 'B' | 'C' | 'D';
export const OPTIONS: Option[] = ['A', 'B', 'C', 'D'];

export interface Notion {
  nom: string;
  classe: string;
  prerequis: string[];
}

export interface Question {
  n: number;
  notion: string;
  texte: string;
  options: string[];
  bonne: Option;
  /** Mauvaise réponse -> identifiant de l'erreur de raisonnement qu'elle révèle. */
  pieges: Partial<Record<Option, string>>;
}

export interface Evaluation {
  id: string;
  titre: string;
  niveau: string;
  notions: Record<string, Notion>;
  erreurs: Record<string, string>;
  questions: Question[];
}

export interface DetailQuestion {
  n: number;
  notion: string;
  reponse: Option | null;
  juste: boolean;
  erreur: string | null;
  a_verifier: boolean;
}

export interface Copie {
  numero: string;
  note: number;
  sur: number;
  a_verifier: number[];
  erreurs: Record<string, number>;
  details: DetailQuestion[];
}

export function corriger(
  ev: Evaluation,
  numero: string,
  reponses: (Option | null)[],
  douteuses: number[] = [],
): Copie {
  const erreurs: Record<string, number> = {};
  let note = 0;
  const details = ev.questions.map((q, i) => {
    const rep = reponses[i] ?? null;
    const juste = rep === q.bonne;
    if (juste) note++;
    const erreur = juste || rep === null ? null : q.pieges[rep] ?? null;
    if (erreur) erreurs[erreur] = (erreurs[erreur] ?? 0) + 1;
    return { n: q.n, notion: q.notion, reponse: rep, juste, erreur, a_verifier: douteuses.includes(q.n) };
  });
  return { numero, note, sur: ev.questions.length, a_verifier: douteuses, erreurs, details };
}

/** Numéro d'élève : 3 chiffres, comme sur la feuille-réponse. */
export function numeroValide(numero: string): boolean {
  return /^\d{3}$/.test(numero);
}
