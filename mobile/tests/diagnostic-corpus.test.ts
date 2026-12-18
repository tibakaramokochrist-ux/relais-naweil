// Le diagnostic du téléphone doit redonner exactement celui du PC (correcteur/diagnostic.py)
// sur le jeu d'essai commun : correcteur/essais/diagnostic-corpus.json (branche main),
// copié tel quel dans tests/donnees/. Données synthétiques.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

import type { Evaluation } from '../src/coeur/evaluation.ts';
import * as D from '../src/coeur/diagnostic.ts';

const lire = (chemin: string) => JSON.parse(readFileSync(new URL(chemin, import.meta.url), 'utf8'));
const corpus = lire('./donnees/diagnostic-corpus.json');
const sujets: Record<string, Evaluation> = {
  'fractions-6e-01': lire('../src/donnees/fractions-6e-01.json'),
  'analyse-tle-01': lire('../src/donnees/analyse-tle-01.json'),
};

test('mêmes constantes que le PC', () => {
  const c = corpus.constantes;
  assert.equal(D.JUSTE_SI_SOLIDE, c.JUSTE_SI_SOLIDE);
  assert.equal(D.JUSTE_SI_FRAGILE, c.JUSTE_SI_FRAGILE);
  assert.equal(D.P_SANS_LACUNE, c.P_SANS_LACUNE);
  assert.equal(D.VIDE_POIDS, c.VIDE_POIDS);
  assert.equal(D.SEUIL_CAUSE, c.SEUIL_CAUSE);
  assert.equal(D.SEUIL_ACQUISE, c.SEUIL_ACQUISE);
  assert.equal(D.SEUIL_NON_ACQUISE, c.SEUIL_NON_ACQUISE);
});

test('les 240 copies du jeu commun donnent le même diagnostic que le PC', () => {
  const ecarts: string[] = [];
  for (const cas of corpus.cas) {
    const ev = sujets[cas.evaluation];
    const a = cas.attendu;
    const d = D.diagnostiquer(ev, D.lireReponses(cas.reponses));
    const pb: string[] = [];
    for (const [h, p] of Object.entries(a.posterieurs as Record<string, number>)) {
      if (Math.abs(d.posterieurs[h] - p) > 1e-6) pb.push(`posterieur ${h} ${d.posterieurs[h]} au lieu de ${p}`);
    }
    if ((d.cause?.notion ?? null) !== a.cause) pb.push(`cause ${d.cause?.notion} au lieu de ${a.cause}`);
    if ((d.cause?.certitude ?? null) !== a.certitude) pb.push(`certitude ${d.cause?.certitude} au lieu de ${a.certitude}`);
    if ((d.cause?.certaine ?? null) !== a.certaine) pb.push(`certaine ${d.cause?.certaine} au lieu de ${a.certaine}`);
    for (const m of d.maitrise) {
      const att = a.maitrise[m.id];
      if (m.etat !== att.etat) pb.push(`état ${m.id} ${m.etat} au lieu de ${att.etat}`);
      if (m.probabilite !== att.probabilite) pb.push(`maîtrise ${m.id} ${m.probabilite} au lieu de ${att.probabilite}`);
    }
    if (JSON.stringify(d.erreurs) !== JSON.stringify(a.erreurs)) pb.push(`erreurs ${JSON.stringify(d.erreurs)}`);
    if (JSON.stringify(d.a_travailler) !== JSON.stringify(a.a_travailler)) pb.push(`à travailler ${d.a_travailler}`);
    if (pb.length) ecarts.push(`${cas.id} : ${pb.join(' ; ')}`);
  }
  const justes = corpus.cas.length - ecarts.length;
  console.log(`diagnostic identique au PC : ${justes}/${corpus.cas.length}`);
  assert.deepEqual(ecarts, []);
});
