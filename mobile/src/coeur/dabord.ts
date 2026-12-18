// Le cœur de Dabord, repris de dabord/src/Coeur.cs (branche main), qui a été écrit
// sans dépendance à Windows pour pouvoir être repris sur Android.
// Mêmes tâches, mêmes dates, même ordre « d'abord », même programme de la semaine.
// Ce qui ne concerne que Windows (blocage des sites et des programmes) n'est pas repris.

export interface Tache {
  id: string;
  titre: string;
  /** aaaa-mm-jj */
  pour: string;
  minutes: number;
  /** Minutes déjà travaillées. */
  faites: number;
  finie: boolean;
  finieLe: string;
  /** Tâches reçues de la correction des copies (vides pour une tâche écrite par l'élève). */
  cle: string;
  /** « rattrapage » ou « revision ». */
  origine: string;
  notion: string;
  explication: string;
  exercice: string;
}

export interface Cours {
  nom: string;
  type: string;
  prof: string;
  salle: string;
  /** Vide : toutes les semaines ; sinon ce jour-là seulement. */
  date: string;
  /** 1 = lundi … 7 = dimanche */
  jour: number;
  /** Minutes depuis minuit. */
  debut: number;
  fin: number;
}

export interface Interet {
  nom: string;
  minutesParSemaine: number;
}

export interface Reglages {
  debutJour: number;
  finJour: number;
  /** Minutes d'étude proposées par jour, au plus. */
  etudeMax: number;
  seance: number;
}

export const REGLAGES: Reglages = { debutJour: 7 * 60, finJour: 22 * 60, etudeMax: 180, seance: 45 };

export function nouvelleTache(t: Partial<Tache> & { titre: string; pour: string }): Tache {
  return {
    id: Math.random().toString(16).slice(2) + Date.now().toString(16),
    minutes: 30,
    faites: 0,
    finie: false,
    finieLe: '',
    cle: '',
    origine: '',
    notion: '',
    explication: '',
    exercice: '',
    ...t,
  };
}

/** Minutes qui restent (au moins 10, comme Dabord). */
export const reste = (t: Tache) => Math.max(10, t.minutes - t.faites);

// ---------- Temps

const MOIS = ['janvier', 'février', 'mars', 'avril', 'mai', 'juin', 'juillet', 'août', 'septembre', 'octobre', 'novembre', 'décembre'];
/** Index 1 = lundi … 7 = dimanche, comme Temps.Jours. */
export const JOURS = ['', 'lundi', 'mardi', 'mercredi', 'jeudi', 'vendredi', 'samedi', 'dimanche'];
export const JOURS_COURTS = ['', 'lun', 'mar', 'mer', 'jeu', 'ven', 'sam', 'dim'];

export const majuscule = (s: string) => (s ? s[0].toUpperCase() + s.slice(1) : s);

export function cle(d: Date): string {
  const p = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}`;
}

/** Le jour d'une clé aaaa-mm-jj, à minuit ; null si la clé est illisible (« sans date »). */
export function jour(c: string): Date | null {
  const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(c ?? '');
  if (!m) return null;
  const d = new Date(Number(m[1]), Number(m[2]) - 1, Number(m[3]));
  return d.getMonth() === Number(m[2]) - 1 ? d : null;
}

export function minuit(d: Date): Date {
  return new Date(d.getFullYear(), d.getMonth(), d.getDate());
}

export function plusJours(d: Date, n: number): Date {
  return new Date(d.getFullYear(), d.getMonth(), d.getDate() + n);
}

/** Écart en jours entre deux dates (b - a), sans souci d'heure d'été. */
export function ecart(a: Date, b: Date): number {
  return Math.round((minuit(b).getTime() - minuit(a).getTime()) / 86400000);
}

/** 1 = lundi … 7 = dimanche */
export const numero = (d: Date) => (d.getDay() === 0 ? 7 : d.getDay());

export const heure = (min: number) => `${Math.floor(min / 60)}h${String(min % 60).padStart(2, '0')}`;

export function duree(min: number): string {
  if (min < 60) return `${min} min`;
  return `${Math.floor(min / 60)} h${min % 60 === 0 ? '' : ' ' + String(min % 60).padStart(2, '0')}`;
}

/** « lundi 14 décembre » */
export const dateLongue = (d: Date) => `${JOURS[numero(d)]} ${d.getDate()} ${MOIS[d.getMonth()]}`;
/** « 22 décembre » */
export const jourMois = (d: Date) => `${d.getDate()} ${MOIS[d.getMonth()]}`;

/** Comme Temps.Quand : « en retard d'un jour », « aujourd'hui », « demain », « vendredi », « 22 décembre ». */
export function quand(c: string, m: Date): string {
  const j = jour(c);
  if (!j) return 'sans date';
  const n = ecart(m, j);
  if (n < -1) return `en retard de ${-n} jours`;
  if (n === -1) return 'en retard d’un jour';
  if (n === 0) return 'aujourd’hui';
  if (n === 1) return 'demain';
  return n < 7 ? JOURS[numero(j)] : jourMois(j);
}

// ---------- Ce qu'il faut faire

const dateDe = (t: Tache) => jour(t.pour)?.getTime() ?? Number.MAX_SAFE_INTEGER;

/** Les tâches à finir aujourd'hui, retards compris, les plus anciennes d'abord (Donnees.AFaire). */
export function aFaire(taches: Tache[], m: Date): Tache[] {
  const auj = minuit(m).getTime();
  return taches
    .filter((t) => !t.finie && dateDe(t) <= auj)
    .sort((a, b) => dateDe(a) - dateDe(b) || a.minutes - b.minutes);
}

/** Les tâches des jours suivants, dans l'ordre des dates. */
export function ensuite(taches: Tache[], m: Date): Tache[] {
  const auj = minuit(m).getTime();
  return taches.filter((t) => !t.finie && dateDe(t) > auj).sort((a, b) => dateDe(a) - dateDe(b) || a.minutes - b.minutes);
}

// ---------- Le programme des 7 prochains jours (Programme.Faire)

export interface Creneau {
  jour: Date;
  debut: number;
  fin: number;
  type: 'cours' | 'etude' | 'passion';
  nom: string;
  salle: string;
  detail: string;
  tacheId: string;
}

const SOUFFLE = 10;
const TRAJET = 20;
const REPAS = [
  [12 * 60 + 30, 13 * 60 + 15],
  [19 * 60 + 30, 20 * 60 + 15],
];

function coursLe(c: Cours, j: Date) {
  return c.date ? c.date === cle(j) : c.jour === numero(j);
}

function retirer(libre: number[][], a: number, b: number) {
  for (let i = libre.length - 1; i >= 0; i--) {
    const z = libre[i];
    if (b <= z[0] || a >= z[1]) continue;
    libre.splice(i, 1);
    if (b < z[1]) libre.splice(i, 0, [b, z[1]]);
    if (a > z[0]) libre.splice(i, 0, [z[0], a]);
  }
}

/** Réserve la première place assez grande (ou la dernière), avec un souffle autour. */
function prendre(libre: number[][], voulu: number, mini: number, finDeJournee: boolean, apres = 0): number[] | null {
  let zones = libre.map((z) => [Math.max(z[0], apres), z[1]]);
  zones = finDeJournee ? [...zones].sort((a, b) => b[1] - a[1]) : [...zones].sort((a, b) => a[0] - b[0]);
  const zone = zones.find((z) => z[1] - z[0] >= voulu) ?? zones.find((z) => z[1] - z[0] >= mini);
  if (!zone) return null;
  const d = Math.min(voulu, zone[1] - zone[0]);
  const debut = finDeJournee ? zone[1] - d : zone[0];
  retirer(libre, debut - SOUFFLE, debut + d + SOUFFLE);
  return [debut, debut + d];
}

export function programme(
  taches: Tache[],
  m: Date,
  cours: Cours[] = [],
  interets: Interet[] = [],
  r: Reglages = REGLAGES,
): { creneaux: Creneau[]; alertes: string[] } {
  const creneaux: Creneau[] = [];
  const alertes: string[] = [];
  const jours = Array.from({ length: 7 }, (_, i) => plusJours(m, i));
  const libre = new Map<number, number[][]>();
  const etude = new Map<number, number>();
  const k = (d: Date) => minuit(d).getTime();

  for (const j of jours) {
    const l = [[r.debutJour, r.finJour]];
    for (const c of cours.filter((c) => coursLe(c, j)).sort((a, b) => a.debut - b.debut)) {
      creneaux.push({ jour: j, debut: c.debut, fin: c.fin, type: 'cours', nom: c.nom, salle: c.salle, detail: [c.type, c.salle].filter(Boolean).join(', '), tacheId: '' });
      retirer(l, c.debut - TRAJET, c.fin + TRAJET);
    }
    for (const [a, b] of REPAS) retirer(l, a, b);
    if (k(j) === k(m)) retirer(l, 0, Math.floor((m.getHours() * 60 + m.getMinutes() + 4) / 5) * 5);
    libre.set(k(j), l);
    etude.set(k(j), 0);
  }

  const ordre = taches.filter((t) => !t.finie).sort((a, b) => dateDe(a) - dateDe(b) || reste(b) - reste(a));
  for (const t of ordre) {
    let r2 = reste(t);
    const d = jour(t.pour);
    const limite = !d || d < minuit(m) ? minuit(m) : d;
    // Un rattrapage ou une révision espacée se fait LE jour prévu : l'espacement est ce qui fait retenir.
    const aSonJour = t.origine === 'rattrapage' || t.origine === 'revision';
    for (const j of jours.filter((j) => k(j) <= k(limite) && (!aSonJour || k(j) === k(limite)))) {
      while (r2 > 0 && (etude.get(k(j))! < r.etudeMax || k(j) === k(limite))) {
        const voulu = Math.min(r2, r.seance);
        const place = prendre(libre.get(k(j))!, voulu, Math.min(voulu, 20), false);
        if (!place) break;
        const dur = place[1] - place[0];
        creneaux.push({ jour: j, debut: place[0], fin: place[1], type: 'etude', nom: t.titre, salle: '', detail: '', tacheId: t.id });
        etude.set(k(j), etude.get(k(j))! + dur);
        r2 -= dur;
      }
    }
    if (r2 > 0 && k(limite) <= k(jours[6])) alertes.push(`Il manque ${duree(r2)} pour finir « ${t.titre} » à temps. Commence plus tôt ou réduis autre chose.`);
  }

  // Chaque passion revient sur des jours différents, plutôt en fin de journée.
  let decalage = 0;
  for (const i of interets.filter((i) => i.minutesParSemaine > 0)) {
    const seance = i.minutesParSemaine >= 60 ? 60 : i.minutesParSemaine;
    const nombre = Math.ceil(i.minutesParSemaine / seance);
    let placees = 0;
    const pas = Math.max(1, Math.floor(7 / Math.min(7, nombre)));
    const ordreJ = [...new Set([...Array.from({ length: 7 }, (_, x) => (decalage + x * pas) % 7), 0, 1, 2, 3, 4, 5, 6])];
    for (let tour = 0; tour < 2 && placees < nombre; tour++)
      for (const x of ordreJ) {
        if (placees >= nombre) break;
        const voulu = Math.min(seance, i.minutesParSemaine - placees * seance);
        const place = prendre(libre.get(k(jours[x]))!, voulu, voulu, true);
        if (!place) continue;
        creneaux.push({ jour: jours[x], debut: place[0], fin: place[1], type: 'passion', nom: i.nom, salle: '', detail: '', tacheId: '' });
        placees++;
      }
    if (placees < nombre) alertes.push(`Pas assez de temps libre pour tout ton temps de ${i.nom} cette semaine.`);
    decalage++;
  }

  creneaux.sort((a, b) => k(a.jour) - k(b.jour) || a.debut - b.debut);
  return { creneaux, alertes };
}
