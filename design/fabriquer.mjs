// Fabrique tout ce qui vient de l'identité Relais, à partir de deux fichiers sources :
//   logo.svg      le logo, dessiné pour le projet
//   couleurs.json la palette claire et sombre
// Sorties : icônes de l'app mobile, logo pour le correcteur et les documents,
// mobile/src/couleurs.ts, polices copiées, et un contrôle des contrastes (WCAG).
// Lancer : node fabriquer.mjs   (échoue si un contraste est insuffisant)
import { Resvg } from '@resvg/resvg-js';
import { copyFileSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const ici = dirname(fileURLToPath(import.meta.url));
const racine = join(ici, '..');
const couleurs = JSON.parse(readFileSync(join(ici, 'couleurs.json'), 'utf8'));
const L = couleurs.logo;
const traits = readFileSync(join(ici, 'logo.svg'), 'utf8').match(/<g[\s\S]*<\/g>/)[0];
const polices = ['AtkinsonHyperlegible-Regular.ttf', 'AtkinsonHyperlegible-Bold.ttf'].map((f) => join(ici, 'polices', f));

// ---------- contrastes (WCAG 2.2)
function lum(hex) {
  const c = [1, 3, 5].map((i) => parseInt(hex.slice(i, i + 2), 16) / 255).map((v) => (v <= 0.04045 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4));
  return 0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2];
}
const ratio = (a, b) => { const [x, y] = [lum(a), lum(b)].sort((p, q) => q - p); return (x + 0.05) / (y + 0.05); };
const paires = [
  ['texte', 'fond', 4.5], ['texte', 'carte', 4.5], ['doux', 'fond', 4.5], ['doux', 'carte', 4.5],
  ['surAccent', 'accent', 4.5], ['accent', 'carte', 4.5], ['accent', 'accentClair', 4.5], ['marque', 'carte', 4.5],
  ['ok', 'okClair', 4.5], ['moyen', 'moyenClair', 4.5], ['alerte', 'alerteClair', 4.5], ['alerte', 'carte', 4.5],
  ['marque', 'marqueClair', 4.5],
];
const rapport = {};
let echec = false;
for (const mode of ['clair', 'sombre']) {
  rapport[mode] = paires.map(([a, b, min]) => {
    const r = ratio(couleurs[mode][a], couleurs[mode][b]);
    if (r < min) echec = true;
    return { texte: a, fond: b, ratio: Math.round(r * 100) / 100, minimum: min, ok: r >= min };
  });
}
rapport.logo = { 'sable sur indigo': Math.round(ratio(L.sable, L.indigo) * 100) / 100, 'terre sur indigo': Math.round(ratio(L.terre, L.indigo) * 100) / 100 };
if (rapport.logo['terre sur indigo'] < 3 || rapport.logo['sable sur indigo'] < 3) echec = true; // élément graphique : 3:1 minimum (WCAG 1.4.11)
writeFileSync(join(ici, 'contrastes.json'), JSON.stringify(rapport, null, 2));

// ---------- images
function png(svg, largeur) {
  return new Resvg(svg, { fitTo: { mode: 'width', value: largeur }, font: { fontFiles: polices, loadSystemFonts: false, defaultFontFamily: 'Atkinson Hyperlegible' } }).render().asPng();
}
// Le logo dans un carré de 512, mis à l'échelle s autour du centre.
const marque = (s, couleurR = L.sable, couleurTemoin = L.terre) =>
  `<g transform="translate(256 256) scale(${s}) translate(-256 -256)">${traits.replaceAll(L.sable, couleurR).replaceAll(L.terre, couleurTemoin)}</g>`;
const svg = (contenu, fond = '') => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 512 512">${fond}${contenu}</svg>`;
const carre = `<rect width="512" height="512" fill="${L.indigo}"/>`;
const tuile = `<rect width="512" height="512" rx="112" fill="${L.indigo}"/>`;

const sorties = {
  // App mobile (chemins attendus par app.json)
  'mobile/assets/icon.png': [svg(marque(0.92), carre), 1024],
  'mobile/assets/android-icon-foreground.png': [svg(marque(0.62)), 1024],
  'mobile/assets/android-icon-background.png': [svg('', carre), 1024],
  'mobile/assets/android-icon-monochrome.png': [svg(marque(0.62, '#FFFFFF', '#FFFFFF')), 1024],
  'mobile/assets/splash-icon.png': [svg(marque(0.9), tuile), 1024],
  'mobile/assets/favicon.png': [svg(marque(0.95), tuile), 48],
  // Logo seul, pour les documents et le correcteur
  'design/sorties/logo-tuile.png': [svg(marque(0.92), tuile), 512],
  'design/sorties/logo-noir.png': [svg(marque(0.92, '#000000', '#000000')), 512],
};
for (const [chemin, [contenu, taille]] of Object.entries(sorties)) {
  const f = join(racine, chemin);
  mkdirSync(dirname(f), { recursive: true });
  writeFileSync(f, png(contenu, taille));
}
// Logo + nom, clair et sombre (documents, présentation)
for (const [nom, fond, texte] of [['clair', couleurs.clair.fond, couleurs.clair.texte], ['sombre', couleurs.sombre.fond, couleurs.sombre.texte]]) {
  const s = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1400 512"><rect width="1400" height="512" fill="${fond}"/>
    <g transform="translate(40 56) scale(0.78)"><rect width="512" height="512" rx="112" fill="${L.indigo}"/>${marque(0.92)}</g>
    <text x="500" y="318" font-family="Atkinson Hyperlegible" font-weight="700" font-size="200" fill="${texte}">relais</text>
    <circle cx="1068" cy="302" r="22" fill="${L.terre}"/></svg>`;
  writeFileSync(join(racine, `design/sorties/logo-nom-${nom}.png`), png(s, 1400));
}

// ---------- palette pour l'app mobile et polices
const ts = `// Fichier fabriqué par design/fabriquer.mjs depuis design/couleurs.json : ne pas modifier à la main.
export const PALETTES = ${JSON.stringify({ clair: couleurs.clair, sombre: couleurs.sombre }, null, 2)} as const;
export const LOGO = ${JSON.stringify(L)} as const;
export type Palette = { [K in keyof (typeof PALETTES)['clair']]: string };
`;
writeFileSync(join(racine, 'mobile/src/couleurs.ts'), ts);
mkdirSync(join(racine, 'mobile/assets/polices'), { recursive: true });
for (const f of polices) copyFileSync(f, join(racine, 'mobile/assets/polices', f.split(/[\\/]/).pop()));
copyFileSync(join(ici, 'polices', 'OFL.txt'), join(racine, 'mobile/assets/polices/OFL.txt'));

for (const mode of ['clair', 'sombre']) {
  console.log(`Contrastes ${mode} :`);
  for (const r of rapport[mode]) console.log(`  ${r.ok ? 'ok   ' : 'TROP BAS'} ${r.texte} sur ${r.fond} : ${r.ratio}`);
}
console.log('Logo :', rapport.logo);
console.log(`${Object.keys(sorties).length + 2} images fabriquées.`);
if (echec) { console.error('Un contraste est sous le minimum WCAG AA.'); process.exit(1); }
