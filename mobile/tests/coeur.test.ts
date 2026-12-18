// Tests du cœur, sans téléphone : node --test tests/
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

import { corriger, type Evaluation, type Option } from '../src/coeur/evaluation.ts';
import { decoder, encoder } from '../src/coeur/paquet.ts';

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
