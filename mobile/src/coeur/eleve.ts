// Ce que l'élève voit sur sa motivation (Motivation.cs de Dabord) et la réception d'un résultat.

import { EVALUATIONS, RESSOURCES } from '../donnees/index.ts';
import { cle, minuit, plusJours, type Tache } from './dabord.ts';
import { corriger } from './evaluation.ts';
import { decoder } from './paquet.ts';
import { fabriquer, importer, type Donnees } from './paquetPc.ts';

/** A-t-il fini au moins une tâche ce jour-là ? */
export const travaille = (taches: Tache[], jour: Date) => taches.some((t) => t.finie && t.finieLe === cle(jour));

/** La flamme : jours de travail de suite, en comptant aujourd'hui s'il a déjà travaillé (un jour de grâce par semaine). */
export function flamme(taches: Tache[], m: Date): number {
  let j = travaille(taches, m) ? minuit(m) : plusJours(minuit(m), -1);
  let n = 0;
  let grace = 1;
  for (let k = 0; k < 400; k++) {
    if (travaille(taches, j)) n++;
    else if (grace > 0 && n > 0 && travaille(taches, plusJours(j, -1))) grace--;
    else break;
    j = plusJours(j, -1);
  }
  return n;
}

/** Ce que l'élève gagne quand tout est fini pour aujourd'hui. */
export function recompense(taches: Tache[], m: Date): string {
  const restantes = taches.filter((t) => !t.finie && (t.pour <= cle(m))).length;
  if (restantes === 0 && taches.some((t) => t.finieLe === cle(m))) return 'Tout est fait pour aujourd’hui. Bravo : le reste de ta journée est libre.';
  if (restantes === 0) return 'Rien d’urgent aujourd’hui.';
  return `Encore ${restantes} ${restantes > 1 ? 'choses' : 'chose'} et ta journée est gagnée.`;
}

/**
 * Lit ce que l'élève reçoit : le QR montré par le professeur (« RELAIS1|… »), ou le paquet du PC
 * (« relais-paquet/1 », par fichier, WhatsApp ou copier-coller). Renvoie null si ce n'est pas un résultat.
 */
export function recevoir(d: Donnees, texte: string, m: Date) {
  const t = texte.trim();
  if (t.startsWith('{')) return importer(d, t, m);
  const p = decoder(t);
  const ev = p && EVALUATIONS[p.evaluation];
  const ress = p && RESSOURCES[p.evaluation];
  if (!p || !ev || !ress) return null;
  const copie = corriger(ev, p.numero, p.reponses, p.douteuses);
  const paquet = fabriquer(ev, { numero: p.numero, note: copie.note, sur: copie.sur, a_verifier: p.douteuses, reponses: p.reponses }, '', m, ress, p.causeProf);
  return importer(d, JSON.stringify(paquet), m);
}
