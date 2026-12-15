// Le programme de travail de l'élève, construit à partir de son diagnostic.
// Reprend la notion de « tâche » de Dabord (dabord/src/Coeur.cs, classe Tache) :
// un titre, un jour, une durée, des minutes faites, finie ou non.

import type { Diagnostic } from './diagnostic.ts';

export interface Tache {
  id: string;
  titre: string;
  /** aaaa-mm-jj */
  pour: string;
  minutes: number;
  faites: number;
  finie: boolean;
  /** Notion travaillée, si la tâche vient d'un diagnostic. */
  notion?: string;
}

export function cleJour(d: Date): string {
  const p = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}`;
}

function plusJours(d: Date, n: number): Date {
  const r = new Date(d);
  r.setDate(r.getDate() + n);
  return r;
}

/**
 * Une séance par cause, en commençant par la notion la plus en amont,
 * puis une révision de chaque notion fragile. Une séance par jour, 20 minutes.
 * Révision espacée : la cause revient à J+3 pour vérifier qu'elle tient.
 */
export function programmeDepuis(diag: Diagnostic, debut: Date, prefixe: string): Tache[] {
  const nom = (id: string) => diag.notions.find((n) => n.id === id)?.nom ?? id;
  const sujets: { notion: string; titre: string }[] = [];
  for (const c of diag.causes) {
    sujets.push({ notion: c.cause, titre: `Reprendre : ${nom(c.cause)}` });
  }
  for (const n of diag.notions) {
    if (n.etat === 'fragile' && !sujets.some((s) => s.notion === n.id)) {
      sujets.push({ notion: n.id, titre: `Consolider : ${n.nom}` });
    }
  }
  const taches: Tache[] = sujets.map((s, i) => ({
    id: `${prefixe}-${i}`,
    titre: s.titre,
    pour: cleJour(plusJours(debut, i)),
    minutes: 20,
    faites: 0,
    finie: false,
    notion: s.notion,
  }));
  diag.causes.forEach((c, i) => {
    taches.push({
      id: `${prefixe}-r${i}`,
      titre: `Vérifier que c'est acquis : ${nom(c.cause)}`,
      pour: cleJour(plusJours(debut, i + 3)),
      minutes: 10,
      faites: 0,
      finie: false,
      notion: c.cause,
    });
  });
  return taches.sort((a, b) => a.pour.localeCompare(b.pour));
}
