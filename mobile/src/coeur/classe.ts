// La page « Classe » du professeur, sur le téléphone : ce que calcule Dabord-Relais (Classe.cs)
// et ce que fabriquent devoirs.py et prochain_controle.py, avec la banque du sujet (banque.py) :
// les questions validées du sujet, réponses mélangées ; la bonne lettre et les pièges suivent.

import { diagnostiquer, type Diagnostic } from './diagnostic.ts';
import { corriger, OPTIONS, type Evaluation, type Option, type Question } from './evaluation.ts';

export interface CauseEleve {
  notion: string;
  nom: string;
  classe: string;
  certitude: number;
  certaine: boolean;
  par: 'ia' | 'professeur';
}

export interface EleveClasse {
  numero: string;
  note: number;
  sur: number;
  aVerifier: number[];
  reponses: (Option | null)[];
  diag: Diagnostic;
  /** La cause retenue : celle du professeur s'il l'a changée, sinon celle de l'IA. */
  cause: CauseEleve | null;
  causeIa: CauseEleve | null;
  remarque: string;
}

/** Choix du professeur pour un élève : une notion, ou « aucune » pour annuler la cause. */
export type Avis = Record<string, { notion: string; remarque: string }>;

export interface SourceClasse {
  id: string;
  classe: string;
  evaluation: string;
  date: string;
  demo: boolean;
  eleves: { numero: string; reponses: (Option | null)[]; a_verifier: number[] }[];
}

export interface BilanClasse {
  id: string;
  classe: string;
  ev: Evaluation;
  date: string;
  demo: boolean;
  eleves: EleveClasse[];
  moyenne: number;
  sous10: number;
  aVerifier: number;
  /** Notions qui sont la vraie cause, de la plus fréquente à la moins fréquente. */
  causes: { notion: string; nom: string; classe: string; n: number }[];
  notions: { id: string; nom: string; classe: string; fragiles: number; cause: number }[];
  erreurs: { code: string; texte: string; eleves: number; fois: number }[];
}

export function lireReponses(texte: string): (Option | null)[] {
  return [...texte].map((c) => (OPTIONS.includes(c as Option) ? (c as Option) : null));
}

export function bilanClasse(src: SourceClasse, ev: Evaluation, avis: Avis = {}): BilanClasse {
  const eleves: EleveClasse[] = src.eleves.map((e) => {
    const copie = corriger(ev, e.numero, e.reponses, e.a_verifier);
    const diag = diagnostiquer(ev, e.reponses);
    const ia: CauseEleve | null = diag.cause
      ? { notion: diag.cause.notion, nom: diag.cause.nom, classe: diag.cause.classe, certitude: diag.cause.certitude, certaine: diag.cause.certaine, par: 'ia' }
      : null;
    const a = avis[e.numero];
    let cause = ia;
    if (a) {
      const n = ev.notions[a.notion];
      cause = n ? { notion: a.notion, nom: n.nom, classe: n.classe, certitude: 1, certaine: true, par: 'professeur' } : null;
    }
    return { numero: e.numero, note: copie.note, sur: copie.sur, aVerifier: e.a_verifier, reponses: e.reponses, diag, cause, causeIa: ia, remarque: a?.remarque ?? '' };
  });
  const n = Math.max(1, eleves.length);
  const compte: Record<string, number> = {};
  for (const e of eleves) if (e.cause) compte[e.cause.notion] = (compte[e.cause.notion] ?? 0) + 1;
  const causes = Object.entries(compte)
    .map(([notion, k]) => ({ notion, nom: ev.notions[notion].nom, classe: ev.notions[notion].classe, n: k }))
    .sort((a, b) => b.n - a.n || a.nom.localeCompare(b.nom, 'fr')); // comme Dabord : à égalité, par ordre alphabétique
  const notions = Object.entries(ev.notions).map(([id, x]) => ({
    id,
    nom: x.nom,
    classe: x.classe,
    fragiles: eleves.filter((e) => e.diag.maitrise.find((m) => m.id === id)?.etat !== 'acquise').length,
    cause: compte[id] ?? 0,
  }));
  const erreurs = Object.entries(ev.erreurs)
    .map(([code, texte]) => ({
      code,
      texte,
      eleves: eleves.filter((e) => (e.diag.erreurs[code] ?? []).length > 0).length,
      fois: eleves.reduce((s, e) => s + (e.diag.erreurs[code] ?? []).length, 0),
    }))
    .filter((x) => x.fois > 0)
    .sort((a, b) => b.eleves - a.eleves || b.fois - a.fois);
  return {
    id: src.id,
    classe: src.classe,
    ev,
    date: src.date,
    demo: src.demo,
    eleves,
    moyenne: eleves.reduce((s, e) => s + (e.note * 20) / e.sur, 0) / n,
    sous10: eleves.filter((e) => (e.note * 20) / e.sur < 10).length,
    aVerifier: eleves.filter((e) => e.aVerifier.length > 0).length,
    causes,
    notions,
    erreurs,
  };
}

// ---------------------------------------------------------------- banque du sujet

/** Tirage pseudo-aléatoire à graine fixe : le même élève reçoit toujours le même devoir. */
export function hasard(graine: number) {
  let a = graine >>> 0;
  return () => {
    a = (a + 0x6d2b79f5) >>> 0;
    let t = a;
    t = Math.imul(t ^ (t >>> 15), t | 1);
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

const LETTRES: Option[] = ['A', 'B', 'C', 'D'];

/** Une question telle qu'on la montre : le texte, les réponses, la bonne, et les pièges qui suivent. */
export interface QuestionFaite {
  cle: string;
  /** Numéro de la question du sujet d'où elle vient. */
  source: number;
  notion: string;
  texte: string;
  options: string[];
  bonne: number;
  pieges: Record<number, string>;
  par: 'ia' | 'professeur';
}

function melanger<T>(l: T[], r: () => number): T[] {
  const x = [...l];
  for (let i = x.length - 1; i > 0; i--) {
    const j = Math.floor(r() * (i + 1));
    [x[i], x[j]] = [x[j], x[i]];
  }
  return x;
}

/** La même question, réponses mélangées (et réduites à `nb` réponses si demandé). */
export function variante(q: Question, r: () => number, cle: string, nb = 4): QuestionFaite {
  const bonne = LETTRES.indexOf(q.bonne);
  const autres = melanger(q.options.map((_, i) => i).filter((i) => i !== bonne), r);
  // Les pièges d'abord : ce sont eux qui montrent l'idée fausse.
  autres.sort((a, b) => Number(!!q.pieges[LETTRES[b]]) - Number(!!q.pieges[LETTRES[a]]));
  const gardees = melanger([bonne, ...autres.slice(0, nb - 1)], r);
  const pieges: Record<number, string> = {};
  gardees.forEach((i, k) => {
    const p = q.pieges[LETTRES[i]];
    if (p) pieges[k] = p;
  });
  return { cle, source: q.n, notion: q.notion, texte: q.texte, options: gardees.map((i) => q.options[i]), bonne: gardees.indexOf(bonne), pieges, par: 'ia' };
}

function parNotion(ev: Evaluation) {
  const b: Record<string, Question[]> = {};
  for (const q of ev.questions) (b[q.notion] ??= []).push(q);
  return b;
}

function tirer(ev: Evaluation, notions: string[], nb: number, r: () => number, prefixe: string, options = 4): QuestionFaite[] {
  const banque = parNotion(ev);
  const pris = new Set<number>();
  const l: QuestionFaite[] = [];
  const ordre = [...notions.filter((n) => banque[n]), ...Object.keys(banque).filter((n) => !notions.includes(n))];
  for (let tour = 0; l.length < nb && tour < 4; tour++)
    for (const n of ordre) {
      if (l.length >= nb) break;
      const libres = banque[n].filter((q) => !pris.has(q.n) || tour > 1);
      if (!libres.length) continue;
      const q = libres[Math.floor(r() * libres.length)];
      pris.add(q.n);
      l.push(variante(q, r, `${prefixe}${l.length + 1}`, options));
    }
  return l;
}

export interface Devoir {
  numero: string;
  notions: string[];
  vraiFaux: { cle: string; source: number; affirmation: string; vrai: boolean; bonne: string; piege: string; par: 'ia' | 'professeur' }[];
  qcm: QuestionFaite[];
  relier: { gauche: string[]; droite: string[]; solution: number[]; enTrop: string };
  rattrapage: { titre: string; exercice: string; methode: string };
}

const sansFin = (t: string) => t.replace(/\s*[:?]\s*$/, '');
/** « Quelle est la plus grande fraction ? » n'a de sens qu'avec ses choix. */
const aChoisir = (t: string) => /^(quel|quelle|quels|quelles|lequel|laquelle)\b/i.test(t.trim());

/** Le devoir d'entraînement d'un élève, d'après ses propres erreurs (comme devoirs.py). */
export function devoir(b: BilanClasse, e: EleveClasse, ress: { notions: Record<string, { titre: string; explication: string; exercice: string }> }, erreurs: Record<string, string>): Devoir {
  const r = hasard(Number(e.numero) * 7919 + 17);
  const notions = [...new Set([...(e.cause ? [e.cause.notion] : []), ...e.diag.a_travailler])];
  const vf = tirer(b.ev, notions, 4, r, `vf-${e.numero}-`).map((q) => {
    const piegeIndex = Object.keys(q.pieges).map(Number)[0];
    const vrai = piegeIndex === undefined || r() < 0.5;
    const proposee = vrai ? q.options[q.bonne] : q.options[piegeIndex];
    const enonce = aChoisir(q.texte) ? `Parmi ${[...q.options].sort().join(' ; ')} : ${sansFin(q.texte).replace(/^./, (x) => x.toLowerCase())}` : sansFin(q.texte);
    return {
      cle: q.cle,
      source: q.source,
      affirmation: `${enonce} → ${proposee}`,
      vrai,
      bonne: q.options[q.bonne],
      piege: vrai ? '' : erreurs[q.pieges[piegeIndex]] ?? '',
      par: 'ia' as const,
    };
  });
  const qcm = tirer(b.ev, notions, 4, r, `qcm-${e.numero}-`, 3);
  const aRelier = tirer(b.ev, notions, 4, r, `rel-${e.numero}-`).filter((q) => sansFin(q.texte).length <= 60 && !aChoisir(q.texte));
  const gauche = aRelier.map((q) => sansFin(q.texte));
  const bonnes = aRelier.map((q) => q.options[q.bonne]);
  const piege = aRelier.map((q) => q.options[Number(Object.keys(q.pieges)[0] ?? (q.bonne === 0 ? 1 : 0))]).find((x) => x && !bonnes.includes(x)) ?? '';
  const droite = melanger(piege ? [...bonnes, piege] : bonnes, r);
  const n = e.cause?.notion ?? notions[0] ?? Object.keys(b.ev.notions)[0];
  const x = ress.notions[n];
  return {
    numero: e.numero,
    notions,
    vraiFaux: vf,
    qcm,
    relier: { gauche, droite, solution: bonnes.map((v) => droite.indexOf(v)), enTrop: piege },
    rattrapage: { titre: x?.titre ?? b.ev.notions[n]?.nom ?? '', exercice: x?.exercice ?? '', methode: x?.explication ?? '' },
  };
}

/** Interrogation de 10 minutes pour la classe, sur ses vraies causes (sujets A et B). */
export function interrogation(b: BilanClasse, sujet: 'A' | 'B'): QuestionFaite[] {
  const r = hasard(sujet === 'A' ? 101 : 202);
  const notions = [...b.causes.map((c) => c.notion), ...b.notions.filter((n) => n.fragiles > 0).sort((x, y) => y.fragiles - x.fragiles).map((n) => n.id)];
  return tirer(b.ev, [...new Set(notions)], 5, r, `int-${sujet}-`, 3);
}

/** Le contrôle suivant : les questions sont réparties selon les lacunes de la classe (prochain_controle.py). */
export function controleSuivant(b: BilanClasse, nb = 20) {
  const r = hasard(2026);
  const banque = parNotion(b.ev);
  const poids: Record<string, number> = {};
  for (const n of b.notions) poids[n.id] = banque[n.id] ? 2 * n.cause + n.fragiles : 0;
  let retenues = b.notions.filter((n) => poids[n.id] > 0).map((n) => n.id);
  if (!retenues.length) retenues = Object.keys(banque);
  const rep: Record<string, number> = Object.fromEntries(retenues.map((n) => [n, 1]));
  const reste = nb - retenues.length;
  const total = retenues.reduce((s, n) => s + Math.max(poids[n], 1), 0);
  const parts = Object.fromEntries(retenues.map((n) => [n, (reste * Math.max(poids[n], 1)) / total]));
  for (const n of retenues) rep[n] += Math.floor(parts[n]);
  let manque = nb - Object.values(rep).reduce((s, x) => s + x, 0);
  for (const n of [...retenues].sort((a, c) => (parts[c] % 1) - (parts[a] % 1))) {
    if (manque <= 0) break;
    rep[n]++;
    manque--;
  }
  const questions: QuestionFaite[] = [];
  for (const n of retenues) {
    const qs = banque[n];
    for (let k = 0; k < rep[n]; k++) questions.push(variante(qs[k % qs.length], r, `cs-${questions.length + 1}`));
  }
  const pourquoi = retenues
    .map((n) => ({ notion: b.ev.notions[n].nom, questions: rep[n], cause: b.notions.find((x) => x.id === n)?.cause ?? 0, fragiles: b.notions.find((x) => x.id === n)?.fragiles ?? 0 }))
    .sort((x, y) => y.questions - x.questions);
  return { questions, pourquoi };
}

/** Une question modifiée par le professeur remplace celle de l'IA (la proposition de l'IA reste à côté). */
export type Modifs = Record<string, Partial<QuestionFaite>>;
export function appliquer(q: QuestionFaite, m: Modifs): QuestionFaite {
  const x = m[q.cle];
  return x ? { ...q, ...x, par: 'professeur', pieges: x.options ? {} : q.pieges } : q;
}
