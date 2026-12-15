// Choix d'apparence : logique pure, sans téléphone, testée par node --test.
// « auto » suit le réglage du téléphone ; « clair » et « sombre » le forcent.

export type ChoixApparence = 'auto' | 'clair' | 'sombre';
export type Mode = 'clair' | 'sombre';

export const CHOIX_APPARENCE: ChoixApparence[] = ['auto', 'clair', 'sombre'];

export const LIBELLES_APPARENCE: Record<ChoixApparence, string> = {
  auto: 'Auto',
  clair: 'Clair',
  sombre: 'Sombre',
};

/** Le mode réellement affiché, à partir du choix et du réglage du téléphone. */
export function resoudreMode(choix: ChoixApparence, systeme: Mode | null | undefined): Mode {
  if (choix === 'clair' || choix === 'sombre') return choix;
  return systeme === 'sombre' ? 'sombre' : 'clair';
}

/** Nettoie une valeur lue sur le disque : tout ce qui n'est pas valide devient « auto ». */
export function choixValide(valeur: string | null | undefined): ChoixApparence {
  return valeur === 'clair' || valeur === 'sombre' || valeur === 'auto' ? valeur : 'auto';
}
