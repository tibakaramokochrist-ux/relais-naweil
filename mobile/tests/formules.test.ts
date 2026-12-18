// Les formules s'écrivent comme sur le PC : même jeu d'essai que correcteur/formules.py et Dabord.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

import { lineaire } from '../src/coeur/formules.ts';

const corpus = JSON.parse(readFileSync(new URL('./donnees/formules-corpus.json', import.meta.url), 'utf8'));

test('formules : même écriture simple que le PC (jeu d’essai commun)', () => {
  let justes = 0;
  for (const cas of corpus.valides) {
    assert.equal(lineaire(cas.texte), cas.lineaire, cas.texte);
    justes++;
  }
  console.log(`formules identiques au PC : ${justes}/${corpus.valides.length}`);
});
