# Journal de DeepSeek

Tenu par DeepSeek (dans OpenCode). Règles : voir `AGENTS.md` à la racine. Zone : `mobile/`.

Pour chaque travail : date, ce qui est **ajouté**, **modifié**, **retiré**, et ce qui a été vérifié (ou pas).

## Journal

### 15/12/2026 — I1 : identité « Relais » et mode sombre (contrainte E3)

Objectif : remplir E3 sur l'application mobile — identité originale, logo propre,
mode clair et sombre, interface responsive, aucun modèle d'interface préconçu.
Fiche de décision : `docs/STRATEGIE-100.md`, entrée **I1**.

**Ajouté**

- `mobile/src/coeur/theme.ts` — logique du choix d'apparence (pure, testable) :
  Auto suit le téléphone, Clair/Sombre forcent, une préférence abîmée revient à Auto.
- `mobile/src/theme.tsx` — les deux palettes (clair et sombre), le fournisseur de
  thème et le choix gardé dans le stockage (clé `relais.apparence`).
- `mobile/src/composants/Logo.tsx` — le logo en vectoriel (`react-native-svg`, déjà présent).
- `mobile/tools/logo.py` — fabrique toutes les images depuis le même dessin (Pillow, gratuit).
- `mobile/assets/logo-relais.svg` — source vectorielle du logo.
- Images refaites : `icon.png`, `logo-relais.png`, `splash-icon.png`,
  `android-icon-background.png`, `android-icon-foreground.png`,
  `android-icon-monochrome.png`, `favicon.png`.
- `mobile/tests/theme.test.ts` — 3 tests du choix d'apparence.
- `mobile/DESIGN-RELAIS.md` — les règles de l'identité : nom, logo, couleurs,
  contrastes mesurés, typographie, espace, responsive, ce qui est vérifié ou pas.

**Modifié**

- `mobile/src/ui.tsx` — réécrit : palette dynamique (`useUi`), `Page` qui se
  centre et s'élargit sur tablette, `Duo` (deux cartes côte à côte), `ChoixApparence`.
- Tous les écrans (`src/app/_layout.tsx`, `index.tsx`, `enseignant/*`, `eleve/*`)
  et `src/composants/VueDiagnostic.tsx` : plus aucune couleur en dur, ils lisent la palette.
- `mobile/app.json` — `userInterfaceStyle: "automatic"`, fond de l'icône adaptative
  indigo, écran de démarrage indigo (clair et sombre).
- `mobile/.gitignore` — ajout de `/web-dist/` (export web de test, pas à versionner).
- Dépendances ajoutées avec `expo install` (versions compatibles SDK 58) :
  `expo-system-ui` (mode sombre Android), `expo-splash-screen` (écran de démarrage),
  `react-native-web` (uniquement pour vérifier l'interface dans un navigateur).

**Retiré**

- L'ancienne palette verte fixe de `ui.tsx` et l'apparence claire imposée.
- Les images par défaut d'Expo (remplacées par les nôtres).

**Vérifié**

- `npm test` : 8/8 (dont les 3 tests du thème).
- `npx tsc --noEmit` : aucune erreur.
- `npx expo-doctor` : 20/20.
- Export web lancé dans un navigateur : accueil (clair et sombre), choix gardé
  après rechargement, liste des évaluations, écran de classe, saisie d'une copie
  (007), détail avec QR code et diagnostic. Aucune erreur dans la console.
- Mise en page large (deux colonnes, contenu centré) : vérifiée en abaissant le
  seuil de 720 px dans une **copie de test** de l'export, puis la copie a été
  supprimée.
- Contrastes calculés, texte normal au-dessus de 4,5 (WCAG 2.2 AA) dans les deux modes.

**Pas vérifié**

- Rendu sur un vrai Android et un vrai iPhone (Expo Go affiche son icône, pas la nôtre).
- Icônes et écran de démarrage natifs après `expo prebuild` : le dossier `android/`
  est généré et ignoré par Git, on ne le modifie pas à la main.
- Plein soleil, police du téléphone à 200 %, rotation paysage sur un vrai appareil.

**À faire par l'équipe (hors de ma zone)**

- Reprendre les couleurs et le logo dans **Dabord** et dans le **correcteur**
  (`mobile/assets/logo-relais.png`, palette de `mobile/DESIGN-RELAIS.md`).
  Tant que ce n'est pas fait, E3 n'est remplie qu'à moitié.
- Fusionner la branche `deepseek` dans `main` quand la partie mobile est validée.

**Note honnête sur le score** : une contrainte éliminatoire ne rapporte pas de
point. Le score reste estimé à 58/100 ; c'est le risque d'élimination qui baisse.
