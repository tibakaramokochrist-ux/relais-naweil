// Diagnostic d'un élève : ce qu'il maîtrise, et la vraie cause de ses erreurs.
//
// Copie fidèle de correcteur/diagnostic.py (branche main) : le téléphone et le PC
// donnent la même cause, la même certitude et le même état de chaque notion.
// Vérifié sur le jeu d'essai commun correcteur/essais/diagnostic-corpus.json
// (tests/diagnostic-corpus.test.ts).
//
// Méthode : comparaison d'hypothèses (raisonnement bayésien sur le graphe des notions).
// - H0 « aucune » : pas de lacune ;
// - Hk : la lacune d'origine est la notion k (k et tout ce qui en dépend sont fragiles).
// Notion solide : réponse juste 90 % du temps ; fragile : 25 % (il devine parmi 4 choix).
// Limite connue : une seule lacune d'origine est supposée.

import type { Evaluation, Option } from './evaluation.ts';

export const JUSTE_SI_SOLIDE = 0.9;
export const JUSTE_SI_FRAGILE = 0.25;
export const P_SANS_LACUNE = 0.3;
export const VIDE_POIDS = 0.6;
export const SEUIL_CAUSE = 0.5;
export const SEUIL_ACQUISE = 0.7;
export const SEUIL_NON_ACQUISE = 0.3;

export type Etat = 'acquise' | 'incertaine' | 'non acquise';

export interface Maitrise {
  id: string;
  nom: string;
  classe: string;
  /** Arrondie à 2 chiffres, comme le PC. */
  probabilite: number;
  etat: Etat;
  questions: { n: number; juste: boolean }[];
}

export interface Cause {
  notion: string;
  nom: string;
  classe: string;
  certitude: number;
  /** Faux sous SEUIL_CAUSE : « piste à vérifier ». */
  certaine: boolean;
  explique: string[];
  fois_plus_probable_que_sans_lacune: number;
}

export interface Diagnostic {
  maitrise: Maitrise[];
  cause: Cause | null;
  /** Probabilité de chaque hypothèse, non arrondie (« aucune » puis chaque notion). */
  posterieurs: Record<string, number>;
  hypotheses: { hypothese: string; probabilite: number }[];
  /** Idée fausse -> numéros des questions où l'élève a choisi ce piège. */
  erreurs: Record<string, number[]>;
  peut_etre_par_chance: { question: number; notion: string }[];
  a_travailler: string[];
}

/** round(x, 2) de Python : arrondi au plus proche, égalité exacte vers le chiffre pair. */
export function arrondi2(x: number): number {
  const y = x * 100;
  const bas = Math.floor(y);
  if (y - bas === 0.5) return (bas % 2 === 0 ? bas : bas + 1) / 100;
  return Number(x.toFixed(2));
}

function arrondi1(x: number): number {
  const y = x * 10;
  const bas = Math.floor(y);
  if (y - bas === 0.5) return (bas % 2 === 0 ? bas : bas + 1) / 10;
  return Number(x.toFixed(1));
}

/** k et toutes les notions qui en dépendent, directement ou non. */
function dependants(ev: Evaluation, k: string): Set<string> {
  const res = new Set([k]);
  let change = true;
  while (change) {
    change = false;
    for (const [n, info] of Object.entries(ev.notions)) {
      if (!res.has(n) && info.prerequis.some((p) => res.has(p))) {
        res.add(n);
        change = true;
      }
    }
  }
  return res;
}

function logVraisemblance(ev: Evaluation, reponses: (Option | null)[], fragiles: Set<string>): number {
  let total = 0;
  ev.questions.forEach((q, i) => {
    if (i >= reponses.length) return; // zip() de Python : s'arrête à la plus courte
    const rep = reponses[i];
    const pJuste = fragiles.has(q.notion) ? JUSTE_SI_FRAGILE : JUSTE_SI_SOLIDE;
    if (rep === q.bonne) total += Math.log(pJuste);
    else total += (rep === null ? VIDE_POIDS : 1) * Math.log(1 - pJuste);
  });
  return total;
}

/**
 * reponses : la lettre choisie pour chaque question (null = vide).
 * aPriori : probabilités de départ de chaque hypothèse (historique), facultatif.
 */
export function diagnostiquer(ev: Evaluation, reponses: (Option | null)[], aPriori?: Record<string, number>): Diagnostic {
  const ids = Object.keys(ev.notions);
  const hypotheses = new Map<string, Set<string>>([['aucune', new Set()]]);
  for (const k of ids) hypotheses.set(k, dependants(ev, k));
  const nb = ids.length;

  const logPost = new Map<string, number>();
  for (const [h, fragiles] of hypotheses) {
    const prior = aPriori?.[h] ?? (h === 'aucune' ? P_SANS_LACUNE : (1 - P_SANS_LACUNE) / nb);
    logPost.set(h, Math.log(prior) + logVraisemblance(ev, reponses, fragiles));
  }
  const m = Math.max(...logPost.values());
  const poids = new Map([...logPost].map(([h, v]) => [h, Math.exp(v - m)]));
  let s = 0;
  for (const w of poids.values()) s += w;
  const post: Record<string, number> = {};
  for (const [h, w] of poids) post[h] = w / s;

  const reponsesSur = ev.questions.slice(0, reponses.length).map((q, i) => ({ q, r: reponses[i] }));

  const maitrise: Maitrise[] = ids.map((n) => {
    let pAcquise = 0;
    for (const [h, w] of Object.entries(post)) if (!hypotheses.get(h)!.has(n)) pAcquise += w;
    const etat: Etat = pAcquise >= SEUIL_ACQUISE ? 'acquise' : pAcquise <= SEUIL_NON_ACQUISE ? 'non acquise' : 'incertaine';
    const info = ev.notions[n];
    return {
      id: n,
      nom: info.nom,
      classe: info.classe,
      probabilite: arrondi2(pAcquise),
      etat,
      questions: reponsesSur.filter(({ q }) => q.notion === n).map(({ q, r }) => ({ n: q.n, juste: r === q.bonne })),
    };
  });
  const parId = Object.fromEntries(maitrise.map((x) => [x.id, x]));

  // max() de Python : la première hypothèse en cas d'égalité.
  let meilleure = 'aucune';
  for (const h of Object.keys(post)) if (post[h] > post[meilleure]) meilleure = h;

  let cause: Cause | null = null;
  if (meilleure !== 'aucune') {
    const fragiles = hypotheses.get(meilleure)!;
    const info = ev.notions[meilleure];
    cause = {
      notion: meilleure,
      nom: info.nom,
      classe: info.classe,
      certitude: arrondi2(post[meilleure]),
      certaine: post[meilleure] >= SEUIL_CAUSE,
      explique: [...fragiles].filter((x) => x !== meilleure).sort().map((x) => ev.notions[x].nom),
      fois_plus_probable_que_sans_lacune: arrondi1(post[meilleure] / Math.max(post.aucune, 1e-12)),
    };
  }

  const erreurs: Record<string, number[]> = {};
  for (const { q, r } of reponsesSur) {
    const piege = r !== null && r !== q.bonne ? q.pieges[r] : undefined;
    if (piege) (erreurs[piege] ??= []).push(q.n);
  }

  const chance = reponsesSur
    .filter(({ q, r }) => r === q.bonne && parId[q.notion].etat === 'non acquise')
    .map(({ q }) => ({ question: q.n, notion: ev.notions[q.notion].nom }));

  const profondeur = (n: string): number => {
    const pre = ev.notions[n].prerequis;
    return pre.length === 0 ? 0 : 1 + Math.max(...pre.map(profondeur));
  };
  const comparer = (a: string, b: string) => profondeur(a) - profondeur(b) || (a < b ? -1 : a > b ? 1 : 0);
  const aTravailler = ids.filter((n) => parId[n].etat !== 'acquise').sort(comparer);

  const hyp = Object.entries(post)
    .map(([h, p], i) => ({ h, p, i }))
    .sort((a, b) => b.p - a.p || a.i - b.i)
    .slice(0, 3)
    .map(({ h, p }) => ({ hypothese: h === 'aucune' ? h : ev.notions[h].nom, probabilite: arrondi2(p) }));

  return { maitrise, cause, posterieurs: post, hypotheses: hyp, erreurs, peut_etre_par_chance: chance, a_travailler: aTravailler };
}

/** Lit les réponses au format du corpus et des paquets : une lettre par question, « - » = vide. */
export function lireReponses(texte: string): (Option | null)[] {
  return [...texte].map((c) => (c === 'A' || c === 'B' || c === 'C' || c === 'D' ? c : null));
}
