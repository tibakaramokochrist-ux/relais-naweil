// Le paquet de l'élève, au format du PC : « relais-paquet/1 ».
// - lirePaquet / importer : repris de dabord/src/Apprentissage.cs (classe Paquet) ;
// - fabriquer : repris de correcteur/paquet.py (conseils et tâches), pour qu'une copie corrigée
//   sur le téléphone donne exactement le même paquet que sur le PC.
// Le choix du professeur passe devant celui de l'IA : un paquet du PC est gardé tel quel.

import { cle as cleJour, nouvelleTache, plusJours, jour as jourDe, ecart, type Tache } from './dabord.ts';
import { diagnostiquer, type Diagnostic } from './diagnostic.ts';
import type { Evaluation, Option } from './evaluation.ts';

export const FORMAT = 'relais-paquet/1';

export interface EtatNotionPaquet {
  id: string;
  nom: string;
  classe: string;
  probabilite: number;
  etat: string;
  prerequis?: string[];
}

export interface CausePaquet {
  notion: string;
  nom: string;
  classe: string;
  certitude: number;
  certaine: boolean;
  par?: string;
  remarque?: string;
  explique: string[];
}

export interface Conseil {
  type: string;
  texte: string;
  pourquoi: string;
}

export interface TachePaquet {
  id: string;
  titre: string;
  notion: string;
  pour: string;
  minutes: number;
  explication: string;
  exercice: string;
  type: string;
}

export interface PaquetPc {
  format: string;
  eleve: string;
  classe: string;
  evaluation: { id: string; titre: string; date: string };
  note: number;
  sur: number;
  a_verifier: number[];
  notions: EtatNotionPaquet[];
  cause: CausePaquet | null;
  hypotheses?: { hypothese: string; probabilite: number }[];
  conseils: Conseil[];
  taches: TachePaquet[];
  avis_professeur?: { cause_proposee_par_ia: CausePaquet | null; remarque?: string } | null;
  langue_eleve?: { langue: string; statut: string; titre: string; plan: string } | null;
  source_contenus?: string;
}

/** Ce que l'élève garde d'un contrôle (Bilan de Dabord). */
export interface Bilan {
  evaluation: string;
  titre: string;
  date: string;
  classe: string;
  eleve: string;
  note: number;
  sur: number;
  aVerifier: number[];
  notions: EtatNotionPaquet[];
  cause: CausePaquet | null;
  causeParProfesseur: boolean;
  /** La proposition de l'IA, gardée même si le professeur l'a changée. */
  iaNom: string;
  iaCertitude: number;
  avisProfesseur: boolean;
  profRemarque: string;
  conseils: Conseil[];
  langue: { langue: string; statut: string; titre: string; plan: string } | null;
  source: string;
  recuLe: string;
}

export interface Donnees {
  taches: Tache[];
  bilans: Bilan[];
  eleve: string;
}

const estObjet = (o: unknown): o is Record<string, unknown> => typeof o === 'object' && o !== null && !Array.isArray(o);
const tab = <T>(o: unknown): T[] => (Array.isArray(o) ? (o as T[]) : []);
const txt = (o: unknown) => (o === null || o === undefined ? '' : String(o));
const nb = (o: unknown) => (typeof o === 'number' ? o : Number(o) || 0);

/** Lit un paquet. Renvoie null si ce n'est pas un paquet de correction valide (coupé, autre format…). */
export function lirePaquet(json: string): PaquetPc | null {
  try {
    const p = JSON.parse(json);
    return estObjet(p) && p.format === FORMAT && txt(p.eleve) !== '' ? (p as unknown as PaquetPc) : null;
  } catch {
    return null;
  }
}

/**
 * Range le bilan et ajoute les tâches de rattrapage. Importer deux fois le même paquet ne crée rien
 * en double. Renvoie les nouvelles données et le nombre de tâches ajoutées, ou null si le paquet est refusé.
 */
export function importer(d: Donnees, json: string, m: Date): { donnees: Donnees; ajoutees: number; bilan: Bilan } | null {
  const p = lirePaquet(json);
  if (!p) return null;
  const ev = estObjet(p.evaluation) ? p.evaluation : { id: '', titre: '', date: '' };
  const c = estObjet(p.cause) ? (p.cause as CausePaquet) : null;
  const avis = estObjet(p.avis_professeur) ? p.avis_professeur : null;
  const ia = avis ? (estObjet(avis.cause_proposee_par_ia) ? avis.cause_proposee_par_ia : null) : c;
  const b: Bilan = {
    evaluation: txt(ev.id),
    titre: txt(ev.titre),
    date: txt(ev.date),
    classe: txt(p.classe),
    eleve: txt(p.eleve),
    note: nb(p.note),
    sur: nb(p.sur),
    aVerifier: tab<number>(p.a_verifier).map(Number),
    notions: tab<EtatNotionPaquet>(p.notions).filter(estObjet),
    cause: c,
    causeParProfesseur: c?.par === 'professeur',
    iaNom: txt(ia?.nom),
    iaCertitude: nb(ia?.certitude),
    avisProfesseur: avis !== null,
    profRemarque: avis ? txt(avis.remarque) : '',
    conseils: tab<Conseil>(p.conseils).filter(estObjet).map((k) => ({ type: txt(k.type), texte: txt(k.texte), pourquoi: txt(k.pourquoi) })),
    langue: estObjet(p.langue_eleve) ? { langue: txt(p.langue_eleve.langue), statut: txt(p.langue_eleve.statut), titre: txt(p.langue_eleve.titre), plan: txt(p.langue_eleve.plan) } : null,
    source: txt(p.source_contenus),
    recuLe: cleJour(m),
  };
  const bilans = [...d.bilans.filter((x) => !(x.evaluation === b.evaluation && x.eleve === b.eleve)), b];

  const recues = tab<TachePaquet>(p.taches).filter(estObjet);
  // Paquet reçu en retard : tout le programme glisse d'autant de jours, pour garder l'écart entre les séances.
  const dates = recues.map((t) => jourDe(txt(t.pour))).filter((x): x is Date => x !== null);
  const premier = dates.length ? dates.reduce((a, x) => (x < a ? x : a)) : m;
  const retard = Math.max(0, ecart(premier, m));
  const taches = [...d.taches];
  let ajoutees = 0;
  for (const t of recues) {
    const cle = `${b.evaluation}/${txt(t.id)}`;
    if (taches.some((x) => x.cle === cle)) continue;
    const j = jourDe(txt(t.pour));
    taches.push(
      nouvelleTache({
        titre: txt(t.titre),
        pour: j ? cleJour(plusJours(j, retard)) : cleJour(m),
        minutes: Math.max(5, nb(t.minutes)),
        cle,
        origine: txt(t.type),
        notion: txt(t.notion),
        explication: txt(t.explication),
        exercice: txt(t.exercice),
      }),
    );
    ajoutees++;
  }
  return { donnees: { taches, bilans, eleve: b.eleve || d.eleve }, ajoutees, bilan: b };
}

// ---------- Fabriquer un paquet sur le téléphone (même calcul que correcteur/paquet.py)

export interface Ressources {
  statut?: string;
  notions: Record<string, { titre: string; minutes: number; explication: string; exercice: string }>;
  erreurs: Record<string, { conseil: string; notion?: string }>;
}

const pourcent = (x: number) => Math.round(x * 100);

function conseils(note: number, sur: number, diag: Diagnostic, ress: Ressources): Conseil[] {
  const l: Conseil[] = [];
  const c = diag.cause;
  if (c) {
    const texte = c.certaine
      ? `Ton vrai blocage vient de « ${c.nom} » (${c.classe}). Commence par là. Le reste ira beaucoup plus vite après.`
      : `Piste à vérifier : « ${c.nom} » (${c.classe}) pourrait être à l'origine de tes erreurs. Fais le rattrapage : s'il te paraît facile, dis-le à ton professeur.`;
    l.push({ type: 'cause', texte, pourquoi: `Cette explication rend compte de tes réponses mieux que les autres (certitude ${pourcent(c.certitude)} %).` });
  }
  // Les deux erreurs les plus fréquentes suffisent (tri stable, comme sorted() de Python).
  const erreurs = Object.entries(diag.erreurs).sort((a, b) => b[1].length - a[1].length).slice(0, 2);
  for (const [code, questions] of erreurs) {
    const info = ress.erreurs[code];
    if (info) l.push({ type: 'erreur', texte: info.conseil, pourquoi: `Tu as fait cette erreur aux questions ${questions.join(', ')}.` });
  }
  for (const ch of diag.peut_etre_par_chance.slice(0, 2)) {
    l.push({
      type: 'chance',
      texte: `Question ${ch.question} juste, bravo. Refais-en une du même type pour être sûr que ce n'était pas de la chance.`,
      pourquoi: `La notion « ${ch.notion} » semble encore fragile d'après tes autres réponses.`,
    });
  }
  const acquises = diag.maitrise.filter((m) => m.etat === 'acquise').map((m) => m.nom);
  if (acquises.length) l.push({ type: 'force', texte: `Points forts : ${acquises.slice(0, 3).join(', ')}. Tu peux aider un camarade sur ces notions.`, pourquoi: "Ces notions sont acquises d'après tes réponses." });
  if (note >= sur * 0.8 && !c) l.push({ type: 'force', texte: 'Excellent contrôle. Garde le rythme avec une courte révision dans la semaine.', pourquoi: `${note}/${sur}.` });
  return l;
}

/** Rattrapages dans l'ordre (la cause d'abord), puis révisions espacées à J+2 et J+6. */
function taches(diag: Diagnostic, ress: Ressources, aujourdhui: Date, maxRattrapages = 3): TachePaquet[] {
  const l: TachePaquet[] = [];
  let ordre = diag.a_travailler;
  if (diag.cause) ordre = [diag.cause.notion, ...ordre.filter((n) => n !== diag.cause!.notion)];
  ordre.slice(0, maxRattrapages).forEach((n, i) => {
    const r = ress.notions[n];
    if (!r) return;
    const jour = plusJours(aujourdhui, 1 + 2 * i);
    l.push({ id: `${n}-rattrapage`, titre: r.titre, notion: n, pour: cleJour(jour), minutes: r.minutes, explication: r.explication, exercice: r.exercice, type: 'rattrapage' });
    const court = r.titre.includes(': ') ? r.titre.slice(r.titre.indexOf(': ') + 2) : r.titre;
    for (const decalage of [2, 6]) {
      l.push({
        id: `${n}-revision-${decalage}`,
        titre: 'Revoir : ' + court,
        notion: n,
        pour: cleJour(plusJours(jour, decalage)),
        minutes: 10,
        explication: r.explication,
        exercice: 'Refais un exercice du rattrapage sans regarder la solution.',
        type: 'revision',
      });
    }
  });
  return l;
}

export function fabriquer(
  ev: Evaluation,
  copie: { numero: string; note: number; sur: number; a_verifier: number[]; reponses: (Option | null)[] },
  classe: string,
  aujourdhui: Date,
  ress: Ressources,
  /** Le choix du professeur (une notion, ou « aucune ») : il passe devant la cause trouvée par l'IA. */
  causeProf?: string,
): PaquetPc {
  const diag = diagnostiquer(ev, copie.reponses);
  const ia = diag.cause;
  if (causeProf) {
    const n = ev.notions[causeProf];
    diag.cause = n ? { notion: causeProf, nom: n.nom, classe: n.classe, certitude: 1, certaine: true, explique: [], fois_plus_probable_que_sans_lacune: 0 } : null;
  }
  const c = diag.cause;
  return {
    avis_professeur: causeProf ? { cause_proposee_par_ia: ia && { notion: ia.notion, nom: ia.nom, classe: ia.classe, certitude: ia.certitude, certaine: ia.certaine, explique: ia.explique } } : null,
    langue_eleve: null,
    format: FORMAT,
    eleve: copie.numero,
    classe,
    evaluation: { id: ev.id, titre: ev.titre, date: cleJour(aujourdhui) },
    note: copie.note,
    sur: copie.sur,
    a_verifier: copie.a_verifier,
    notions: diag.maitrise.map((m) => ({ id: m.id, nom: m.nom, classe: m.classe, probabilite: m.probabilite, etat: m.etat, prerequis: ev.notions[m.id]?.prerequis ?? [] })),
    cause: c && { notion: c.notion, nom: c.nom, classe: c.classe, certitude: c.certitude, certaine: c.certaine, explique: c.explique, ...(causeProf ? { par: 'professeur' } : {}) },
    hypotheses: diag.hypotheses,
    conseils: conseils(copie.note, copie.sur, diag, ress),
    taches: taches(diag, ress, aujourdhui),
    source_contenus: ress.statut ?? '',
  };
}
