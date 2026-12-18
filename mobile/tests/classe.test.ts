// La page Classe du téléphone : devoirs, interrogation et contrôle suivant fabriqués avec la banque du sujet
// (bonnes réponses toujours celles du sujet), et choix du professeur transmis à l'élève par le code QR.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

import { bilanClasse, controleSuivant, devoir, interrogation, lireReponses, type QuestionFaite } from '../src/coeur/classe.ts';
import type { Evaluation } from '../src/coeur/evaluation.ts';
import { decoder, encoder } from '../src/coeur/paquet.ts';
import { fabriquer, importer, type Ressources } from '../src/coeur/paquetPc.ts';

const lire = (f: string) => JSON.parse(readFileSync(new URL(f, import.meta.url), 'utf8'));
const evs: Record<string, Evaluation> = {
  'fractions-6e-01': lire('../src/donnees/fractions-6e-01.json'),
  'analyse-tle-01': lire('../src/donnees/analyse-tle-01.json'),
};
const ress: Record<string, Ressources> = {
  'fractions-6e-01': lire('../src/donnees/ressources-fractions.json'),
  'analyse-tle-01': lire('../src/donnees/ressources-terminale-analyse.json'),
};
const classes = lire('../src/donnees/classes-demo.json') as { classe: string; evaluation: string; date: string; eleves: { numero: string; reponses: string; a_verifier: number[] }[] }[];

const bilans = classes.map((d) =>
  bilanClasse({ id: d.classe, classe: d.classe, evaluation: d.evaluation, date: d.date, demo: true, eleves: d.eleves.map((e) => ({ numero: e.numero, reponses: lireReponses(e.reponses), a_verifier: e.a_verifier })) }, evs[d.evaluation]),
);

function juste(ev: Evaluation, q: QuestionFaite) {
  const src = ev.questions.find((x) => x.n === q.source)!;
  return q.options[q.bonne] === src.options['ABCD'.indexOf(src.bonne)] && q.options.every((o) => src.options.includes(o));
}

test('6e et Terminale : chaque question fabriquée garde la bonne réponse du sujet', () => {
  let n = 0;
  for (const b of bilans) {
    const toutes: QuestionFaite[] = [...controleSuivant(b).questions, ...interrogation(b, 'A'), ...interrogation(b, 'B')];
    for (const e of b.eleves) {
      const d = devoir(b, e, ress[b.ev.id], b.ev.erreurs);
      toutes.push(...d.qcm);
      for (const v of d.vraiFaux) {
        const src = b.ev.questions.find((x) => x.n === v.source)!;
        assert.equal(v.bonne, src.options['ABCD'.indexOf(src.bonne)]);
        assert.equal(v.vrai, v.affirmation.endsWith(`→ ${v.bonne}`));
      }
      d.relier.solution.forEach((s, i) => assert.ok(s >= 0 && d.relier.droite[s] !== undefined, `relier ${i}`));
      assert.equal(new Set(d.relier.gauche).size, d.relier.gauche.length, 'relier : deux fois le même énoncé');
    }
    for (const q of toutes) {
      assert.ok(juste(b.ev, q), q.texte);
      n++;
    }
    assert.equal(controleSuivant(b).questions.length, 20);
  }
  console.log(`questions fabriquées vérifiées : ${n}, 0 faute`);
});

test('le choix du professeur passe par le code QR et devant l’IA chez l’élève', () => {
  const b = bilans[0];
  const e = b.eleves.find((x) => x.diag.cause)!;
  const autre = Object.keys(b.ev.notions).find((n) => n !== e.diag.cause!.notion)!;
  const texte = encoder({ evaluation: b.ev.id, numero: e.numero, reponses: e.reponses, douteuses: [], causeProf: autre });
  const p = decoder(texte)!;
  assert.equal(p.causeProf, autre);
  const paquet = fabriquer(b.ev, { numero: p.numero, note: e.note, sur: e.sur, a_verifier: [], reponses: p.reponses }, '', new Date(2026, 11, 17), ress[b.ev.id], p.causeProf);
  const r = importer({ taches: [], bilans: [], eleve: '' }, JSON.stringify(paquet), new Date(2026, 11, 17))!;
  assert.equal(r.bilan.cause?.notion, autre);
  assert.ok(r.bilan.causeParProfesseur);
  assert.equal(r.bilan.iaNom, e.diag.cause!.nom);
  assert.equal(r.donnees.taches.find((t) => t.origine === 'rattrapage')?.notion, autre);
  assert.equal(decoder(texte.replace(autre, 'X9')), null);
  assert.equal(decoder(encoder({ ...p, causeProf: undefined }))?.causeProf, undefined);
});
