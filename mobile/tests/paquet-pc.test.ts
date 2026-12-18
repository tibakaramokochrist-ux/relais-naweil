// Les paquets du PC (classe de démonstration 6e B, élèves inventés) :
// - le téléphone fabrique le même paquet que correcteur/paquet.py ;
// - l'import suit les règles de Dabord (Apprentissage.cs) : refus d'un paquet coupé,
//   pas de doublon, glissement des dates si le paquet arrive en retard.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

import type { Evaluation } from '../src/coeur/evaluation.ts';
import { aFaire, programme, quand, duree, ensuite } from '../src/coeur/dabord.ts';
import { fabriquer, importer, lirePaquet, type Ressources } from '../src/coeur/paquetPc.ts';

const lireTexte = (c: string) => readFileSync(new URL(c, import.meta.url), 'utf8');
const lire = (c: string) => JSON.parse(lireTexte(c));
const ev: Evaluation = lire('../src/donnees/fractions-6e-01.json');
const ress: Ressources = lire('../src/donnees/ressources-fractions.json');
const resultats = lire('./donnees/demo-6eB/resultats.json');
const numeros: string[] = resultats.eleves.map((e: { numero: string }) => e.numero);
const paquetPc = (n: string) => lireTexte(`./donnees/demo-6eB/${n}.relais.json`);

test('le téléphone fabrique le même paquet que le PC (12 élèves de démo)', () => {
  let identiques = 0;
  for (const e of resultats.eleves) {
    const pc = JSON.parse(paquetPc(e.numero));
    const date = new Date(pc.evaluation.date + 'T12:00:00');
    const tel = fabriquer(ev, { ...e, reponses: e.details.map((d: { reponse: string | null }) => d.reponse) }, pc.classe, date, ress);
    if (pc.avis_professeur) continue; // le professeur a changé la cause : seul le PC le sait
    // Même cause ; le PC ajoute seulement « fois_plus_probable_que_sans_lacune », que le téléphone n'affiche pas.
    const causePc = pc.cause ? { ...pc.cause } : null;
    if (causePc) delete causePc.fois_plus_probable_que_sans_lacune;
    assert.deepEqual(tel.cause, causePc, `cause ${e.numero}`);
    assert.deepEqual(tel.conseils, pc.conseils, `conseils ${e.numero}`);
    assert.deepEqual(tel.taches, pc.taches, `tâches ${e.numero}`);
    assert.deepEqual(tel.notions.map((n) => [n.id, n.probabilite, n.etat]), pc.notions.map((n: { id: string; probabilite: number; etat: string }) => [n.id, n.probabilite, n.etat]), `notions ${e.numero}`);
    identiques++;
  }
  console.log(`paquets identiques au PC : ${identiques}/${numeros.length}`);
  assert.ok(identiques >= 1);
});

test('un paquet coupé ou d’un autre format est refusé', () => {
  const t = paquetPc('002');
  assert.equal(lirePaquet(t.slice(0, t.length / 2)), null);
  assert.equal(lirePaquet('{"format":"autre","eleve":"002"}'), null);
  assert.equal(lirePaquet('RELAIS1|x|002|AB|'), null);
  assert.equal(importer({ taches: [], bilans: [], eleve: '' }, '{}', new Date()), null);
});

test('importer deux fois le même paquet ne crée rien en double', () => {
  const m = new Date(2026, 11, 15, 10);
  const a = importer({ taches: [], bilans: [], eleve: '' }, paquetPc('002'), m)!;
  assert.equal(a.ajoutees, 9);
  assert.equal(a.donnees.eleve, '002');
  const b = importer(a.donnees, paquetPc('002'), m)!;
  assert.equal(b.ajoutees, 0);
  assert.equal(b.donnees.taches.length, 9);
  assert.equal(b.donnees.bilans.length, 1);
});

test('un paquet reçu en retard fait glisser tout le programme', () => {
  // Paquet du 15/12 : premier rattrapage le 16. Reçu le 19 : il passe au 19, la révision J+2 au 21.
  const r = importer({ taches: [], bilans: [], eleve: '' }, paquetPc('002'), new Date(2026, 11, 19, 9))!;
  const t = r.donnees.taches;
  assert.equal(t.find((x) => x.cle === 'fractions-6e-01/N3-rattrapage')!.pour, '2026-12-19');
  assert.equal(t.find((x) => x.cle === 'fractions-6e-01/N3-revision-2')!.pour, '2026-12-21');
});

test('le choix du professeur est gardé avec la proposition de l’IA', () => {
  const avecAvis = numeros.map((n) => JSON.parse(paquetPc(n))).find((p) => p.avis_professeur);
  if (!avecAvis) return; // pas d'avis dans la démo actuelle
  const r = importer({ taches: [], bilans: [], eleve: '' }, JSON.stringify(avecAvis), new Date())!;
  assert.equal(r.bilan.avisProfesseur, true);
  assert.equal(r.bilan.causeParProfesseur, avecAvis.cause?.par === 'professeur');
});

test('ordre « d’abord », dates et programme de la semaine comme Dabord', () => {
  const m = new Date(2026, 11, 18, 9, 3);
  const r = importer({ taches: [], bilans: [], eleve: '' }, paquetPc('002'), new Date(2026, 11, 15, 9))!;
  const dues = aFaire(r.donnees.taches, m);
  assert.deepEqual(dues.map((t) => t.titre), ['Rattrapage : comparer avec le même dénominateur', 'Revoir : comparer avec le même dénominateur', 'Rattrapage : fractions égales']);
  assert.equal(quand('2026-12-16', m), 'en retard de 2 jours');
  assert.equal(quand('2026-12-17', m), 'en retard d’un jour');
  assert.equal(quand('2026-12-19', m), 'demain');
  assert.equal(quand('2026-12-22', m), 'mardi');
  assert.equal(quand('2026-12-26', m), '26 décembre');
  assert.equal(duree(25), '25 min');
  assert.equal(duree(116), '1 h 56');
  assert.equal(ensuite(r.donnees.taches, m)[0].pour, '2026-12-20');
  const p = programme(r.donnees.taches, m);
  // Un rattrapage se fait LE jour prévu : rien n'est avancé avant sa date.
  for (const c of p.creneaux) {
    const t = r.donnees.taches.find((x) => x.id === c.tacheId)!;
    if (t.pour >= '2026-12-18') assert.equal(`${c.jour.getFullYear()}-12-${String(c.jour.getDate()).padStart(2, '0')}`, t.pour);
  }
  // Aujourd'hui, rien avant 9h05 (maintenant arrondi aux 5 minutes).
  assert.ok(p.creneaux.filter((c) => c.jour.getDate() === 18).every((c) => c.debut >= 9 * 60 + 5));
});
