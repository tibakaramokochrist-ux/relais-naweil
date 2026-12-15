// Tests du cœur, sans téléphone : node --test tests/
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

import { corriger, type Evaluation, type Option } from '../src/coeur/evaluation.ts';
import { diagnostiquer } from '../src/coeur/diagnostic.ts';
import { decoder, encoder } from '../src/coeur/paquet.ts';
import { programmeDepuis } from '../src/coeur/programme.ts';

const ev: Evaluation = JSON.parse(
  readFileSync(new URL('../src/donnees/fractions-6e-01.json', import.meta.url), 'utf8'),
);
const bonnes = ev.questions.map((q) => q.bonne);

test('une copie parfaite a 20/20 et aucune erreur', () => {
  const c = corriger(ev, '001', bonnes);
  assert.equal(c.note, 20);
  assert.deepEqual(c.erreurs, {});
});

test('une mauvaise réponse piégée révèle son erreur de raisonnement', () => {
  const reps: (Option | null)[] = [...bonnes];
  reps[3] = 'B'; // Q4 : 1/4 > 1/2 -> M1
  reps[4] = null; // Q5 vide : pas d'erreur attribuée
  const c = corriger(ev, '002', reps, [7]);
  assert.equal(c.note, 18);
  assert.deepEqual(c.erreurs, { M1: 1 });
  assert.equal(c.details[6].a_verifier, true);
});

test('le diagnostic remonte de l’addition aux fractions égales', () => {
  // Rate N5 (Q6, Q7) et N9 (Q13, Q14, Q20), le reste est juste.
  const reps: (Option | null)[] = [...bonnes];
  for (const n of [6, 7, 13, 14, 20]) reps[n - 1] = 'D';
  const d = diagnostiquer(ev, corriger(ev, '003', reps));
  assert.equal(d.notions.find((n) => n.id === 'N9')?.etat, 'non acquise');
  assert.equal(d.causes.length, 1);
  assert.deepEqual(d.causes[0].chemin, ['N9', 'N5']);
  assert.equal(d.causes[0].cause, 'N5');
  assert.equal(d.causes[0].certitude, 'forte');
});

test('le paquet QR fait l’aller-retour et refuse un texte étranger', () => {
  const reps: (Option | null)[] = [...bonnes];
  reps[2] = null;
  const p = { evaluation: ev.id, numero: '042', reponses: reps, douteuses: [3, 11] };
  const texte = encoder(p);
  assert.ok(texte.length < 100);
  assert.deepEqual(decoder(texte), p);
  assert.equal(decoder('https://exemple.com'), null);
  assert.equal(decoder('RELAIS1|x|42|AB|'), null);
});

test('le programme commence par la cause et la revoit à J+3', () => {
  const reps: (Option | null)[] = [...bonnes];
  for (const n of [6, 7, 13, 14, 20]) reps[n - 1] = 'D';
  const d = diagnostiquer(ev, corriger(ev, '003', reps));
  const t = programmeDepuis(d, new Date(2026, 11, 18), 'x');
  assert.equal(t[0].notion, 'N5');
  assert.equal(t[0].pour, '2026-12-18');
  assert.ok(t.some((x) => x.pour === '2026-12-21' && x.notion === 'N5'));
});
