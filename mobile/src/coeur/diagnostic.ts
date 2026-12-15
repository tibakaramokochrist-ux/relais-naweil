// Diagnostic d'un élève : quelles notions sont acquises, et quelle est la cause
// la plus probable d'un échec (on remonte le graphe des prérequis).
//
// Première version, volontairement simple et explicable :
// - maîtrise d'une notion = part de questions justes sur cette notion ;
// - une notion ratée dont un prérequis est aussi raté : la cause est le prérequis
//   le plus en amont qui est raté ;
// - la certitude dépend du nombre de questions qui appuient la conclusion.
// Ce n'est pas un modèle statistique : à présenter comme une piste, pas une vérité.

import type { Copie, Evaluation } from './evaluation.ts';

export type Etat = 'acquise' | 'fragile' | 'non acquise' | 'non evaluee';

export interface EtatNotion {
  id: string;
  nom: string;
  classe: string;
  justes: number;
  total: number;
  etat: Etat;
}

export interface Cause {
  /** Notion ratée telle qu'elle apparaît dans la copie. */
  symptome: string;
  /** Notion en amont, la plus ancienne, qui explique l'échec. */
  cause: string;
  chemin: string[];
  certitude: 'faible' | 'moyenne' | 'forte';
}

export interface Diagnostic {
  notions: EtatNotion[];
  causes: Cause[];
  /** Erreurs de raisonnement repérées, de la plus fréquente à la moins fréquente. */
  erreurs: { id: string; texte: string; fois: number }[];
}

function etatDe(justes: number, total: number): Etat {
  if (total === 0) return 'non evaluee';
  const r = justes / total;
  if (r >= 0.75) return 'acquise';
  if (r >= 0.5) return 'fragile';
  return 'non acquise';
}

export function diagnostiquer(ev: Evaluation, copie: Copie): Diagnostic {
  const compte: Record<string, { justes: number; total: number }> = {};
  for (const id of Object.keys(ev.notions)) compte[id] = { justes: 0, total: 0 };
  for (const d of copie.details) {
    const c = compte[d.notion];
    if (!c) continue;
    c.total++;
    if (d.juste) c.justes++;
  }

  const notions: EtatNotion[] = Object.entries(ev.notions).map(([id, n]) => ({
    id,
    nom: n.nom,
    classe: n.classe,
    ...compte[id],
    etat: etatDe(compte[id].justes, compte[id].total),
  }));
  const parId = Object.fromEntries(notions.map((n) => [n.id, n]));
  const ratee = (id: string) => parId[id]?.etat === 'non acquise';

  // Pour chaque notion ratée : chemin vers le prérequis raté le plus en amont.
  const remonter = (id: string, vus: Set<string>): string[] => {
    let meilleur: string[] = [id];
    for (const p of ev.notions[id]?.prerequis ?? []) {
      if (vus.has(p) || !ratee(p)) continue;
      const suite = remonter(p, new Set(vus).add(p));
      if (suite.length + 1 > meilleur.length) meilleur = [id, ...suite];
    }
    return meilleur;
  };

  const causes: Cause[] = [];
  for (const n of notions) {
    if (n.etat !== 'non acquise') continue;
    const chemin = remonter(n.id, new Set([n.id]));
    const cause = chemin[chemin.length - 1];
    // Une cause racine ne se cite qu'une fois, depuis le symptôme le plus en aval.
    if (causes.some((c) => c.chemin.includes(n.id))) continue;
    const appuis = chemin.reduce((s, id) => s + (parId[id]?.total ?? 0), 0);
    const certitude = chemin.length === 1 ? 'faible' : appuis >= 5 ? 'forte' : 'moyenne';
    causes.push({ symptome: n.id, cause, chemin, certitude });
  }
  // Garder seulement les chaînes maximales (un symptôme en amont d'un autre est déjà couvert).
  const finales = causes.filter((c) => !causes.some((o) => o !== c && o.chemin.length > c.chemin.length && o.chemin.includes(c.symptome)));

  const erreurs = Object.entries(copie.erreurs)
    .map(([id, fois]) => ({ id, texte: ev.erreurs[id] ?? id, fois }))
    .sort((a, b) => b.fois - a.fois);

  return { notions, causes: finales, erreurs };
}
