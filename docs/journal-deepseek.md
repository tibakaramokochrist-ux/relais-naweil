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

### 16/12/2026 — I16b : ranger les réponses par étiquette, en code (≈ 10 s de moins par copie)

Idée reçue de l'équipe : le 2ᵉ passage (le modèle relit son propre texte) peut être remplacé
par du code, **gratuit et instantané** : chaque réponse est retrouvée par son étiquette
(« Ex 2 », « Exp 2 », « Exo 2 », « Exercice 2 », « 2 »), et un alignement en code ne peut
ni inventer ni décaler. Le modèle ne relit le texte qu'en **secours**, si la copie n'a
aucune étiquette.

**Pourquoi je n'ai pas réutilisé `finales()` tel quel** : dans `correcteur/essais/essai_lecteur.py`
(branche `main`), `PREFIXES` est écrit pour l'essai 5 seulement (`"1a"`, `"1b"`, `"2"`…`"5"`,
motif `ex` uniquement) et la fonction ne garde que le **premier** nombre trouvé — elle
lirait le rangement `3/10 ; 2/5 ; 1/2` comme `3/10`. J'ai donc repris **l'idée**, pas la
fonction : une version générale, dans ma chaîne.

**Ajouté**

- `lecteur_chaine.py` : `segments_etiquetes` (découpe la transcription par étiquette),
  `etiquette_du_texte` / `cles_du_sujet` (étiquette du papier → question, lue dans l'énoncé),
  `aligner_par_etiquettes`, `nom_depuis_transcription`.
  - étiquettes reconnues : `Ex`, `Exp`, `Exo`, `Exercice`, avec ou sans espace, `n°`, `.`,
    `:` ; `1a)` ; une partie seule (`b)`) reprend le numéro d'exercice de la ligne d'avant ;
  - les étiquettes purement numériques (`4.`, `4)`) ne sont acceptées que si le sujet est
    numéroté 1, 2, 3… (sinon « 3. Elle donne 9 mangues. » serait pris pour une étiquette) ;
  - une étiquette absente donne `ILLISIBLE` **pour cette question seulement** : jamais de
    décalage ;
  - étiquette en double : c'est le dernier morceau qui est gardé (la réponse finale) ;
  - aucune étiquette : `None`, et le modèle relit le texte comme avant.
- `passages` et `methode` (`etiquettes` ou `modele`) dans le JSON de chaque copie et dans
  le résumé de l'essai (`copies_par_etiquettes`, `copies_par_modele`).

**Modifié**

- `lire_copie` : un seul appel au modèle (la transcription), puis l'alignement en code ;
  le 2ᵉ passage n'est appelé que si l'alignement rend la main.
- La consigne de transcription demande maintenant de **garder les étiquettes telles quelles**
  (« Exp 2 », « Exo 3 »...).
- `autotest` : **55/55** (contre 49), avec la ligne perdue, `Exp`/`Exo`, les étiquettes
  numériques, l'étiquette en double et la copie sans aucune étiquette.
- `docs/STRATEGIE-100.md` : résultat de I16 mis à jour (même score).

**Retiré** : rien.

**Vérifié (mêmes 6 copies synthétiques, même sujet validé)**

- **5/6 notes justes**, **34/36** questions d'accord (33 avant), **1** « à vérifier » (2 avant),
  **0 réponse fausse comptée juste**, 1 réponse juste comptée fausse (`1/2` lu `1/3`,
  erreur de transcription que l'alignement ne peut pas voir : il range, il ne relit pas).
- **6/6 copies rangées par étiquette**, 0 secours par le modèle.
- Médiane **17,2 s/copie** (min 13,1 s, max 23,2 s) contre 26,9 s avant : **−9,7 s par copie**,
  soit **128 s au lieu de 183 s** pour 6 copies. Le chargement (23 s) ne change pas.
- Le secours a été **provoqué** (alignement neutralisé sur une copie) : `methode: modele`,
  2 passages, 23,6 s, note 5/6 — le rangement incomplet va « à vérifier », pas décalé.
- Contrôle hors modèle : sur les transcriptions déjà enregistrées, l'alignement par
  étiquette redonne **exactement** les mêmes notes que la relecture par le modèle.

**Pas vérifié**

- Une **vraie écriture** : les étiquettes d'une vraie copie peuvent être mal transcrites
  (« Ex 2 » reste « Ex 2 », mais un « 12/18 » peut devenir « 1.2 »). C'est le prochain
  essai à faire, avec de vraies feuilles.
- Le **QCM** : les étiquettes numériques sont testées à l'autotest, mais aucune copie QCM
  n'existe.
- Le téléphone, comme avant.

**Note honnête sur le score** : pas de point de plus (le barème ne récompense pas la vitesse),
score **62/100**. Mais 10 s de moins par copie, c'est une classe de 80 corrigée en 23 min
au lieu de 36, et surtout moins de risque de décalage en démonstration.

**Message de l'équipe, transmis à Claude (hors de ma branche)**

> Son 2ᵉ passage demande au modèle de relire son propre texte. On peut le remplacer par du
> code, gratuit et instantané : la fonction `finales()` de `correcteur/essais/essai_lecteur.py`
> retrouve chaque réponse par son étiquette, et elle ne peut ni inventer ni décaler.
> Chaîne conseillée : 1ᵉʳ passage, la transcription ; alignement par étiquette en code
> (`Ex 2`, `Exp 2`, `Exo 2`, `Exercice 2`, `2`, `2.)`) ; une étiquette absente donne
> « à vérifier » pour cette question seulement ; 2ᵉ passage par le modèle seulement en
> secours, si la copie n'a aucune étiquette. Attention : le code ne reconnaît pas encore
> « Exp » (5 réponses perdues avec Qwen) — il faut élargir l'expression avant de le réutiliser.

À faire côté `main` (je ne touche pas à `essai_lecteur.py`) : élargir `PREFIXES` à
`ex|exp|exo|exercice` et aux étiquettes dynamiques au lieu de `"1a"`…`"5"`, et ne pas
réduire une réponse au premier nombre (le rangement et « 9 mangues » en ont besoin).
La version générale est dans `lecteur_chaine.py` (`_motif_etiquettes`, `segments_etiquetes`,
`aligner_par_etiquettes`) : elle peut être recopiée telle quelle.

### 17/12/2026 — Application Android installable (`.apk`), sans PC ni Internet

Objectif : un fichier `.apk` de Relais qui s'installe sur un téléphone Android et marche
seul, sans PC et sans connexion.

**Avant de commencer** : la branche `deepseek` avait 2 enregistrements d'avance sur
`origin/deepseek` et aucun de retard (pas de divergence). Mais `mobile/` sur `deepseek` était
en retard sur `main` (identité refaite côté `main` : `couleurs.ts`, police Atkinson
Hyperlegible, nouvelles icônes). Pour ne pas créer de conflit à la fusion, `mobile/` a d'abord
été **remis exactement comme sur `main`**, puis seulement corrigé.

**Ajouté**

- `mobile/eslint.config.js` (configuration `eslint-config-expo`, créée par `npx expo lint`).
- Script `npm run lint` dans `mobile/package.json`.
- `mobile/README.md` : connexion EAS, fabrication de l'APK, et **installation pas à pas**
  (copier le fichier, autoriser les sources inconnues, avertissement Play Protect, essai en
  mode avion, désinstallation).
- Projet EAS `@regal34/relais` (compte Expo gratuit de l'équipe) : `owner` et
  `extra.eas.projectId` dans `mobile/app.json`.

**Modifié**

- `mobile/` aligné sur `main` (écrans, `ui.tsx`, `couleurs.ts`, polices, icônes, `app.json`).
- 8 erreurs de lint corrigées (apostrophes `'` → `’` dans le texte affiché de 6 fichiers) ;
  il reste 8 avertissements (`POLICE` et `c` importés sans servir), sans effet.
- `expo` 58.1.3 → 58.1.4 et `expo-router` 58.1.0 → 58.1.1 (`npx expo install`, versions
  attendues par le SDK 58) : `expo-doctor` passe de 19/20 à 20/20.

**Retiré** (déjà retirés sur `main`, repris pour l'alignement)

- `mobile/DESIGN-RELAIS.md`, `src/theme.tsx`, `src/coeur/theme.ts`, `src/composants/Logo.tsx`,
  `tests/theme.test.ts`, `tools/logo.py`, `assets/logo-relais.png|svg`.

**Vérifié**

- `npm ci` ; `npx tsc --noEmit` : 0 erreur ; `npm test` : 5/5 ; `npx expo lint` : 0 erreur ;
  `npx expo-doctor` : 20/20.
- `app.json` : nom affiché « Relais », paquet `com.naweil.relais` (gardé : c'est celui de
  `main`, le changer aurait créé une 2ᵉ application), version 1.0.0, icônes Relais 1024×1024,
  icône adaptative Android, `userInterfaceStyle: automatic` (clair et sombre).
- **Fabrication EAS réussie** (profil `preview`, `android.buildType: apk`), build
  `c9f34499-2836-4353-ab80-0e69da78fb73`, enregistrement `e7a4906`, 24 min de compilation.
  Clé de signature Android créée et gardée sur les serveurs d'Expo (pas dans le dépôt).
  - Page du build : https://expo.dev/accounts/regal34/projects/relais/builds/c9f34499-2836-4353-ab80-0e69da78fb73
  - Fichier `.apk` : https://expo.dev/artifacts/eas/pzZavWzi57Odclk9WlsXov2gYZgC-9IpPU5qFRvjNhQ.apk
  - Le lien du fichier **expire le 31/12/2026** : le télécharger et le garder avant.
- Gratuit : compte Expo gratuit, aucune clé d'API, rien dans `.env`. Après l'installation,
  l'application n'a besoin d'aucune connexion (pas d'appel réseau dans `src/`).

**Pas vérifié**

- **L'installation sur un vrai téléphone Android** et le parcours en mode avion : aucun
  téléphone ici. À faire par l'équipe, en notant le modèle et les temps, marqués « réel ».
- La caméra (scan du QR) dans l'APK, l'icône et l'écran de démarrage sur le téléphone.
- iPhone : pas d'APK possible ; il faut un compte Apple Developer payant, ou Expo Go.

**Prochaines idées (notées seulement, pas faites)**

- Lire les copies avec la caméra du téléphone (I16 sur téléphone) : le téléphone photographie,
  le PC lit par le Wi-Fi local ; ou petite IA de vision dans le téléphone.
- L'application en langue africaine (comme I21 côté Dabord).
- Afficher sur le téléphone de l'élève ses devoirs et le contrôle suivant.
- Avant cela, les conseils de Claude dans `mobile/AGENTS.md` : diagnostic bayésien recopié
  en TypeScript et vérifié sur `diagnostic-corpus.json` (240 copies), lecture des paquets
  `relais-paquet/1` du PC (le choix du professeur passe devant), sujet de Terminale et formules.

**Score proposé** (l'équipe le reporte dans `docs/STRATEGIE-100.md`, que je ne modifie plus) :
pas de point de plus tant que l'APK n'a pas été essayée sur un vrai téléphone. Une fois
essayée en mode avion : C6 +0,5 et C9 +0,5 estimés.



### 17/12/2026 (soir) — Dabord-Relais en entier sur téléphone (écrit par Claude, à la demande de l'équipe)

L'équipe a arrêté DeepSeek et demandé à Claude de transformer **tout l'exe Dabord-Relais** en
application mobile, en partant du travail de DeepSeek (gardé : diagnostic bayésien recopié,
lecture des paquets du PC, cœur de Dabord, sujet de Terminale et rattrapages, tests).

**Ajouté**

- Les trois profils de l'exe, avec code pour le professeur et l'administrateur (`src/app/index.tsx`).
- Élève (barre du bas comme la barre de Dabord) : « Aujourd'hui » (ajouter une chose à finir,
  à faire d'abord, ensuite, flamme), « Progrès » (note, l'IA propose / ton professeur propose /
  le plus important maintenant, maîtrise, conseils avec leur « pourquoi », plan de la semaine,
  recevoir par code QR ou en collant le paquet), « Programme » (7 jours, même calcul que
  Dabord), « Cours » (emploi du temps et passions), « Réglages », séance de concentration
  (`src/app/concentration.tsx`).
- Professeur, page « Ma classe » comme l'exe : en-tête bleu (moyenne, copies corrigées, ce qui
  bloque vraiment), onglets RÉSULTATS (En bref, Notions, Idées fausses, Élèves triés) et
  ACTIONS (Corriger par saisie, Devoirs et interro, Contrôle suivant, Envoyer). Copie d'un élève :
  changer ou annuler la cause, la proposition de l'IA reste notée. Éditeur : chaque question
  proposée par l'IA se modifie, « Revenir à l'IA ». Envoi : code QR de chaque élève en grand
  (Suivant / Précédent), ou partage en texte (WhatsApp, Bluetooth).
- Administrateur : console de crise (les 7 scénarios, mesures du PC, données synthétiques).
- `src/coeur/classe.ts` : bilan de classe, et devoirs / interrogation / contrôle suivant faits
  avec la banque du sujet (comme `correcteur/banque.py`) ; `src/coeur/formules.ts` (LaTeX en
  caractères simples) ; `src/coeur/eleve.ts` (flamme, réception d'un résultat) ; `src/etat.tsx`
  (tout reste sur le téléphone) ; classes de démo et résultats de crise dans `src/donnees/`.
- Le code QR peut porter le **choix du professeur** (6ᵉ champ facultatif, `N5` ou `aucune`) :
  chez l'élève, il passe devant la cause de l'IA, et son rattrapage suit ce choix.
- Tests : `tests/formules.test.ts` (19/19 comme le PC), `tests/classe.test.ts`.

**Modifié** : `ui.tsx` (couleurs de Dabord : bleu nuit, #3560FF, jaune #FFEE32 ; sombre par
défaut), `paquet.ts` (choix du professeur), `paquetPc.ts` (`fabriquer` accepte le choix du
professeur), `app.json` (nom « Dabord-Relais »), `eslint.config.js` (apostrophes françaises
permises dans les textes).

**Retiré** : anciens écrans `enseignant/*`, `VueDiagnostic.tsx`, `coeur/programme.ts`
(remplacés). Ce qui ne marche que sur Windows n'est pas repris : blocage des sites et des
jeux, temps d'écran.

**Vérifié**

- `npx tsc --noEmit` : 0 erreur ; `npx expo lint` : 0 erreur ; `npm test` : **14/14**, dont les
  240 copies du diagnostic identiques au PC, les 12 paquets identiques au PC, les formules
  19/19, et 268 questions fabriquées (6e et Terminale) qui gardent toutes la bonne réponse.
- Défaut trouvé par les tests et corrigé : en 6e, deux questions ont le même énoncé « Quelle est
  la plus grande fraction ? » ; en vrai ou faux elles montrent maintenant leurs choix, et elles
  ne vont plus dans « relier ».
- Parcours regardés dans la version web (taille téléphone) : choix du profil, code du
  professeur, page Classe 6e B (13,3/20, 12 copies) et Tle D (14,1/20, 40 copies, mêmes
  chiffres que l'exe), devoir de Terminale avec formules, réception d'un code par l'élève
  (14/20, rattrapage placé), Aujourd'hui, Programme. Aucune erreur dans la console.

**APK (18/12/2026)** : `Dabord-Relais.apk`, 58 Mo, fabriqué sur le PC sans compte ni serveur (à la racine du dossier principal, pas mis dans Git). Processeurs arm64 et arm 32 bits. Signé avec la clé d'essai d'Android : si l'ancien APK fabriqué par EAS est installé, il faut d'abord le désinstaller. Android liste encore la permission Internet (ajoutée par les bibliothèques), mais le code de l'application ne fait aucun appel réseau.

**Refaire l'APK** : copier `mobile/` dans un dossier court (`C:\rd\m`, sinon les chemins dépassent 260 caractères), `npx expo prebuild --platform android`, mettre `sdk.dir` et `cmake.dir` (CMake 3.31.6) dans `android/local.properties`, puis `gradlew assembleRelease` avec le JDK 21.

**Pas vérifié** : l'ouverture de l'APK sur un vrai téléphone, le scan du code QR avec la caméra, le mode avion.

**Pas repris de l'exe** : recevoir par le Wi-Fi de la classe (ports 8642 et 8643), lecture des feuilles à la caméra (saisie à la main), impression PDF, modification du vrai ou faux et du « relier » (seules les questions à choix se modifient).
