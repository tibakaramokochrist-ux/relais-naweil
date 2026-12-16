# Journal de DeepSeek

Tenu par DeepSeek (dans OpenCode). Règles : voir `AGENTS.md` à la racine. Zone : `mobile/` et, depuis le 16/12, `correcteur/` (chaîne de lecture des copies).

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

### 16/12/2026 — I16 : photo du sujet → corrigé validé → photo des copies → notes

Objectif : lire **n'importe quel sujet** et **n'importe quelle copie** écrits à la main,
sur le PC du professeur, sans Internet, et ne jamais deviner une réponse douteuse.
Fiche de décision : `docs/STRATEGIE-100.md`, entrée **I16**.

**Ajouté**

- `correcteur/lecteur_chaine.py` — la chaîne complète, en quatre commandes :
  - `sujet photo.jpg` : le modèle propose les questions et le corrigé dans un fichier JSON
    (`valide: false`), que le professeur relit et corrige ;
  - `valider sujet.json` : refuse un corrigé vide, un numéro en double ou une réponse « ? » ;
  - `copies sujet.json photos…` : lit chaque copie, calcule la note et écrit un JSON par copie ;
  - `autotest` : vérifie la comparaison et la lecture du JSON, sans téléphone ni modèle.
- `correcteur/essais/essai_chaine.py` — l'essai sur les images **synthétiques** de
  `essais/lecteur/` : transcription, réponses lues, note comparée à `verite.json`, temps.
- `correcteur/essais/resultats_chaine_essai.json` — les mesures des 6 copies, avec la
  transcription de chaque copie (trace) et l'avertissement « données synthétiques ».
- Les 28 images de `correcteur/essais/lecteur/` et `verite.json` sont reprises **telles quelles**
  de `main` (commit `1a7d7a4`) : elles servent à l'essai, elles ne sont pas modifiées.

**Modifié**

- `correcteur/lecteur_ia.py` — ajout de `args_serveur` (options du serveur, utilisé pour
  `--reasoning off`) et de `lire_texte` (une lecture sans image, pour relire une transcription).
  Le reste ne change pas ; les appels existants continuent de marcher.
- `docs/STRATEGIE-100.md` — I16, C2 (9 → 9,5), C4 (5 → 5,5), score 61 → 62.
- `docs/journal-deepseek.md` — cette entrée.

**Retiré** : rien.

**La méthode (et pourquoi elle a changé en cours de route)**

1. Le modèle photographie le sujet et propose le corrigé. Le professeur valide le fichier.
2. Pour chaque copie, **deux passages** : le modèle **transcrit** la copie ligne par ligne,
   puis il **relit le texte seul** pour ranger chaque réponse sous sa question. Le corrigé
   n'est jamais montré au modèle pendant la lecture.
3. La comparaison est faite par le calcul (`Fraction`), pas par le texte : `3/4 = 6/8 = 0,75`.
   Un rangement accepte `;`, `,`, `:` et même `=` (un `;` manuscrit est souvent transcrit `=`).
4. Une réponse vide, « ILLISIBLE », « ? », « 7 sur 8 » ou un rangement incomplet va
   **« à vérifier par le professeur »** : elle n'est jamais comptée juste ni devinée.

Le premier essai faisait tout en **un seul passage**. Le modèle a sauté une ligne de la copie
et renuméroté les réponses suivantes : les notes étaient **décalées en silence**. C'est
inacceptable pour un correcteur. Le deuxième passage sur le texte seul, avec une liste
qui doit contenir exactement une réponse par question, a corrigé le problème : si la liste
n'a pas le bon nombre d'éléments, tout va « à vérifier » au lieu d'être décalé.

Autre trouvaille : Gemma 4 E2B **réfléchit** avant de répondre. Sans `--reasoning off`,
la réflexion consommait les 1200 jetons et le JSON arrivait coupé (0 question lue au premier
essai). Avec l'option, la réponse est complète. Le code répare aussi un JSON coupé en
refermant les accolades, mais il ne devine jamais le contenu manquant.

**Vérifié**

- `python lecteur_chaine.py autotest` : **49/49** règles justes (comparaison par le calcul,
  JSON coupé, listes incomplètes, validation du corrigé : vide, « ? », numéro en double).
- Sujet `sujet-ouvert-scan.png` : **6 questions** trouvées dans l'ordre, corrigé juste
  (`7/8`, `1/2`, `2/3`, `3/10 ; 2/5 ; 1/2`, `9 mangues`, `0,75`), **37,7 s** de lecture,
  validé **sans aucune correction**. Les parties a) et b) sont bien séparées.
- 6 copies synthétiques (2 écritures × scan/photo, élèves A et B) :
  - **6/6 copies lues**, aucune panne ;
  - **5/6 notes exactement justes** (les 3 copies B valent 1/6, comme la vérité) ;
  - **33/36 questions d'accord** avec la vérité ;
  - médiane **26,9 s par copie** (min 24,8 s, max 28,8 s ; 19,9 s de chargement du modèle
    en plus), soit 183 s pour 6 copies ;
  - **2 questions « à vérifier »** (deux rangements incomplets sur des copies B) ;
  - **0 réponse fausse comptée juste** ;
  - **1 réponse juste comptée fausse** : sur la police `shadows`, `1/2` a été lu `1/3`.
    Le modèle était sûr ; sans une seconde lecture, la règle ne peut pas le détecter.
    C'est la limite honnête de cet essai (1 réponse sur 36).
- Copie **partiellement floue** (bas de l'image flouté, image fabriquée pour l'essai) :
  les 3 premières réponses sont lues, les 3 dernières sont `ILLISIBLE` et vont
  **« à vérifier »** ; aucune n'est inventée.
- Une image ratée n'arrête pas la classe : l'erreur est écrite dans le JSON de la copie
  et la boucle continue.

**Pas vérifié**

- De **vraies copies** d'élèves : l'essai porte sur des polices manuscrites synthétiques
  (`fabriquer_lecteur.py`), pas sur une vraie écriture. Les chiffres ci-dessus ne doivent
  pas être présentés comme une mesure sur de vraies copies (règle E1).
- Le **téléphone** : la chaîne tourne sur le PC (Vulkan, Intel Iris Xe). Le passage sur le
  processeur après panne de la puce graphique n'a pas été provoqué dans cet essai.
- Le **QCM** (sujet à 8 questions) : les copies synthétiques répondent au sujet ouvert.
  La comparaison de lettres (`A`, `B`…) est prévue, mais la chaîne QCM n'est pas mesurée.
- Photos sombres, tournées, très inclinées, ou écriture au crayon : non essayées.
- L'écran où le professeur corrige le corrigé : ici, c'est un fichier JSON + la commande
  `valider`. L'intégration dans l'interface (mobile ou Dabord) reste à faire.
- Les autres modèles (`glm-ocr`, `qwen3-vl-2b`) avec cette chaîne : non essayés.

**Note honnête sur le score** : +1 estimé (C2 +0,5 pour la lecture d'écriture manuscrite
hors connexion sur le PC, C4 +0,5 pour le corrigé modifiable et la trace), score **62/100**.
Le « sur le téléphone » de C2 et l'écran de correction de C4 manquent encore ; c'est
pourquoi le gain est plafonné à +1, pas aux +4,5 de la fiche.

