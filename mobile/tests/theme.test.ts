// Tests du choix d'apparence, sans téléphone : node --test tests/
import { test } from 'node:test';
import assert from 'node:assert/strict';

import { choixValide, resoudreMode } from '../src/coeur/theme.ts';

test('en mode auto, l’application suit le réglage du téléphone', () => {
  assert.equal(resoudreMode('auto', 'sombre'), 'sombre');
  assert.equal(resoudreMode('auto', 'clair'), 'clair');
  assert.equal(resoudreMode('auto', null), 'clair');
});

test('le choix manuel gagne toujours sur le téléphone', () => {
  assert.equal(resoudreMode('clair', 'sombre'), 'clair');
  assert.equal(resoudreMode('sombre', 'clair'), 'sombre');
});

test('une préférence abîmée revient à auto, sans planter', () => {
  assert.equal(choixValide('sombre'), 'sombre');
  assert.equal(choixValide('clair'), 'clair');
  assert.equal(choixValide('bleu'), 'auto');
  assert.equal(choixValide(null), 'auto');
  assert.equal(choixValide(''), 'auto');
});
