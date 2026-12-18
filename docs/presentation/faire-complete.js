// Fabrique docs/PRESENTATION-COMPLETE.pptx
// node faire-complete.js <dossier du skill pptx> <sortie.pptx> <dossier des images>
const path = require("path"), fs = require("fs");
const pptxgen = require("pptxgenjs"), JSZip = require("jszip");
const [SKILL, SORTIE, IMG] = process.argv.slice(2);
const { applyTheme } = require(path.join(SKILL, "scripts", "apply_theme.js"));

const THEME = { name: "Relais", headFontFace: "Cambria", bodyFontFace: "Calibri", colors: {
  dk1: "1B1E2B", lt1: "FFFFFF", dk2: "565A6B", lt2: "EEF0FA", accent1: "2E3A8C", accent2: "A23F21", accent3: "1D7347",
  accent4: "865600", accent5: "C9CFEE", accent6: "F8E2D8", hlink: "2E3A8C", folHlink: "565A6B" } };
const pres = new pptxgen();
pres.layout = "LAYOUT_WIDE";
pres.title = "Relais-Dabord : présentation complète";
pres.author = "Équipe Relais-Dabord";
pres.theme = { headFontFace: "Cambria", bodyFontFace: "Calibri" };
const C = pres.SchemeColor, R = pres.shapes;
const ENCRE = C.text1, GRIS = C.text2, BLANC = C.background1, PALE = C.background2, INDIGO = C.accent1, TERRE = C.accent2, VERT = C.accent3, AMBRE = C.accent4, LAVANDE = C.accent5, ROSE = C.accent6;

pres.defineSlideMaster({ title: "SOMBRE", background: { color: INDIGO }, objects: [
  { placeholder: { options: { name: "title", type: "title", x: 0.9, y: 2.3, w: 11.5, h: 1.5, fontSize: 42, bold: true, color: BLANC, align: "left", valign: "middle", margin: 0 }, text: "" } },
  { placeholder: { options: { name: "sous", type: "body", x: 0.9, y: 4.0, w: 10.6, h: 1.2, fontSize: 20, color: BLANC, align: "left", valign: "top", margin: 0 }, text: "" } } ] });
pres.defineSlideMaster({ title: "CONTENU", background: { color: BLANC }, objects: [
  { placeholder: { options: { name: "critere", type: "body", x: 0.6, y: 0.38, w: 12.1, h: 0.32, fontSize: 14, bold: true, color: TERRE, align: "left", valign: "middle", margin: 0 }, text: "" } },
  { placeholder: { options: { name: "title", type: "title", x: 0.6, y: 0.72, w: 12.1, h: 0.75, fontSize: 32, bold: true, color: INDIGO, align: "left", valign: "middle", margin: 0 }, text: "" } },
  { text: { text: "Relais-Dabord · NAWEIL Hackathon 2026", options: { x: 0.6, y: 7.03, w: 6, h: 0.25, fontSize: 10, color: GRIS, margin: 0 } } } ],
  slideNumber: { x: 12.1, y: 7.03, w: 0.63, h: 0.25, fontSize: 10, color: GRIS, align: "right", margin: 0 } });

const S1 = "Les problèmes", S2 = "Notre réponse", S3 = "Critère par critère", S4 = "Bilan";
let section = S1;
const nouvelle = (critere, titre, notes) => {
  const s = pres.addSlide({ masterName: "CONTENU", sectionTitle: section });
  s.addText(critere, { placeholder: "critere" }); s.addText(titre, { placeholder: "title" }); s.addNotes(notes); return s;
};
const T = (s, t, o) => s.addText(t, Object.assign({ isTextBox: true, margin: 0, color: ENCRE, fontSize: 16, valign: "top", align: "left" }, o));
const boite = (s, x, y, w, h, color, nom, o) => s.addShape(R.ROUNDED_RECTANGLE, Object.assign({ x, y, w, h, fill: { color }, line: { color, width: 0.75 }, rectRadius: 0.1, objectName: nom }, o));
const rond = (s, n, x, y, d, color) => s.addText(String(n), { shape: R.OVAL, x, y, w: d, h: d, fill: { color: color || TERRE }, color: BLANC, bold: true, fontSize: d > 0.6 ? 22 : 15, align: "center", valign: "middle", margin: 0, objectName: "Problème " + n });
const fleche = (s, x1, y1, x2, y2) => s.addShape(R.LINE, { x: Math.min(x1, x2), y: Math.min(y1, y2), w: Math.abs(x2 - x1), h: Math.abs(y2 - y1), flipV: (y2 < y1) !== (x2 < x1), flipH: false, line: { color: GRIS, width: 1.75, [x2 < x1 ? "beginArrowType" : "endArrowType"]: "triangle" }, objectName: "Flèche" });
const cel = (t, o) => ({ text: t, options: o || {} });
const tableau = (s, entetes, lignes, o) => s.addTable([entetes.map((t) => cel(t, { bold: true, color: BLANC, fill: { color: INDIGO } }))].concat(
  lignes.map((l, i) => l.map((c) => typeof c === "string" ? cel(c, { fill: { color: i % 2 ? PALE : BLANC } }) : cel(c.text, Object.assign({ fill: { color: i % 2 ? PALE : BLANC } }, c.options))))),
  Object.assign({ fontSize: 14, color: ENCRE, valign: "middle", margin: [0.04, 0.1, 0.04, 0.1], border: { type: "none" } }, o));
const etat = (t) => ({ text: t, options: { bold: true, color: t.startsWith("Tient") ? VERT : AMBRE } });
const image = (s, f, x, y, w, h, alt) => { boite(s, x - 0.06, y - 0.06, w + 0.12, h + 0.12, LAVANDE, "Cadre", { rectRadius: 0.06 }); s.addImage({ path: path.join(IMG, f), x, y, w, h, altText: alt, objectName: "Image : " + alt }); };
const texteGraphe = { catAxisLabelFontFace: "+mn-lt", valAxisLabelFontFace: "+mn-lt", dataLabelFontFace: "+mn-lt", legendFontFace: "+mn-lt", titleFontFace: "+mn-lt", catAxisLabelColor: ENCRE, dataLabelColor: ENCRE, legendColor: ENCRE, titleColor: ENCRE, catAxisLabelFontSize: 14, dataLabelFontSize: 14, legendFontSize: 14, titleFontSize: 14, valAxisHidden: true, valGridLine: { style: "none" }, catGridLine: { style: "none" } };

// La colonne de gauche, pareille pour chaque critère : problème, algorithme, code, preuve.
function gauche(s, pb, algo, code, chiffre, preuve) {
  rond(s, pb[0], 0.6, 1.8, 0.5);
  T(s, pb[1], { x: 1.28, y: 1.74, w: 5.0, h: 0.66, valign: "middle", italic: true });
  T(s, "L'algorithme", { x: 0.6, y: 2.62, w: 5.7, h: 0.3, bold: true, color: INDIGO });
  T(s, algo.map((t, i) => ({ text: t, options: { bullet: { type: "number" }, paraSpaceAfter: 5, breakLine: i < algo.length - 1 } })), { x: 0.6, y: 2.95, w: 5.7, h: 1.72, fontSize: 15 });
  boite(s, 0.6, 4.72, 5.7, 0.8, PALE, "Cadre du code");
  T(s, [{ text: "Dans le code", options: { bold: true, fontSize: 12, color: GRIS, breakLine: true } }, { text: code, options: { fontFace: "Courier New", fontSize: 12, bold: true, color: INDIGO } }], { x: 0.78, y: 4.75, w: 5.4, h: 0.74, valign: "middle" });
  T(s, chiffre, { x: 0.6, y: 5.72, w: 2.1, h: 0.95, fontSize: 36, bold: true, color: TERRE, fontFace: "+mj-lt", valign: "middle" });
  T(s, preuve, { x: 2.75, y: 5.72, w: 3.6, h: 0.95, fontSize: 14, valign: "middle" });
}

// ==================== 1. Les problèmes
pres.addSection({ title: S1 });
let s = pres.addSlide({ masterName: "SOMBRE", sectionTitle: S1 });
s.addImage({ path: path.join(IMG, "logo.png"), x: 0.9, y: 0.85, w: 1.1, h: 1.1, altText: "Logo Relais", objectName: "Logo" });
s.addText("Chaque erreur a une cause.\nRelais la retrouve", { placeholder: "title" });
s.addText("Les problèmes précis de nos classes, notre réponse,\nles algorithmes et le code, critère par critère.", { placeholder: "sous" });
T(s, "Relais-Dabord · NAWEIL Hackathon · 19 décembre 2026\nÉquipe Relais-Dabord, étudiants MIAGE, Université Félix Houphouët-Boigny (Abidjan)", { x: 0.9, y: 6.2, w: 11, h: 0.65, fontSize: 14, color: LAVANDE });
s.addNotes("Bonjour. Nous sommes l'équipe Relais-Dabord. Nous allons d'abord poser des problèmes précis, puis montrer comment chacun est résolu : l'algorithme, l'endroit dans le code, et la preuve.\n\nPour la soutenance : ce support complet dure environ 30 minutes. Pour les 4 minutes de présentation, lancer Diaporama > Diaporama personnalisé > « Soutenance 4 min » (6 diapositives).");

s = nouvelle("Le problème de départ", "14 sur 20, et personne ne voit ce qui le bloque", "Voici un élève de 6e, inventé pour la démonstration. 14 sur 20, c'est une bonne note. Le professeur passe à la copie suivante. Pourtant cet élève a fait 6 erreurs, et 5 d'entre elles s'expliquent par une seule notion de CM2 : les fractions égales. S'il révise l'addition de fractions, il perd son temps. Il faut remonter d'un cran. C'est tout le sujet de notre projet.");
T(s, "Ce que voit le professeur", { x: 0.6, y: 1.8, w: 4.6, h: 0.35, bold: true, color: GRIS });
T(s, "14/20", { x: 0.6, y: 2.1, w: 4.6, h: 0.95, fontSize: 60, bold: true, color: INDIGO, fontFace: "+mj-lt", valign: "middle" });
T(s, "Une bonne note, et six erreurs en additions, en décimaux et en comparaisons.", { x: 0.6, y: 3.1, w: 4.5, h: 0.75 });
T(s, "Ce que la copie ne dit pas", { x: 0.6, y: 4.2, w: 4.6, h: 0.35, bold: true, color: GRIS });
T(s, "Cinq de ces erreurs s'expliquent par une seule lacune : les fractions égales, vues au CM2.", { x: 0.6, y: 4.55, w: 4.5, h: 1.1, fontSize: 20, bold: true, color: TERRE });
T(s, "Élève inventé de notre classe de démonstration (élève 001, 6e B).", { x: 0.6, y: 6.3, w: 4.5, h: 0.5, fontSize: 12, color: GRIS });
image(s, "chemin.png", 5.75, 1.95, 6.95, 3.6, "Le chemin des notions de l'élève, du CE2 à la 6e, bloqué sur les fractions égales");
T(s, "Le chemin de ses notions dans l'application : tout s'arrête à « Fractions égales ».", { x: 5.75, y: 5.75, w: 6.95, h: 0.35, fontSize: 14, color: GRIS });

s = nouvelle("Les problèmes précis, 1 à 3", "En classe, la note cache trois problèmes", "Premier problème : le temps. Avec 80 copies et 2 minutes par copie, il faut 2 h 40 pour un seul contrôle. Les 2 minutes sont notre hypothèse, à vérifier avec des enseignants. Deuxième problème : même corrigée, la copie montre l'erreur, pas la cause. Troisième problème : sans cette information, le professeur fait la même révision pour toute la classe.");
[["1", "Le temps", "2 h 40", "pour corriger 80 copies, à 2 minutes chacune. Il ne reste plus de temps pour analyser.", "Durée par copie : notre hypothèse"],
 ["2", "La cause invisible", "2 classes", "plus tôt : c'est là que peut se trouver la lacune qui explique l'erreur d'aujourd'hui.", "Exemple : erreur en 6e, lacune du CM1"],
 ["3", "Le même rattrapage", "80 élèves", "revoient la même leçon, alors que chacun bloque sur une notion différente.", "Effectif du cahier des charges"]].forEach(([n, t, g, d, src], i) => {
  const x = 0.6 + i * 4.15;
  boite(s, x, 1.85, 3.8, 4.6, PALE, "Carte " + n); rond(s, n, x + 0.3, 2.15, 0.65);
  T(s, t, { x: x + 1.12, y: 2.15, w: 2.5, h: 0.65, fontSize: 19, bold: true, valign: "middle" });
  T(s, g, { x: x + 0.3, y: 3.1, w: 3.3, h: 0.85, fontSize: 40, bold: true, color: INDIGO, fontFace: "+mj-lt", valign: "middle" });
  T(s, d, { x: x + 0.3, y: 4.05, w: 3.25, h: 1.5, fontSize: 17 });
  T(s, src, { x: x + 0.3, y: 5.9, w: 3.25, h: 0.3, fontSize: 12, color: GRIS });
});

s = nouvelle("Les problèmes précis, 4 à 7", "Autour de la classe, quatre problèmes de plus", "Quatrième problème : même avec un bon rattrapage, l'élève est seul à la maison face aux réseaux et aux jeux. Cinquième : le cahier des charges parle d'une école avec 10 ordinateurs pour 300 élèves et 2 heures d'Internet par jour. Sixième : une IA en ligne peut inventer une réponse, ou s'arrêter si le fournisseur coupe. Septième : un élève peut perdre des points à cause de son crayon, de la langue ou de son équipement, et personne ne s'en rend compte.");
[["4", "L'élève seul face à ses distractions", "À la maison, les réseaux et les jeux passent avant la révision. Le décrochage se voit trop tard."],
 ["5", "Presque pas d'Internet ni d'ordinateurs", "10 ordinateurs pour 300 élèves et 2 heures d'Internet par jour (scénario 1 du cahier des charges)."],
 ["6", "Une IA qui invente ou qui disparaît", "Une réponse fausse bien écrite trompe l'élève. Et si le fournisseur s'arrête, tout s'arrête."],
 ["7", "Des élèves pénalisés sans le savoir", "Un crayon trop pâle, une langue mal comprise, pas d'appareil à la maison : l'outil peut être injuste."]].forEach(([n, t, d], i) => {
  const x = 0.6 + (i % 2) * 6.2, y = 1.85 + Math.floor(i / 2) * 2.4;
  boite(s, x, y, 5.9, 2.1, PALE, "Carte " + n); rond(s, n, x + 0.3, y + 0.3, 0.65);
  T(s, t, { x: x + 1.2, y: y + 0.3, w: 4.45, h: 0.65, fontSize: 19, bold: true, valign: "middle" });
  T(s, d, { x: x + 1.2, y: y + 1.0, w: 4.45, h: 0.95 });
});

s = nouvelle("Notre question", "Sept problèmes, une réponse pour chacun", "Voici notre question : comment trouver la vraie cause des erreurs de chaque élève, et lui donner le bon rattrapage, avec le matériel de l'école et sans Internet ? Ce tableau est le plan de la suite. Chaque problème a sa réponse, et chaque réponse correspond à un critère du jury.");
T(s, "Comment trouver la vraie cause des erreurs de chaque élève et lui donner le bon rattrapage, avec le matériel de l'école et sans Internet ?", { x: 0.6, y: 1.6, w: 12.1, h: 0.7, fontSize: 18, italic: true, valign: "middle" });
tableau(s, ["", "Problème", "Notre réponse", "Critère du jury"], [
  ["1", "Le temps", "L'IA lit les copies écrites à la main, le professeur valide", "Ancrage africain"],
  ["2", "La cause invisible", "Un diagnostic qui remonte le graphe des notions", "Innovation"],
  ["3", "Le même rattrapage", "Un plan par élève, placé dans sa semaine", "Adaptation pédagogique"],
  ["4", "L'élève seul", "Distractions bloquées, flamme, alerte de décrochage", "Adaptation pédagogique"],
  ["5", "Ni Internet ni ordinateurs", "Tout se calcule sur un PC ; envoi local ou papier", "Architecture, souveraineté"],
  ["6", "Une IA qui invente ou disparaît", "Questions calculées, certitude affichée, professeur qui décide", "Fiabilité"],
  ["7", "Des élèves pénalisés", "Lecture adaptée à l'encre, fiche papier, message en dioula", "Inclusion et équité"]],
  { x: 0.6, y: 2.5, w: 12.1, colW: [0.5, 3.3, 5.6, 2.7], rowH: 0.5, fontSize: 15 });

// ==================== 2. Notre réponse
section = S2; pres.addSection({ title: S2 });
s = nouvelle("Notre solution", "Une seule chaîne, de la feuille au rattrapage", "La solution tient en quatre verbes. Lire : une IA locale lit les photos des copies. Comprendre : le diagnostic cherche la vraie cause. Rendre : chaque élève reçoit son paquet. Relancer : le contrôle suivant est composé sur les lacunes de la classe, et la boucle recommence. Sous chaque étape, le fichier du code qui la fait.");
[["Lire", "La caméra prend les copies écrites à la main, l'IA les lit, le professeur valide.", "camera_copies.py\ncopies.py", "note et réponses"],
 ["Comprendre", "Le diagnostic cherche la notion qui explique les erreurs.", "diagnostic.py", "vraie cause et certitude"],
 ["Rendre", "Chaque élève reçoit son plan : réseau local, QR, Bluetooth, clé USB ou papier.", "paquet.py\nEnvoi.cs", "séances dans sa semaine"],
 ["Relancer", "Devoirs corrigés et contrôle suivant sont faits sur les lacunes.", "devoirs.py\nprochain_controle.py", "nouveau sujet"]].forEach(([t, d, c, r], i) => {
  const x = 0.6 + i * 3.1;
  boite(s, x, 1.85, 2.75, 3.75, i === 1 ? ROSE : PALE, "Étape " + t);
  T(s, t, { x: x + 0.22, y: 2.05, w: 2.4, h: 0.5, fontSize: 24, bold: true, color: i === 1 ? TERRE : INDIGO, fontFace: "+mj-lt" });
  T(s, d, { x: x + 0.22, y: 2.65, w: 2.35, h: 1.4 });
  T(s, c, { x: x + 0.22, y: 4.15, w: 2.45, h: 0.5, fontSize: 12, bold: true, fontFace: "Courier New", color: ENCRE });
  T(s, "→ " + r, { x: x + 0.22, y: 4.9, w: 2.35, h: 0.5, fontSize: 14, color: GRIS });
  if (i < 3) fleche(s, x + 2.79, 3.7, x + 3.06, 3.7);
});
s.addShape(R.LINE, { x: 1.97, y: 5.6, w: 0, h: 0.5, line: { color: GRIS, width: 1.75, beginArrowType: "triangle" }, objectName: "Retour 1" });
s.addShape(R.LINE, { x: 1.97, y: 6.1, w: 9.3, h: 0, line: { color: GRIS, width: 1.75 }, objectName: "Retour 2" });
s.addShape(R.LINE, { x: 11.27, y: 5.6, w: 0, h: 0.5, line: { color: GRIS, width: 1.75 }, objectName: "Retour 3" });
T(s, "Le devoir suivant est lu à son tour : le profil de l'élève se met à jour", { x: 2.6, y: 6.22, w: 8.1, h: 0.35, fontSize: 15, align: "center", color: GRIS });

s = nouvelle("Comment nous avons avancé", "Dabord existait, Relais a été construit autour", "Nous le déclarons clairement : Dabord existait avant le hackathon. C'est une application de Regal pour organiser son travail et bloquer les distractions. Tout le reste a été ajouté : la lecture des copies, le diagnostic, les paquets, la page Classe, les devoirs, l'envoi, la console de crise, la version Android. Nous avons utilisé deux IA pour écrire le code, Claude et DeepSeek, et c'est noté dans le journal. En route, nos propres essais ont trouvé des défauts, que nous avons corrigés.");
boite(s, 0.6, 1.85, 3.0, 4.75, ROSE, "Avant");
T(s, "Avant", { x: 0.85, y: 2.05, w: 2.5, h: 0.4, fontSize: 20, bold: true, color: TERRE, fontFace: "+mj-lt" });
T(s, "Dabord 0.7, application de Regal", { x: 0.85, y: 2.5, w: 2.55, h: 0.6, bold: true });
T(s, ["Tâches et emploi du temps", "Blocage des distractions", "Mode concentration"].map((t, i) => ({ text: t, options: { bullet: true, paraSpaceAfter: 6, breakLine: i < 2 } })), { x: 0.85, y: 3.2, w: 2.55, h: 1.8, fontSize: 15 });
T(s, "Outils déclarés : Claude et DeepSeek pour écrire le code", { x: 0.85, y: 5.55, w: 2.5, h: 0.8, fontSize: 14, color: GRIS });
[["15 déc.", "Le cœur de Relais", "Lecture des copies à la caméra, diagnostic, paquets élèves, contrôle suivant, console de crise"],
 ["16 déc.", "Une seule application", "Page Classe dans Dabord, devoirs avec corrigé, essai de trois IA de vision sur le PC"],
 ["17 déc.", "Le professeur et l'élève", "Avis du professeur, éditeur, envoi rapide, dioula, flamme, décrochage, sujet de Terminale"],
 ["18 déc.", "Finir et vérifier", "Copies écrites à la main lues par l'IA, version Android fabriquée, documents"]].forEach(([d, t, x], i) => {
  const y = 1.85 + i * 0.93;
  s.addText(d, { shape: R.ROUNDED_RECTANGLE, rectRadius: 0.08, x: 4.0, y: y + 0.06, w: 1.15, h: 0.45, fill: { color: INDIGO }, color: BLANC, bold: true, fontSize: 15, align: "center", valign: "middle", margin: 0, objectName: "Date " + d });
  T(s, [{ text: t, options: { bold: true, breakLine: true, fontSize: 16 } }, { text: x, options: { fontSize: 14 } }], { x: 5.4, y, w: 7.3, h: 0.85 });
});
boite(s, 4.0, 5.65, 8.7, 0.95, PALE, "Défauts corrigés");
T(s, [{ text: "Nos essais ont trouvé nos défauts. ", options: { bold: true, color: INDIGO } }, { text: "Crayon pâle mal lu, 226 questions ambiguës sur 2 000, rattrapage de fractions envoyé en Terminale : trouvés, puis corrigés." }], { x: 4.2, y: 5.7, w: 8.3, h: 0.85, fontSize: 15, valign: "middle" });

// ==================== 3. Critères
section = S3; pres.addSection({ title: S3 });
s = nouvelle("Pertinence et ancrage africain · 10 points", "Le professeur garde son devoir, l'IA lit les copies", "Problème 1, le temps. Le professeur ne change rien à son devoir : pas de QCM. Il donne ses questions et ses bonnes réponses une fois, puis montre les copies à la caméra : chaque page est prise toute seule quand elle ne bouge plus. Une IA gratuite lit l'écriture sur le PC, sans Internet. Elle recopie seulement : c'est notre programme qui compare au corrigé, et le professeur valide chaque copie avec la photo à côté. Comptez environ une minute par copie : le PC travaille pendant que le professeur fait autre chose. À dire nous-mêmes : essai sur 9 copies fabriquées avec des polices manuscrites, pas encore sur de vraies copies d'élèves. Avec une caméra simulée : 53 réponses sur 54 en 1080p, 47 sur 54 en 720p, et chaque mauvaise lecture est signalée. Les réponses longues (rédaction, démonstration) restent au professeur. La feuille à cocher existe toujours pour qui veut un QCM : 80 copies sur 80 en vidéo simulée.");
gauche(s, [1, "Corriger 80 copies prend des heures, et aucun professeur ne veut tout passer en QCM."],
  ["La caméra prend chaque copie, l'IA recopie ce qui est écrit", "Le programme retrouve la réponse finale et la compare au corrigé", "Un doute, ou une réponse fausse inconnue : le professeur tranche"],
  "lecteur_ia.py  Moteur.lire()\ncopies.py      passages(), juger()", "53 / 54", "réponses bien lues, caméra 1080p simulée (47 en 720p) ; aucune erreur cachée ; 47 s par copie");
image(s, "copies.png", 6.95, 1.9, 5.75, 3.53, "La copie d'un élève à gauche, ce que l'IA a lu à droite");
T(s, "La photo à gauche, la lecture de l'IA à droite : le professeur valide.", { x: 6.95, y: 5.8, w: 5.75, h: 0.35, fontSize: 14, color: GRIS });
T(s, "Une webcam, un PC de l'école, aucun papier spécial.", { x: 6.95, y: 6.25, w: 5.75, h: 0.4, fontSize: 15, bold: true, color: INDIGO });

s = nouvelle("Innovation scientifique et technologique · 15 points", "Remonter de l'erreur à la notion qui manque", "Problème 2, la cause invisible. C'est notre innovation. Les correcteurs de QCM existent déjà ; ils donnent une note. Nous, nous cherchons pourquoi. Les notions sont reliées par un graphe. Si les fractions égales manquent, alors simplifier, les décimaux et l'addition deviennent fragiles. Le programme essaie chaque explication possible, et garde celle qui colle le mieux aux réponses. Sous 50 % de certitude, il écrit « piste à vérifier ».");
gauche(s, [2, "La copie montre l'erreur, jamais la lacune qui l'a causée."],
  ["Une hypothèse par notion : « c'est elle qui manque »", "Calculer la probabilité des réponses : juste à 90 % si la notion est solide, à 25 % si elle est fragile", "Garder la plus probable, avec sa certitude"],
  "diagnostic.py\ndiagnostiquer()", "74 %", "de vraies causes retrouvées, contre 42 % en regardant seulement les erreurs (élèves fabriqués)");
const G = { N1: ["Parts égales", 6.85, 3.35], N2: ["Lire", 8.35, 3.35], N3: ["Même dénom.", 8.35, 2.2], N4: ["Même num.", 9.85, 2.85], N8: ["Additionner", 9.85, 3.95], N7: ["D'une quantité", 8.35, 4.6], N5: ["Fractions égales", 9.85, 1.75], N6: ["Simplifier", 11.45, 1.75], N10: ["Décimaux", 11.45, 2.65], N9: ["Dén. différents", 11.45, 3.95] };
[["N1", "N2"], ["N2", "N3"], ["N2", "N4"], ["N2", "N8"], ["N1", "N7"], ["N3", "N5"], ["N4", "N5"], ["N5", "N6"], ["N5", "N10"], ["N5", "N9"], ["N8", "N9"]].forEach(([a, b]) => {
  const A = G[a], B = G[b], w = 1.25, h = 0.62;
  if (A[1] === B[1]) return A[2] > B[2] ? fleche(s, A[1] + w / 2, A[2], B[1] + w / 2, B[2] + h + 0.03) : fleche(s, A[1] + w / 2, A[2] + h, B[1] + w / 2, B[2] - 0.03);
  fleche(s, A[1] + w, A[2] + h / 2, B[1] - 0.03, B[2] + h / 2);
});
Object.entries(G).forEach(([n, [t, x, y]]) => { const f = n === "N5", p = ["N6", "N10", "N9"].includes(n);
  s.addText(t, { shape: R.ROUNDED_RECTANGLE, rectRadius: 0.08, x, y, w: 1.25, h: 0.62, fill: { color: f ? TERRE : p ? ROSE : LAVANDE }, line: { color: f || p ? TERRE : INDIGO, width: 1 }, color: f ? BLANC : ENCRE, bold: f, fontSize: 12, align: "center", valign: "middle", margin: 2, objectName: "Notion " + n }); });
T(s, "Le graphe des fractions, du CE2 à la 6e. Si « Fractions égales » manque (en rouge), les trois notions en rose deviennent fragiles.", { x: 6.85, y: 5.45, w: 5.85, h: 0.6, fontSize: 14, color: GRIS });
T(s, "Même méthode pour la Terminale : 10 notions de la 2de à la Tle.", { x: 6.85, y: 6.2, w: 5.85, h: 0.4, fontSize: 15, bold: true, color: INDIGO });

s = nouvelle("Innovation : le calcul, à la main", "Pourquoi Relais répond « fractions égales »", "Reprenons l'élève du début. On compare les explications. Si aucune notion ne manquait, il faudrait 6 étourderies : très peu probable. Si les fractions égales manquent, une seule étourderie suffit, le reste s'explique. On multiplie les probabilités, on divise par le total, et on obtient 55 %. C'est 119 fois plus probable que l'absence de lacune. 55 %, ce n'est pas une certitude, et l'application l'affiche. Le calcul complet est dans le document ALGORITHMES.");
tableau(s, ["Explication essayée", "Calcul", "Résultat"], [
  ["Aucune lacune : 14 justes, 6 étourderies", { text: "0,30 × 0,90¹⁴ × 0,10⁶", options: {} }, "0,00000007"],
  ["« Même numérateur » manque", "0,07 × 0,90⁹ × 0,25⁵ × 0,75⁶", "0,0000047"],
  [{ text: "« Fractions égales » manque", options: { bold: true, color: TERRE } }, { text: "0,07 × 0,90¹¹ × 0,10 × 0,25³ × 0,75⁵", options: { bold: true, color: TERRE } }, { text: "0,0000081", options: { bold: true, color: TERRE } }]],
  { x: 0.6, y: 1.9, w: 6.5, colW: [2.5, 2.75, 1.25], rowH: [0.4, 0.7, 0.7, 0.7] });
T(s, "119 fois", { x: 0.6, y: 4.75, w: 2.6, h: 0.85, fontSize: 40, bold: true, color: TERRE, fontFace: "+mj-lt", valign: "middle" });
T(s, "plus probable que « aucune lacune ». Avec 55 % de certitude, la cause est affichée avec ce chiffre, et le professeur peut la changer.", { x: 3.3, y: 4.7, w: 3.8, h: 1.1, fontSize: 15, valign: "middle" });
T(s, "Réponses de l'élève 001, classe de démonstration. Toutes les notions liées sont comptées avec leur cause.", { x: 0.6, y: 6.2, w: 6.5, h: 0.5, fontSize: 12, color: GRIS });
s.addChart(pres.charts.BAR, [{ name: "Probabilité", labels: ["Fractions égales", "Même numérateur", "Nombre décimal", "Autres notions", "Aucune lacune"], values: [55.3, 32.0, 6.1, 6.1, 0.5] }],
  Object.assign({}, texteGraphe, { x: 7.5, y: 1.8, w: 5.2, h: 4.7, barDir: "bar", valAxisMinVal: 0, valAxisMaxVal: 70, catAxisOrientation: "maxMin", chartColors: [THEME.colors.accent1], showValue: true, dataLabelPosition: "outEnd", dataLabelFormatCode: '0.0" %"', showLegend: false, showTitle: true, title: "Probabilité de chaque explication", barGapWidthPct: 45, altText: "Probabilité de chaque explication : fractions égales 55,3 %" }));

s = nouvelle("Adaptation pédagogique et modélisation · 15 points", "Un rattrapage pour chacun, placé dans sa semaine", "Problème 3, le même rattrapage pour tous. Une fois la cause connue, le plan est automatique. On commence par la cause, puis deux autres notions au plus. Chaque notion est revue 2 jours après, puis 6 jours après, pour ne pas oublier. Ensuite Dabord place ces séances dans la semaine de l'élève, autour de ses cours et de ses repas. Si le paquet arrive en retard, tout glisse ensemble. Le chiffre vient d'une simulation, pas d'un essai réel.");
gauche(s, [3, "Toute la classe revoit la même leçon, alors que les lacunes sont différentes."],
  ["Commencer par la vraie cause, 3 notions au plus", "Revoir chaque notion 2 jours après, puis 6 jours après", "Placer les séances dans les trous de la semaine, autour des cours"],
  "paquet.py  taches()\nCoeur.cs   Programme.Faire()", "55 %", "des lacunes corrigées, contre 26 % avec une révision collective (simulation)");
T(s, "Le plan type d'un élève, en jours après le contrôle", { x: 6.95, y: 1.85, w: 5.75, h: 0.35, bold: true, color: INDIGO });
const jours = [1, 3, 5, 7, 9, 11], plan = [["La vraie cause", [1], [3, 7]], ["2e notion", [3], [5, 9]], ["3e notion", [5], [7, 11]]];
jours.forEach((j, i) => T(s, "J" + j, { x: 8.75 + i * 0.67, y: 2.35, w: 0.6, h: 0.3, fontSize: 14, bold: true, align: "center", color: GRIS }));
plan.forEach(([t, r, v], k) => { const y = 2.75 + k * 0.72;
  T(s, t, { x: 6.95, y, w: 1.75, h: 0.58, fontSize: 15, bold: k === 0, valign: "middle" });
  jours.forEach((j, i) => { const rr = r.includes(j), vv = v.includes(j); s.addShape(R.ROUNDED_RECTANGLE, { x: 8.75 + i * 0.67, y, w: 0.6, h: 0.58, rectRadius: 0.06, fill: { color: rr ? TERRE : vv ? LAVANDE : PALE }, line: { color: rr ? TERRE : vv ? LAVANDE : PALE, width: 0.75 }, objectName: rr ? "Rattrapage J" + j : vv ? "Révision J" + j : "Libre J" + j }); }); });
s.addShape(R.ROUNDED_RECTANGLE, { x: 8.75, y: 5.0, w: 0.26, h: 0.26, rectRadius: 0.04, fill: { color: TERRE }, line: { color: TERRE }, objectName: "Légende rattrapage" }); T(s, "rattrapage", { x: 9.1, y: 4.97, w: 1.3, h: 0.32, fontSize: 14, valign: "middle" });
s.addShape(R.ROUNDED_RECTANGLE, { x: 10.5, y: 5.0, w: 0.26, h: 0.26, rectRadius: 0.04, fill: { color: LAVANDE }, line: { color: LAVANDE }, objectName: "Légende révision" }); T(s, "révision, 10 min", { x: 10.85, y: 4.97, w: 1.8, h: 0.32, fontSize: 14, valign: "middle" });
T(s, "Chaque élève reçoit aussi un devoir noté sur 20, avec son corrigé. Le contrôle suivant pose plus de questions sur ce qui bloque le plus d'élèves.", { x: 6.95, y: 5.65, w: 5.75, h: 0.95, fontSize: 15 });

s = nouvelle("Adaptation pédagogique et modélisation, suite", "Donner envie de travailler, repérer le décrochage", "Problème 4, l'élève seul. Tant que le travail du jour n'est pas fini, les réseaux et les jeux sont bloqués ; une fois fini, ils s'ouvrent. La flamme compte les jours de travail et pardonne un jour par semaine, parce qu'une coupure de courant n'est pas une faute. Et trois signaux repèrent le décrochage : il en faut deux pour alerter. Limite : l'alerte reste sur le PC de l'élève, elle n'est pas envoyée au professeur, et les seuils sont à régler avec de vrais élèves.");
gauche(s, [4, "À la maison, les distractions gagnent, et personne ne voit l'élève décrocher."],
  ["Bloquer réseaux et jeux tant que le travail du jour n'est pas fini", "Compter les jours de travail, avec un jour pardonné par semaine", "Alerter si 2 signaux sur 3 : flamme éteinte, travail en chute, rattrapage en retard"],
  "Coeur.cs       Donnees.Bloque()\nMotivation.cs  Flamme, Decrochage", "2 sur 3", "signaux pour alerter. L'alerte reste chez l'élève ; les seuils sont à régler avec de vrais élèves");
image(s, "decrochage.png", 6.95, 1.9, 5.75, 3.86, "Écran de l'élève : On reprend doucement ? et ses trois signaux");
T(s, "L'écran de l'élève quand il décroche (données d'essai).", { x: 6.95, y: 5.95, w: 5.75, h: 0.35, fontSize: 14, color: GRIS });

s = nouvelle("Fiabilité et contextualisation de l'IA · 10 points", "Des questions calculées, un professeur qui décide", "Problème 6, une IA qui invente. Nos questions de fractions ne sont pas écrites par une IA : elles sont calculées. On tire deux nombres, on calcule la bonne réponse, et chaque mauvaise réponse correspond à une erreur connue. Donc si l'élève répond 11, on sait qu'il a ajouté au lieu de multiplier. Pour les autres sujets, les questions viennent de la banque du sujet, qu'un professeur doit relire. Et le professeur peut changer la cause trouvée : les deux avis sont gardés.");
gauche(s, [6, "Une IA peut écrire une réponse fausse avec beaucoup d'assurance."],
  ["Tirer les nombres, puis calculer la bonne réponse", "Fabriquer les mauvaises réponses à partir d'erreurs connues", "Laisser le professeur modifier la question, ou remplacer la cause"],
  "prochain_controle.py  q_N1() à q_N10()\navis.py  refaire_paquet()", "0 faute", "sur 20 000 questions de fractions, recalculées par un second programme");
boite(s, 6.95, 1.85, 5.75, 3.45, PALE, "Exemple de question");
T(s, "Complète : 2/3 = ?/12", { x: 7.2, y: 2.02, w: 5.2, h: 0.5, fontSize: 24, bold: true, color: INDIGO, fontFace: "+mj-lt" });
[["8", "Juste : 2 × 4", VERT], ["11", "A ajouté 9 en haut et en bas, au lieu de multiplier", TERRE], ["2", "N'a pas changé le numérateur", GRIS], ["10", "Réponse de remplissage", GRIS]].forEach(([r, t, c], i) => { const y = 2.72 + i * 0.62;
  s.addText(r, { shape: R.ROUNDED_RECTANGLE, rectRadius: 0.06, x: 7.2, y, w: 0.75, h: 0.48, fill: { color: c }, color: BLANC, bold: true, fontSize: 17, align: "center", valign: "middle", margin: 0, objectName: "Réponse " + r });
  T(s, t, { x: 8.15, y, w: 4.4, h: 0.48, fontSize: 15, valign: "middle" }); });
T(s, "Autres sujets : les questions viennent de la banque du sujet, à faire relire par un professeur.", { x: 6.95, y: 5.5, w: 5.75, h: 0.6, fontSize: 15 });
T(s, "Copie peu lisible : la réponse est signalée, jamais devinée.", { x: 6.95, y: 6.25, w: 5.75, h: 0.35, fontSize: 15, bold: true, color: INDIGO });

s = nouvelle("Architecture logicielle et qualité du prototype · 10 points", "Trois programmes qui s'échangent des fichiers", "L'architecture est simple. À gauche, le PC du professeur, avec deux programmes : l'application Dabord-Relais en C#, et le correcteur en Python. Ils s'échangent des fichiers ouverts, en JSON. Le PC de l'élève utilise la même application, avec un autre profil. Pour l'élève sans appareil, la fiche papier. La version Android est fabriquée, elle fait le même diagnostic sur 240 copies d'essai, mais elle n'a pas encore été essayée sur un vrai téléphone. La démonstration se fait sur PC.");
boite(s, 0.6, 1.85, 7.6, 3.55, PALE, "PC du professeur"); T(s, "PC du professeur", { x: 0.85, y: 1.97, w: 4, h: 0.35, bold: true });
const bloc = (x, y, w, h, c, t, d) => s.addText([{ text: t, options: { bold: true, fontSize: 17, breakLine: true } }, { text: d, options: { fontSize: 14 } }], { shape: R.ROUNDED_RECTANGLE, rectRadius: 0.08, x, y, w, h, fill: { color: c }, color: c === BLANC || c === LAVANDE ? ENCRE : BLANC, align: "center", valign: "middle", margin: 4, objectName: t });
bloc(0.85, 2.45, 3.1, 1.05, INDIGO, "Dabord-Relais", "C#, 8 100 lignes : écrans, envoi");
bloc(4.85, 2.45, 3.1, 1.05, TERRE, "Correcteur", "Python, 3 700 lignes : calculs");
bloc(0.85, 4.2, 7.1, 0.95, BLANC, "Fichiers JSON et PDF", "résultats, paquets, devoirs, contrôle suivant");
fleche(s, 3.99, 2.97, 4.81, 2.97); fleche(s, 2.4, 3.52, 2.4, 4.17); fleche(s, 6.4, 3.52, 6.4, 4.17);
[["PC de l'élève", "la même application"], ["Papier", "fiche à découper"], ["Téléphone Android", "TypeScript, à essayer en vrai"]].forEach(([t, d], i) => { const y = 1.85 + i * 1.23; bloc(9.6, y, 3.1, 1.08, LAVANDE, t, d); s.addShape(R.LINE, { x: 8.9, y: y + 0.54, w: 0.66, h: 0, line: { color: GRIS, width: 1.75, endArrowType: "triangle" }, objectName: "Vers " + t }); });
s.addShape(R.LINE, { x: 8.9, y: 2.39, w: 0, h: 2.46, line: { color: GRIS, width: 1.75 }, objectName: "Distribution" }); s.addShape(R.LINE, { x: 8.2, y: 4.67, w: 0.7, h: 0, line: { color: GRIS, width: 1.75 }, objectName: "Sortie" });
[["1 million", "de vérifications automatiques de Dabord, 0 échec"], ["240 copies", "diagnostiquées pareil sur PC et sur mobile"], ["1 fichier", "à ajouter pour un nouveau sujet, sans changer le diagnostic"]].forEach(([g, d], i) => { const x = 0.6 + i * 4.15;
  T(s, g, { x, y: 5.6, w: 3.8, h: 0.55, fontSize: 26, bold: true, color: TERRE, fontFace: "+mj-lt" }); T(s, d, { x, y: 6.15, w: 3.75, h: 0.55, fontSize: 14 }); });

s = nouvelle("Souveraineté numérique et hors connexion · 12 points", "Internet coupé, la classe continue", "Problème 5, ni Internet ni ordinateurs. Rien n'est en ligne : pas de serveur, pas de compte, pas de fournisseur d'IA. Internet sert une seule fois, pour installer Python et ses bibliothèques. Chaque copie validée est écrite tout de suite sur le disque : si le courant saute à la 18e copie, les 17 premières sont là au redémarrage. Limite à dire nous-mêmes : l'envoi sur le réseau local n'est pas chiffré.");
tableau(s, ["Ce qui tombe en panne", "Ce que fait Relais", "Dans le code"], [
  ["Internet, ou le fournisseur d'IA", "Rien ne change : aucun calcul ne s'en sert", "toute la chaîne"],
  ["Le courant, pendant la correction", "Chaque copie validée est déjà écrite ; on reprend au même endroit", "scanner.py, journal.jsonl"],
  ["Le courant, pendant une écriture", "On écrit à côté, puis on remplace : jamais un fichier à moitié", "ecrire_sur()"],
  ["L'envoi vers l'élève", "Un paquet coupé est refusé ; renvoyé, il ne crée pas de doublon", "Paquet.Importer()"],
  ["Le Wi-Fi de l'école", "Bluetooth, clé USB, code QR ou fiche papier", "Envoi.cs, paquet.py"]],
  { x: 0.6, y: 2.45, w: 12.1, colW: [3.5, 5.9, 2.7], rowH: 0.5, fontSize: 15 });
rond(s, 5, 0.6, 1.7, 0.5); T(s, "10 ordinateurs pour 300 élèves, et 2 heures d'Internet par jour.", { x: 1.28, y: 1.64, w: 10, h: 0.62, italic: true, valign: "middle" });
[["0", "tentative de connexion pendant l'essai réseau coupé"], ["17 / 17", "copies retrouvées après une coupure simulée"], ["6 Ko", "par élève : le paquet passe partout"]].forEach(([g, d], i) => { const x = 0.6 + i * 4.15;
  T(s, g, { x, y: 5.75, w: 1.55, h: 0.8, fontSize: 30, bold: true, color: TERRE, fontFace: "+mj-lt", valign: "middle" }); T(s, d, { x: x + 1.6, y: 5.75, w: 2.25, h: 0.8, fontSize: 14, valign: "middle" }); });

s = nouvelle("Inclusion et équité algorithmique · 10 points", "Un crayon pâle ne fait plus perdre de points", "Problème 7, les élèves pénalisés. Nous avons testé notre propre outil : les mêmes feuilles, au stylo foncé et au crayon pâle. Au premier essai, le crayon pâle donnait 17 réponses fausses sur 500, sans aucun signal. C'était un vrai biais. Nous avons changé l'algorithme : on mesure l'encre de l'élève sur son numéro, et on compare chaque rond à cette encre. Résultat, 0 erreur. Pour la langue, le message est en dioula, mais c'est un brouillon qu'un locuteur doit relire. Nous le disons à l'écran.");
gauche(s, [7, "L'outil peut être injuste sans que personne ne s'en aperçoive."],
  ["Mesurer l'encre de l'élève sur son numéro", "Diviser la noirceur de chaque rond par cette encre", "Deux ronds possibles : demander au professeur"],
  "lecture.py  _noirceur(), _choisir()\ncrise.py    s4_biais()", "17 → 0", "réponses fausses non signalées au crayon pâle (feuille à cocher) : biais trouvé, puis corrigé");
s.addChart(pres.charts.BAR, [{ name: "Crayon pâle", labels: ["Avant la correction", "Après la correction"], values: [3.4, 0] }, { name: "Stylo foncé", labels: ["Avant la correction", "Après la correction"], values: [0, 0] }],
  Object.assign({}, texteGraphe, { x: 6.85, y: 1.75, w: 5.9, h: 3.1, barDir: "col", chartColors: [TERRE, INDIGO], showValue: true, dataLabelPosition: "outEnd", dataLabelFormatCode: '0.0" %"', showLegend: true, legendPos: "b", showTitle: true, title: "Réponses fausses non signalées (images fabriquées)", valAxisMinVal: 0, valAxisMaxVal: 4, barGapWidthPct: 60, altText: "Erreurs non signalées avant et après la correction" }));
[["Sans appareil", "Une fiche papier avec le même plan, deux élèves par page"], ["En dioula", "Le message principal est traduit : brouillon à faire relire"], ["Entraide", "Un badge pour qui explique une notion, pas pour la note"]].forEach(([t, d], i) => { const y = 5.0 + i * 0.57;
  T(s, [{ text: t + " : ", options: { bold: true, color: INDIGO } }, { text: d }], { x: 6.95, y, w: 5.75, h: 0.5, fontSize: 14, valign: "middle" }); });

s = nouvelle("Rigueur scientifique et faisabilité économique · 8 points", "En simulation, viser la cause corrige plus de lacunes", "Notre hypothèse : à temps égal, viser la vraie cause corrige plus de lacunes. Nous avons comparé trois méthodes sur 50 classes virtuelles de 80 élèves, avec deux séances chacune. Relais corrige 55 % des lacunes, contre 26 % pour la révision collective. Nous avons aussi changé les hypothèses quatre fois, Relais reste devant. Mais c'est une simulation : les élèves virtuels suivent notre modèle. L'essai réel est écrit : deux classes comparables, même contrôle. Pour le coût : 270 francs par élève et par an, surtout des photocopies. Cela ne compte pas le PC, déjà là, ni la formation.");
s.addChart(pres.charts.BAR, [
  { name: "Révision collective", labels: ["Référence", "Élèves hors modèle", "Rattrapage indirect efficace", "Rattrapage moins efficace"], values: [26, 23, 45, 22] },
  { name: "Révision individuelle", labels: ["Référence", "Élèves hors modèle", "Rattrapage indirect efficace", "Rattrapage moins efficace"], values: [48, 37, 59, 35] },
  { name: "Relais", labels: ["Référence", "Élèves hors modèle", "Rattrapage indirect efficace", "Rattrapage moins efficace"], values: [55, 41, 61, 40] }],
  Object.assign({}, texteGraphe, { x: 0.5, y: 1.7, w: 7.9, h: 4.35, barDir: "col", barGrouping: "clustered", chartColors: [LAVANDE, INDIGO, TERRE], showValue: true, dataLabelPosition: "outEnd", dataLabelFormatCode: '0" %"', showLegend: true, legendPos: "b", showTitle: true, title: "Lacunes corrigées après deux séances (simulation)", barGapWidthPct: 50, altText: "Relais corrige 55 % des lacunes, contre 26 % en collectif et 48 % en individuel" }));
T(s, "50 classes virtuelles de 80 élèves. Ce n'est pas un résultat réel.", { x: 0.6, y: 6.2, w: 7.7, h: 0.35, fontSize: 14, color: GRIS });
boite(s, 8.75, 1.85, 3.95, 4.7, PALE, "Coût");
T(s, "Le coût, estimé", { x: 9.0, y: 2.05, w: 3.5, h: 0.4, fontSize: 18, bold: true, color: INDIGO });
T(s, "270 F CFA", { x: 9.0, y: 2.5, w: 3.5, h: 0.7, fontSize: 34, bold: true, color: TERRE, fontFace: "+mj-lt", valign: "middle" });
T(s, "par élève et par an, soit 23 F par mois. Surtout les feuilles-réponses et fiches photocopiées ; PC et formation non comptés.", { x: 9.0, y: 3.2, w: 3.5, h: 1.1, fontSize: 15 });
T(s, "Le même coût par élève à 1 000, 100 000 ou 1 million d'élèves : aucun serveur.", { x: 9.0, y: 4.35, w: 3.5, h: 0.85, fontSize: 15 });
T(s, "economie.py\nessais/essai_comparaison.py", { x: 9.0, y: 5.7, w: 3.6, h: 0.55, fontSize: 12, bold: true, fontFace: "Courier New", color: INDIGO });

s = nouvelle("Démonstration et défense des choix techniques · 10 points", "Sept minutes de démonstration, sans Internet", "Couper le Wi-Fi avant de commencer, et le montrer au jury. Suivre les six étapes dans l'ordre. Lecture des copies : lire toutes les copies AVANT la soutenance ; une copie déjà lue n'est pas relue. En direct, en ajouter une seule (environ 38 secondes) et parler pendant ce temps. Fermer les autres logiciels avant : l'IA a besoin de mémoire. Si la lecture échoue, passer directement à l'étape 2 avec la classe de démonstration, déjà corrigée. Garder la console de crise pour les 4 minutes de test surprise, et n'en lancer qu'un ou deux scénarios : certains prennent du temps.");
tableau(s, ["Temps", "Ce qu'on montre", "Problème"], [
  ["1 min 30", "Wi-Fi coupé : des copies manuscrites à la caméra, puis validées", "1 et 5"],
  ["1 min", "Page Classe : moyenne, vraies causes, idées fausses", "2"],
  ["45 s", "Le professeur change la cause d'un élève", "6"],
  ["1 min 30", "Côté élève : sa cause, son chemin, sa semaine, le blocage", "3 et 4"],
  ["1 min 15", "Un devoir avec son corrigé, puis le contrôle suivant", "3 et 6"],
  ["1 min", "Console de crise : le biais du crayon pâle", "7"]],
  { x: 0.6, y: 1.9, w: 7.2, colW: [1.25, 4.85, 1.1], rowH: 0.58, fontSize: 15 });
image(s, "crise.png", 8.25, 1.96, 4.45, 1.62, "La console de crise et ses sept pannes");
T(s, "La console rejoue sept pannes devant le jury.", { x: 8.25, y: 3.75, w: 4.45, h: 0.35, fontSize: 14, color: GRIS });
T(s, "7 / 7", { x: 8.25, y: 4.35, w: 1.7, h: 0.8, fontSize: 40, bold: true, color: TERRE, fontFace: "+mj-lt", valign: "middle" });
T(s, "pannes de la console tiennent, sur des données fabriquées", { x: 10.0, y: 4.35, w: 2.7, h: 0.8, fontSize: 14, valign: "middle" });
T(s, "Plan B : si la lecture échoue, des copies et une classe sont déjà corrigées.", { x: 0.6, y: 6.25, w: 7.2, h: 0.35, fontSize: 15, bold: true, color: INDIGO });

// ==================== 4. Bilan
section = S4; pres.addSection({ title: S4 });
s = nouvelle("Bilan", "Les sept scénarios du cahier des charges", "Voici les sept scénarios officiels, avec notre état honnête. Cinq tiennent. Deux sont partiels : la langue africaine, parce que notre dioula est un brouillon et qu'il ne couvre que le message principal ; et les pannes simultanées, parce que nous ne gérons pas encore deux personnes qui modifient la même donnée. À ne pas confondre avec les sept pannes de notre console de crise, qui tiennent toutes.");
tableau(s, ["Scénario officiel", "Notre réponse", "État"], [
  ["1. Isolement : 10 PC, 2 h d'Internet", "Un seul PC corrige ; tout est hors ligne ; fiches papier", etat("Tient")],
  ["2. Classe de 80 élèves très différents", "Une cause, un plan et un devoir par élève", etat("Tient")],
  ["3. Langue africaine", "Message principal en dioula, pas encore relu par un locuteur", etat("Partiel")],
  ["4. Fournisseur d'IA indisponible", "Aucun fournisseur : rien à remplacer", etat("Tient")],
  ["5. Biais ou explication fausse", "Biais du crayon trouvé et corrigé ; le professeur peut tout changer", etat("Tient")],
  ["6. Pannes simultanées", "Reprise et envoi sans doublon ; modifications à plusieurs non gérées", etat("Partiel")],
  ["7. Un million d'élèves, budget réduit de 80 %", "Pas de serveur ; mode cahier sans photocopie (estimation)", etat("Tient")]],
  { x: 0.6, y: 1.85, w: 12.1, colW: [4.3, 6.6, 1.2], rowH: 0.56, fontSize: 15 });

s = nouvelle("Bilan", "Retour sur nos sept problèmes", "On revient à l'introduction. Pour chaque problème : l'algorithme, le fichier, et ce que nous avons mesuré. Si le jury demande où se trouve une fonction, c'est cette diapositive qu'il faut afficher.");
tableau(s, ["", "Problème", "Algorithme", "Code", "Preuve (données fabriquées)"], [
  ["1", "Le temps", "IA qui lit, code qui compare", "copies.py, lecteur_ia.py", "53 réponses sur 54"],
  ["2", "La cause invisible", "Bayésien sur un graphe", "diagnostic.py", "74 % contre 42 %"],
  ["3", "Le même rattrapage", "Révisions espacées, placement", "paquet.py, Coeur.cs", "55 % contre 26 % (simulation)"],
  ["4", "L'élève seul", "Blocage, 2 signaux sur 3", "Moteur.cs, Motivation.cs", "Tests automatiques, 0 échec"],
  ["5", "Ni Internet ni ordinateurs", "Journal, écriture sûre", "scanner.py, Envoi.cs", "0 connexion, 17 sur 17"],
  ["6", "Une IA qui invente", "Questions calculées", "prochain_controle.py, avis.py", "0 faute sur 20 000"],
  ["7", "Des élèves pénalisés", "Encre de l'élève", "lecture.py, crise.py", "17 erreurs, puis 0"]],
  { x: 0.6, y: 1.85, w: 12.1, colW: [0.5, 2.7, 3.1, 2.9, 2.9], rowH: 0.56, fontSize: 14 });

s = nouvelle("Limites et perspectives", "Ce qui reste à prouver et à construire", "Nous préférons dire nos limites nous-mêmes. La plus importante : aucune vraie copie n'a encore été lue, et aucun vrai élève n'a utilisé l'outil. La suite est dans l'ordre : de vraies copies, une relecture par des professeurs, puis deux classes comparées.");
T(s, "Nos limites aujourd'hui", { x: 0.6, y: 1.85, w: 5.6, h: 0.4, fontSize: 20, bold: true, color: TERRE, fontFace: "+mj-lt" });
const lim = ["Tous nos chiffres viennent de données fabriquées", "Le modèle suppose une seule lacune d'origine par élève", "Copies manuscrites : réponses courtes seulement, moins d'une minute par copie ; pas encore de vraie copie lue", "Dioula et sujet de Terminale non relus", "Envoi local non chiffré, un élève par compte Windows", "Version Android jamais essayée sur un vrai téléphone"];
T(s, lim.map((t, i) => ({ text: t, options: { bullet: true, paraSpaceAfter: 9, breakLine: i < lim.length - 1 } })), { x: 0.6, y: 2.4, w: 5.6, h: 4.1 });
T(s, "La suite, dans l'ordre", { x: 6.95, y: 1.85, w: 5.75, h: 0.4, fontSize: 20, bold: true, color: INDIGO, fontFace: "+mj-lt" });
[["Lire de vraies copies", "Photos de copies d'élèves, avec l'accord de l'école"], ["Faire relire", "Un professeur de mathématiques et un locuteur du dioula"], ["Comparer deux classes", "Même contrôle, deux séances, une méthode par classe"], ["Ouvrir à d'autres écoles", "Envoi protégé, plusieurs élèves par PC, téléphone, autres matières"]].forEach(([t, d], i) => { const y = 2.4 + i * 1.05;
  s.addText(String(i + 1), { shape: R.OVAL, x: 6.95, y: y + 0.05, w: 0.55, h: 0.55, fill: { color: INDIGO }, color: BLANC, bold: true, fontSize: 16, align: "center", valign: "middle", margin: 0, objectName: "Étape " + (i + 1) });
  T(s, [{ text: t, options: { bold: true, fontSize: 17, breakLine: true } }, { text: d, options: { fontSize: 15 } }], { x: 7.75, y, w: 4.95, h: 0.9 }); });

s = pres.addSlide({ masterName: "SOMBRE", sectionTitle: S4 });
s.addImage({ path: path.join(IMG, "logo.png"), x: 0.9, y: 0.85, w: 1.1, h: 1.1, altText: "Logo Relais", objectName: "Logo" });
s.addText("La note dit qui a raté. Relais dit pourquoi", { placeholder: "title" });
s.addText("Et il rend à chaque élève le rattrapage qu'il lui faut, sans Internet, avec le matériel de l'école.", { placeholder: "sous" });
T(s, "Place à la démonstration. Merci.", { x: 0.9, y: 6.2, w: 11, h: 0.4, fontSize: 18, color: LAVANDE });
s.addNotes("Laisser cette phrase à l'écran pendant l'ouverture de Dabord-Relais.");

(async () => {
  await pres.writeFile({ fileName: SORTIE });
  await applyTheme(SORTIE, THEME);
  // Diaporama personnalisé « Soutenance 4 min » : les diapositives de la partie orale de 4 minutes.
  const z = await JSZip.loadAsync(fs.readFileSync(SORTIE)), f = "ppt/presentation.xml";
  let x = await z.file(f).async("string");
  const ids = [...x.matchAll(/<p:sldId [^>]*r:id="([^"]+)"/g)].map((m) => m[1]);
  const choix = [2, 3, 5, 6, 9, 14].map((n) => `<p:sld r:id="${ids[n - 1]}"/>`).join("");
  x = x.replace(/(<p:notesSz [^>]*\/>)/, `$1<p:custShowLst><p:custShow name="Soutenance 4 min" id="0"><p:sldLst>${choix}</p:sldLst></p:custShow></p:custShowLst>`);
  z.file(f, x);
  Object.keys(z.files).filter((k) => z.files[k].dir).forEach((k) => delete z.files[k]);
  fs.writeFileSync(SORTIE, await z.generateAsync({ type: "nodebuffer", compression: "DEFLATE" }));
  console.log(ids.length + " diapositives");
})();
