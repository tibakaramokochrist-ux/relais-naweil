// Les classes du professeur : les classes de démonstration (élèves inventés) et les copies
// corrigées sur ce téléphone, rangées par sujet.
import { useMemo } from 'react';

import { bilanClasse, lireReponses, type BilanClasse, type EleveClasse } from './coeur/classe.ts';
import { cle } from './coeur/dabord.ts';
import { encoder } from './coeur/paquet.ts';
import { CLASSES_DEMO, EVALUATIONS } from './donnees/index.ts';
import { useEtat } from './etat.tsx';

export function useClasses(): BilanClasse[] {
  const { etat } = useEtat();
  return useMemo(() => {
    const l: BilanClasse[] = [];
    for (const [ev, copies] of Object.entries(etat.prof.copies)) {
      if (!copies.length || !EVALUATIONS[ev]) continue;
      const id = `tel-${ev}`;
      l.push(
        bilanClasse(
          { id, classe: 'Ma classe', evaluation: ev, date: cle(new Date()), demo: false, eleves: copies.map((x) => ({ numero: x.numero, reponses: lireReponses(x.reponses), a_verifier: x.a_verifier })) },
          EVALUATIONS[ev],
          etat.prof.avis[id],
        ),
      );
    }
    for (const d of CLASSES_DEMO) {
      const id = `demo-${d.classe}`;
      l.push(
        bilanClasse(
          { id, classe: d.classe, evaluation: d.evaluation, date: d.date, demo: true, eleves: d.eleves.map((x) => ({ numero: x.numero, reponses: lireReponses(x.reponses), a_verifier: x.a_verifier })) },
          EVALUATIONS[d.evaluation],
          etat.prof.avis[id],
        ),
      );
    }
    return l;
  }, [etat.prof.copies, etat.prof.avis]);
}

const MOIS = ['janvier', 'février', 'mars', 'avril', 'mai', 'juin', 'juillet', 'août', 'septembre', 'octobre', 'novembre', 'décembre'];
/** « 15 décembre » */
export const jourCourt = (d: string) => {
  const [a, m, j] = d.split('-').map(Number);
  return a ? `${j} ${MOIS[m - 1]}` : '';
};

/** Le code QR d'un élève : ses réponses, et le choix du professeur s'il a changé ou annulé la cause. */
export function codeEleve(b: BilanClasse, e: EleveClasse) {
  return encoder({
    evaluation: b.ev.id,
    numero: e.numero,
    reponses: e.reponses,
    douteuses: e.aVerifier,
    causeProf: e.cause?.par === 'professeur' ? e.cause.notion : e.causeIa && !e.cause ? 'aucune' : undefined,
  });
}

