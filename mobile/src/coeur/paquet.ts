// Le paquet d'un élève : sa note, ses réponses et l'identifiant de l'évaluation.
// Il tient entièrement dans un QR code (pas de réseau, pas de Bluetooth) :
// le téléphone de l'élève recalcule le diagnostic à partir de l'évaluation, qu'il connaît.
//
// Format : "RELAIS1|<evaluation>|<numero>|<reponses>|<douteuses>"
//   reponses : une lettre par question, "-" pour une réponse vide (ex. "AB-DC")
//   douteuses : numéros de questions séparés par des virgules (peut être vide)
// Un paquet de 40 questions fait moins de 100 caractères.

import { OPTIONS, type Option } from './evaluation.ts';

export const ENTETE = 'RELAIS1';

export interface Paquet {
  evaluation: string;
  numero: string;
  reponses: (Option | null)[];
  douteuses: number[];
}

export function encoder(p: Paquet): string {
  const reps = p.reponses.map((r) => r ?? '-').join('');
  return [ENTETE, p.evaluation, p.numero, reps, p.douteuses.join(',')].join('|');
}

/** Renvoie null si le texte lu n'est pas un paquet valide (QR d'autre chose, abîmé...). */
export function decoder(texte: string): Paquet | null {
  const parts = texte.trim().split('|');
  if (parts.length !== 5 || parts[0] !== ENTETE) return null;
  const [, evaluation, numero, reps, dout] = parts;
  if (!evaluation || !/^\d{3}$/.test(numero) || !/^[ABCD-]{1,40}$/.test(reps)) return null;
  const reponses = [...reps].map((c) => (OPTIONS.includes(c as Option) ? (c as Option) : null));
  const douteuses = dout === '' ? [] : dout.split(',').map(Number);
  if (douteuses.some((n) => !Number.isInteger(n) || n < 1 || n > reponses.length)) return null;
  return { evaluation, numero, reponses, douteuses };
}
