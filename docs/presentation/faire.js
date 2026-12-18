const pptxgen = require("pptxgenjs");
const path = require("path");
const SKILL = process.argv[2];
const SORTIE = process.argv[3];
const LOGO = process.argv[4];
const { applyTheme } = require(path.join(SKILL, "scripts", "apply_theme.js"));

// Identité Relais (design/couleurs.json) : indigo, latérite, sable.
const THEME = {
  name: "Relais",
  headFontFace: "Cambria",
  bodyFontFace: "Calibri",
  colors: {
    dk1: "1B1E2B", lt1: "FFFFFF", dk2: "2E3A8C", lt2: "F7F1E8",
    accent1: "2E3A8C", accent2: "A23F21", accent3: "1D7347", accent4: "865600",
    accent5: "E4E7F7", accent6: "F8E2D8", hlink: "2E3A8C", folHlink: "5B5E6E",
  },
};
const HEX = { indigo: "2E3A8C", terre: "A23F21", sable: "F7F1E8", nuit: "12131C", encre: "1B1E2B", doux: "5B5E6E", vert: "1D7347", ambre: "865600", indigoClair: "E4E7F7", terreClair: "F8E2D8", vertClair: "DCF0E3", ambreClair: "FAEED3", brique: "F28C66" };

const pres = new pptxgen();
pres.layout = "LAYOUT_16x9"; // 10 x 5.625
pres.title = "Relais — NAWEIL Hackathon 2026";
pres.author = "Équipe Kernel Overflow";
pres.theme = { headFontFace: THEME.headFontFace, bodyFontFace: THEME.bodyFontFace };
const C = pres.SchemeColor;

pres.defineSlideMaster({
  title: "SOMBRE",
  background: { color: HEX.nuit },
  objects: [],
});
pres.defineSlideMaster({
  title: "CONTENU",
  background: { color: HEX.sable },
  objects: [
    { text: { text: "Relais · NAWEIL Hackathon 2026", options: { x: 0.5, y: 5.25, w: 5, h: 0.25, fontSize: 9, color: HEX.doux, margin: 0 } } },
  ],
  slideNumber: { x: 9.1, y: 5.22, w: 0.4, h: 0.25, fontSize: 9, color: HEX.doux, align: "right" },
});

let n = 0;
const ombre = () => ({ type: "outer", color: "000000", opacity: 0.12, blur: 6, offset: 2, angle: 90 });

function texte(slide, t, o) { slide.addText(t, Object.assign({ isTextBox: true, margin: 0, fontFace: "Calibri" }, o)); }

// ---------- 1. Titre
pres.addSection({ title: "Ouverture" });
let s = pres.addSlide({ masterName: "SOMBRE", sectionTitle: "Ouverture" });
s.addImage({ path: LOGO, x: 0.7, y: 1.2, w: 1.3, h: 1.3, objectName: "logo" });
texte(s, "relais", { x: 2.25, y: 1.15, w: 6, h: 0.9, fontSize: 60, bold: true, color: "F3EEE6", fontFace: "Cambria" });
texte(s, "Chaque erreur a une cause. Relais la retrouve.", { x: 2.25, y: 2.05, w: 7.2, h: 0.5, fontSize: 22, color: HEX.brique, italic: true, fontFace: "Cambria" });
texte(s, "Corriger 80 copies en quelques minutes, trouver pourquoi chaque élève se trompe, et lui rendre un rattrapage fait pour lui. Sans Internet, sur le matériel de l'école.", { x: 0.7, y: 3.2, w: 8.4, h: 0.8, fontSize: 16, color: "C9CBD8" });
texte(s, "NAWEIL Hackathon · 19 décembre 2026 · Application Dabord-Relais", { x: 0.7, y: 4.7, w: 8.4, h: 0.3, fontSize: 12, color: "A9ABBB" });
s.addNotes("Présentation : 4 minutes en tout. Une phrase par diapo de critère, puis on passe à la démonstration en direct.");

// ---------- 2. Le constat
s = pres.addSlide({ masterName: "CONTENU", sectionTitle: "Ouverture" });
texte(s, "On sait qui a raté. Personne ne sait pourquoi", { x: 0.5, y: 0.35, w: 9, h: 0.7, fontSize: 30, bold: true, color: HEX.encre, fontFace: "Cambria" });
const stats = [["80", "élèves par classe, et plusieurs classes par professeur"], ["2 h", "d'Internet par jour dans l'établissement rural du cahier des charges"], ["10 PC", "pour 300 élèves, et deux enseignants peu formés au numérique"]];
stats.forEach(([g, p], i) => {
  const x = 0.5 + i * 3.05;
  s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x, y: 1.35, w: 2.85, h: 2.2, fill: { color: "FFFFFF" }, rectRadius: 0.12, shadow: ombre(), line: { color: "FFFFFF" }, objectName: "stat" + i });
  texte(s, g, { x: x + 0.25, y: 1.55, w: 2.4, h: 0.9, fontSize: 48, bold: true, color: HEX.indigo, fontFace: "Cambria" });
  texte(s, p, { x: x + 0.25, y: 2.5, w: 2.4, h: 0.9, fontSize: 14, color: HEX.encre, valign: "top" });
});
texte(s, "Un élève qui rate l'addition de fractions bloque souvent sur une notion vue deux ans plus tôt, les fractions égales. Sans ce diagnostic, le rattrapage tombe à côté.", { x: 0.5, y: 3.85, w: 9, h: 0.9, fontSize: 16, color: HEX.encre, italic: true });
s.addNotes("Les trois chiffres viennent des scénarios du cahier des charges. La phrase du bas est le cœur du projet : la vraie cause est souvent plus ancienne que l'erreur visible.");

// ---------- 3. Comment ça marche
s = pres.addSlide({ masterName: "CONTENU", sectionTitle: "Ouverture" });
texte(s, "Une seule chaîne, de la feuille à l'élève", { x: 0.5, y: 0.35, w: 9, h: 0.7, fontSize: 30, bold: true, color: HEX.encre, fontFace: "Cambria" });
const etapes = [["1", "Lire", "Les feuilles défilent devant la webcam : chaque copie est lue et notée en moins de 3 s."], ["2", "Comprendre", "Le graphe des notions (CE2 → 6e) remonte de l'erreur à la notion qui manque, avec une certitude."], ["3", "Rendre", "Chaque élève reçoit un paquet de 5 Ko : son rattrapage entre dans sa journée. Sinon, une fiche papier."], ["4", "Relancer", "Devoirs d'entraînement personnels, interrogations, contrôle suivant composé sur les lacunes de la classe."]];
etapes.forEach(([num, t, d], i) => {
  const x = 0.5 + i * 2.3;
  s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x, y: 1.4, w: 2.1, h: 3.0, fill: { color: "FFFFFF" }, rectRadius: 0.12, shadow: ombre(), line: { color: "FFFFFF" }, objectName: "etape" + i });
  s.addShape(pres.shapes.OVAL, { x: x + 0.2, y: 1.6, w: 0.6, h: 0.6, fill: { color: i === 1 ? HEX.terre : HEX.indigo }, line: { color: i === 1 ? HEX.terre : HEX.indigo }, objectName: "pastille" + i });
  texte(s, num, { x: x + 0.2, y: 1.6, w: 0.6, h: 0.6, fontSize: 20, bold: true, color: "FFFFFF", align: "center", valign: "middle" });
  texte(s, t, { x: x + 0.2, y: 2.35, w: 1.75, h: 0.45, fontSize: 20, bold: true, color: HEX.encre, fontFace: "Cambria" });
  texte(s, d, { x: x + 0.2, y: 2.85, w: 1.75, h: 1.45, fontSize: 12.5, color: HEX.encre, valign: "top" });
});
texte(s, "Côté professeur : la page Classe. Côté élève : Dabord (journée, concentration, progrès). Une seule application Windows, et une version téléphone.", { x: 0.5, y: 4.6, w: 9, h: 0.5, fontSize: 13, color: HEX.doux });
s.addNotes("L'architecture en une phrase : tout est local. Correcteur Python sur le PC, application Dabord-Relais en C#, données en JSON ouvert.");

// ---------- Diapos critère : le problème → avec Relais → la preuve
function critere(code, nom, pts, probleme, relais, chiffre, preuve, statut, notes) {
  n++;
  const sl = pres.addSlide({ masterName: "CONTENU", sectionTitle: "Les critères du jury" });
  sl.addShape(pres.shapes.ROUNDED_RECTANGLE, { x: 0.5, y: 0.3, w: 0.8, h: 0.36, fill: { color: HEX.indigo }, rectRadius: 0.08, line: { color: HEX.indigo }, objectName: "code" });
  texte(sl, code, { x: 0.5, y: 0.3, w: 0.8, h: 0.36, fontSize: 13, bold: true, color: "FFFFFF", align: "center", valign: "middle" });
  texte(sl, `${nom} · ${pts} points`, { x: 1.45, y: 0.3, w: 8, h: 0.36, fontSize: 13, bold: true, color: HEX.indigo, valign: "middle" });
  texte(sl, probleme, { x: 0.5, y: 0.8, w: 9, h: 0.85, fontSize: 24, bold: true, color: HEX.encre, fontFace: "Cambria", valign: "top" });
  // Avec Relais
  sl.addShape(pres.shapes.ROUNDED_RECTANGLE, { x: 0.5, y: 1.85, w: 5.4, h: 3.15, fill: { color: "FFFFFF" }, rectRadius: 0.12, shadow: ombre(), line: { color: "FFFFFF" }, objectName: "relais" });
  texte(sl, "AVEC RELAIS", { x: 0.75, y: 2.0, w: 3, h: 0.3, fontSize: 12, bold: true, color: HEX.terre, charSpacing: 2 });
  sl.addText(relais.map((t, i) => ({ text: t, options: { bullet: { indent: 14 }, breakLine: i < relais.length - 1, paraSpaceAfter: 6 } })), { x: 0.75, y: 2.35, w: 4.95, h: 2.55, fontSize: 13.5, color: HEX.encre, valign: "top", isTextBox: true, margin: 0, fontFace: "Calibri" });
  // La preuve
  const fond = statut === "simulation" ? HEX.ambreClair : statut === "a faire" ? HEX.terreClair : HEX.indigoClair;
  sl.addShape(pres.shapes.ROUNDED_RECTANGLE, { x: 6.1, y: 1.85, w: 3.4, h: 3.15, fill: { color: fond }, rectRadius: 0.12, line: { color: fond }, objectName: "preuve" });
  texte(sl, "LA PREUVE", { x: 6.35, y: 2.0, w: 3, h: 0.3, fontSize: 12, bold: true, color: HEX.terre, charSpacing: 2 });
  texte(sl, chiffre, { x: 6.35, y: 2.35, w: 3.0, h: 1.0, fontSize: chiffre.length > 6 ? 34 : 50, bold: true, color: HEX.indigo, fontFace: "Cambria", valign: "middle", fit: "shrink" });
  texte(sl, preuve, { x: 6.35, y: 3.4, w: 2.95, h: 1.15, fontSize: 13, color: HEX.encre, valign: "top" });
  const etiquette = statut === "simulation" ? "Simulation, pas un résultat réel" : statut === "synthetique" ? "Essai sur données synthétiques" : statut === "a faire" ? "Pas encore fait" : "Mesuré sur le prototype";
  texte(sl, etiquette, { x: 6.35, y: 4.6, w: 3, h: 0.3, fontSize: 10.5, italic: true, color: HEX.doux });
  sl.addNotes(notes);
}

pres.addSection({ title: "Les critères du jury" });
critere("C1", "Pertinence et ancrage africain", 10,
  "Un professeur, 80 copies : la note arrive, l'analyse jamais",
  ["Feuille-réponse photocopiable, lue par la webcam du PC de l'école", "Fiches papier pour les élèves sans ordinateur", "Devoirs et interrogations présentés comme les devoirs de nos lycées", "Exemples et prénoms locaux : Awa, Koffi, Mariam, mangues, pagne"],
  "80", "copies d'un coup : le scénario « classe de 80 » de la console de crise tient", "synthetique",
  "Insister : ce n'est pas une appli pensée ailleurs et traduite. Le papier reste au centre, parce que c'est la réalité de nos classes.");
critere("C2", "Innovation scientifique et technologique", 15,
  "Un correcteur de QCM donne la note. Il ne dit jamais pourquoi",
  ["Graphe des notions du CE2 à la 6e : Relais remonte de l'erreur visible à la notion de base qui manque", "Chaque mauvaise réponse proposée correspond à une idée fausse précise, qui est nommée", "Un degré de certitude pour chaque diagnostic"],
  "74 %", "de vraies causes retrouvées avec le graphe, contre 42 % en regardant seulement les questions ratées (essai 3)", "synthetique",
  "Les correcteurs de QCM par caméra existent. Notre différence, c'est le diagnostic : on trouve la cause, pas seulement la faute.");
critere("C3", "Adaptation pédagogique et modélisation", 15,
  "Le même rattrapage pour tous tombe à côté pour la plupart",
  ["Un paquet par élève : ses séances de rattrapage se placent dans sa journée", "Réseaux et jeux bloqués tant que la séance n'est pas faite", "Un devoir d'entraînement fait pour lui, avec son corrigé", "Le contrôle suivant se compose sur les lacunes de la classe"],
  "55 %", "des lacunes corrigées, contre 26 % pour la révision collective classique (essai 7, 50 classes virtuelles de 80)", "simulation",
  "Dire clairement que c'est une simulation. Le protocole pour le vérifier en vrai est prêt : deux classes comparables, même contrôle.");
critere("C4", "Fiabilité et contextualisation de l'IA", 10,
  "Une IA qui devine peut inventer une note ou une explication fausse",
  ["Les questions sont calculées, pas inventées : la bonne réponse est juste par construction", "Réponse peu lisible : elle est signalée au professeur, jamais devinée", "« Piste à vérifier » quand le diagnostic hésite", "Le professeur garde la main et peut corriger le diagnostic"],
  "0 faute", "sur 20 000 questions et 3 000 devoirs, vérifiés par un second calcul indépendant (essais 4 et 6)", "synthetique",
  "Les décisions importantes restent au professeur, comme le demande le cahier des charges.");
critere("C5", "Architecture et qualité du prototype", 10,
  "Des outils éparpillés, que personne n'installe dans une école",
  ["Une seule application Windows : l'espace élève et la page Classe du professeur", "Le correcteur Python tourne sur le même PC, préparé en un clic", "Une version téléphone (Android, iPhone)", "Des données en JSON ouvert, lisibles par d'autres outils"],
  "1,3 M", "de vérifications automatiques à chaque fabrication, 0 échec", "mesure",
  "Montrer qu'on maîtrise le code : tests automatiques, historique Git, journal de suivi déclaré.");
critere("C6", "Souveraineté numérique et hors connexion", 12,
  "2 h d'Internet par jour, et un fournisseur d'IA qui peut disparaître",
  ["Tout tourne sur le PC de l'école : aucune API, aucun compte, aucun abonnement", "Paquets de 5 Ko par clé USB ou Bluetooth, ou sur papier", "Formats ouverts : on peut changer d'outil sans perdre les données", "Internet sert une seule fois, à l'installation"],
  "0 F", "d'abonnement. Scénario « Internet coupé et IA du fournisseur en panne » : tout continue", "mesure",
  "C'est notre point le plus fort : il n'y a rien à couper.");
critere("C7", "Inclusion et équité algorithmique", 10,
  "Un élève ne doit pas être pénalisé pour son crayon ou son équipement",
  ["La lecture s'adapte à l'encre : crayon pâle ou stylo foncé", "En cas de doute, la réponse va au professeur au lieu d'être devinée", "Fiches papier pour ceux qui n'ont pas d'ordinateur", "Langue africaine : pas encore faite, c'est la prochaine étape"],
  "0", "réponse fausse non signalée : crayon pâle 620/620, stylo foncé 660/660 (essai de biais)", "synthetique",
  "Être honnête sur la langue africaine : c'est une limite, on la dit nous-mêmes.");
critere("C8", "Rigueur scientifique et faisabilité économique", 8,
  "Promettre est facile. Le jury veut une hypothèse testée et un coût",
  ["Hypothèse : cibler la vraie cause corrige plus de lacunes, à temps égal", "Comparée à la méthode classique, avec 4 réglages des hypothèses", "Chaque chiffre dit s'il est mesuré, simulé ou projeté", "Coût du logiciel nul : on utilise le PC et la webcam déjà là"],
  "2,1×", "plus de lacunes corrigées que la révision collective, et Relais en tête dans les 4 réglages essayés", "simulation",
  "Le protocole terrain est dans le rapport d'essais. Le coût par élève et par mois est dans le dossier.");
critere("C9", "Démonstration et défense des choix", 10,
  "Une démonstration qui plante, et tout le travail est perdu",
  ["7 minutes dans une seule fenêtre : caméra, page Classe, « Voir comme l'élève », rattrapage dans sa journée, devoir", "Une console de crise prête pour le test surprise", "Une vidéo de secours si le matériel lâche"],
  "7/7", "scénarios de crise qui tiennent : Internet coupé, coupure de courant, classe de 80, biais…", "synthetique",
  "Enchaîner directement sur la démonstration en direct.");

// ---------- Les 7 scénarios du cahier des charges
pres.addSection({ title: "Mise à l'épreuve" });
s = pres.addSlide({ masterName: "CONTENU", sectionTitle: "Mise à l'épreuve" });
texte(s, "Les 7 scénarios critiques du cahier des charges", { x: 0.5, y: 0.35, w: 9, h: 0.6, fontSize: 28, bold: true, color: HEX.encre, fontFace: "Cambria" });
const etat = { ok: ["Tient", HEX.vert, HEX.vertClair], partiel: ["Partiel", HEX.ambre, HEX.ambreClair], non: ["À faire", HEX.terre, HEX.terreClair] };
const scen = [
  ["1. Isolement : 10 PC, 2 h d'Internet", "Tout hors ligne ; un seul PC de professeur suffit ; fiches papier", "ok"],
  ["2. Classe de 80 élèves", "Correction à la caméra, un paquet et un devoir par élève", "ok"],
  ["3. Langue africaine", "Pas encore : glossaire bilingue validé par un enseignant, à faire", "non"],
  ["4. Fournisseur d'IA indisponible", "Aucune IA en ligne : rien ne s'arrête", "ok"],
  ["5. Biais, explication erronée", "Test crayon pâle / stylo, doute signalé, professeur qui corrige", "ok"],
  ["6. Pannes simultanées", "Reprise après coupure, import sans doublon ; conflits à plusieurs : partiel", "partiel"],
  ["7. Un million d'élèves, budget -80 %", "Pas de serveur à payer : le coût suit le nombre de PC, pas d'élèves", "ok"],
];
const lignes = [[{ text: "Scénario", options: { bold: true, color: "FFFFFF", fill: { color: HEX.indigo } } }, { text: "Réponse de Relais", options: { bold: true, color: "FFFFFF", fill: { color: HEX.indigo } } }, { text: "État", options: { bold: true, color: "FFFFFF", fill: { color: HEX.indigo }, align: "center" } }]];
scen.forEach(([a, b, e]) => lignes.push([{ text: a, options: { bold: true } }, { text: b }, { text: etat[e][0], options: { bold: true, color: etat[e][1], fill: { color: etat[e][2] }, align: "center" } }]));
s.addTable(lignes, { x: 0.5, y: 1.1, w: 9, colW: [3.0, 4.9, 1.1], fontSize: 12, fontFace: "Calibri", color: HEX.encre, fill: { color: "FFFFFF" }, border: { type: "solid", pt: 0.75, color: "E4DBCD" }, rowH: 0.47, valign: "middle", margin: 0.06 });
s.addNotes("Pendant les 4 minutes du test surprise, on lance le scénario demandé depuis la page Classe, bouton Console de crise.");

// ---------- Limites
s = pres.addSlide({ masterName: "CONTENU", sectionTitle: "Mise à l'épreuve" });
texte(s, "Ce qu'on ne prétend pas encore", { x: 0.5, y: 0.35, w: 9, h: 0.6, fontSize: 30, bold: true, color: HEX.encre, fontFace: "Cambria" });
const limites = [["Données synthétiques", "Tous nos chiffres viennent d'élèves inventés. Prochaine étape : 10 vraies copies, puis deux classes comparées."], ["Langue africaine", "Pas encore prise en charge. Il faut un glossaire validé par un enseignant, pas une traduction automatique."], ["Relecture pédagogique", "Les explications de rattrapage doivent être relues par un professeur de mathématiques."], ["Une matière", "Les fractions en 6e. Le moteur est général ; le contenu des autres matières reste à écrire."]];
limites.forEach(([t, d], i) => {
  const x = 0.5 + (i % 2) * 4.6, y = 1.2 + Math.floor(i / 2) * 1.85;
  s.addShape(pres.shapes.ROUNDED_RECTANGLE, { x, y, w: 4.4, h: 1.65, fill: { color: "FFFFFF" }, rectRadius: 0.12, shadow: ombre(), line: { color: "FFFFFF" }, objectName: "limite" + i });
  texte(s, t, { x: x + 0.25, y: y + 0.18, w: 3.9, h: 0.4, fontSize: 17, bold: true, color: HEX.terre, fontFace: "Cambria" });
  texte(s, d, { x: x + 0.25, y: y + 0.62, w: 3.9, h: 0.95, fontSize: 13, color: HEX.encre, valign: "top" });
});
s.addNotes("Le jury valorise la reconnaissance des limites. Le dire avant qu'on nous le demande.");

// ---------- Conclusion
pres.addSection({ title: "Conclusion" });
s = pres.addSlide({ masterName: "SOMBRE", sectionTitle: "Conclusion" });
s.addImage({ path: LOGO, x: 0.7, y: 0.8, w: 0.9, h: 0.9, objectName: "logo" });
texte(s, "La note dit qui a raté. Relais dit pourquoi, et rend à chaque élève le rattrapage qu'il lui faut.", { x: 0.7, y: 1.95, w: 8.6, h: 1.3, fontSize: 28, bold: true, color: "F3EEE6", fontFace: "Cambria" });
texte(s, "Sans Internet · sans abonnement · sur le matériel de l'école", { x: 0.7, y: 3.4, w: 8.6, h: 0.4, fontSize: 18, color: HEX.brique, italic: true, fontFace: "Cambria" });
texte(s, "Place à la démonstration.", { x: 0.7, y: 4.5, w: 8.6, h: 0.4, fontSize: 16, color: "A9ABBB" });
s.addNotes("Transition vers la démonstration en direct : ouvrir Dabord-Relais, page Classe.");

(async () => {
  await pres.writeFile({ fileName: SORTIE });
  await applyTheme(SORTIE, THEME);
  console.log("OK " + SORTIE);
})();
