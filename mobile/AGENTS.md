This is an Expo/React Native mobile application. Prioritize mobile-first patterns, performance, and cross-platform compatibility.

## Expo has changed — do not trust your training data

Expo ships breaking changes every SDK release. APIs you remember are likely renamed, moved, or removed. Before writing any code that touches an Expo, EAS, or React Native API:

1. Read the major version of the `expo` package in `package.json`.
2. Fetch the matching versioned docs: `https://docs.expo.dev/versions/v<major>.0.0/`
3. For anything else, fetch https://docs.expo.dev/llms.txt — an index of all Expo docs with corrections to common LLM misconceptions. Follow its links to the specific page you need; never answer from memory.

## Commands

Use `bunx` instead of `npx` if the project uses bun (`bun.lock` present).

```bash
npx expo install <package>  # ALWAYS use instead of npm/yarn/pnpm/bun add — resolves SDK-compatible versions
npx expo start              # start the dev server
npx expo lint               # lint
npx tsc --noEmit            # typecheck
npx expo-doctor             # diagnose dependency and config issues
npx expo install --fix      # fix incompatible package versions
```

Run lint and typecheck before declaring any task done.

## Navigation & Routing

- Use **Expo Router** for all navigation. Routes live in `src/app/` — every file there is a screen, `_layout.tsx` files define navigators. Keep non-route code (components, hooks, utils) outside `src/app/`.
- Import `Link`, `router`, and `useLocalSearchParams` from `expo-router`.
- Docs: https://docs.expo.dev/router/introduction.md

## Building with EAS

Use EAS to build, sign, and submit the app in the cloud (`eas build`, `eas submit`) and to ship over-the-air updates (`eas update`) — no local Xcode or Android Studio required. Run EAS CLI as `bunx eas-cli <command>` in Bun projects, or `npx eas-cli@latest <command>` otherwise; substitute that for bare `eas` in docs examples.
Docs: https://docs.expo.dev/eas/index.md

## Rules

- If `ios/` and `android/` directories do not exist, they are generated (Continuous Native Generation). Never create or edit them by hand — configure native behavior in `app.json` and config plugins.
- Expo Go only includes its bundled native modules. After adding a library with native code, the app needs a development build: `npx expo run:ios|android` locally, or `eas build --profile development`.
- Prefer recommended Expo modules over third-party libraries, and check your available skills before adding dependencies. Docs: https://docs.expo.dev/versions/latest/index.md

## Conseils de Claude pour l'application mobile (17/12/2026, à la demande de l'équipe)

Écrits après lecture de `mobile/src` (branche `deepseek`) et de `main`. Par ordre de points rapportés.

### 1. Mettre le vrai diagnostic dans le téléphone (C3, C4 : le plus important)
- `src/coeur/diagnostic.ts` remonte les prérequis ratés : c'est la « méthode simple » de l'essai 3 (42 % de causes justes). Le correcteur utilise un diagnostic **bayésien** : 74 %. En démo, le PC et le téléphone donneraient deux causes différentes pour le même élève.
- Recopier `correcteur/diagnostic.py` (branche `main`) en TypeScript, **mêmes constantes** : `JUSTE_SI_SOLIDE = 0.90`, `JUSTE_SI_FRAGILE = 0.25`, `P_SANS_LACUNE = 0.30`, `VIDE_POIDS = 0.6`, `SEUIL_CAUSE = 0.5` (sous 50 % : « piste à vérifier »).
- Preuve : le jeu d'essai commun est prêt sur `main` : `correcteur/essais/diagnostic-corpus.json` (240 copies, 6e et Terminale ; les constantes et les règles du calcul sont dedans). Le récupérer avec `git show main:correcteur/essais/diagnostic-corpus.json`, le copier dans `mobile/`, et écrire un test qui vérifie que le TypeScript redonne, pour chaque copie, **la même cause, la même certitude, le même état de chaque notion**, et les probabilités `posterieurs` à 1e-6 près. Objectif : 240/240, à noter dans le journal.

### 2. Lire le paquet du PC, pas seulement le QR « RELAIS1 » (C5, C9)
- Le PC fabrique des paquets `relais-paquet/1` (JSON) : note, cause, plan, conseils, et surtout **le choix du professeur** (`par: "professeur"`) quand il a changé la cause. Le QR `RELAIS1` ne transporte que les réponses : le téléphone recalcule et **perd la décision du professeur**. La règle du projet : le choix du professeur passe devant.
- Accepter aussi : un fichier `.relais.json` (partage WhatsApp, Bluetooth, fichier), et l'envoi rapide du PC : la page Classe sert `GET http://<ip-du-PC>:8642/paquet/NNN` sur le réseau local, et note « reçu ». Le QR de l'élève sur PC s'écrit `RELAIS|<numéro>|<ip>:8643`.
- Refuser un paquet coupé ou d'un autre format, et ne jamais importer deux fois le même (même règle que Dabord).

### 3. Tous les sujets, pas seulement les fractions (C2, C7)
- `src/donnees/` n'embarque que `fractions-6e-01.json`. Ajouter `analyse-tle-01.json` (Terminale) et ne rien coder en dur pour les fractions.
- Formules : une seule règle pour tout le projet, LaTeX entre `$` (`correcteur/FORMULES.md`). Écrire l'afficheur mobile sur cette règle et le vérifier sur **le même jeu d'essai** : `correcteur/essais/formules-corpus.json`. Sans lui, la Terminale affiche `$e^{3x}$` en clair.
- Devoirs et contrôle suivant hors fractions : même idée que `correcteur/banque.py` (les questions du sujet, réponses mélangées ; la bonne lettre et les pièges suivent). Pas de questions inventées par un modèle de langue sans vérification.

### 4. Essayer sur un vrai téléphone, en mode avion (C6, C9)
- Rien n'a encore été essayé sur un téléphone : c'est la plus grosse faiblesse en démo. Expo Go sur Android, **mode avion activé**, chronométrer : ouvrir l'app, recevoir un paquet, voir la cause. Noter le modèle du téléphone et les temps dans le journal, marqués « réel ».
- Aucun appel réseau hors réseau local. Vérifier qu'aucune bibliothèque n'en fait (statistiques, polices en ligne, images distantes).

### 5. Ce qui compte pour la démo (C9)
- Un parcours de moins d'une minute, sans saisie : ouvrir → recevoir son paquet → « Ce qui te bloque vraiment » + « Ton professeur propose » → le rattrapage du jour.
- Écrans de l'élève : jamais de classement, la certitude affichée, « Démonstration : élèves inventés » sur les données de démo.
- Lecture des copies dans le téléphone (I16) : garder « à vérifier » quand l'alignement ne trouve pas l'étiquette ; ne jamais deviner.

### 6. Pour que la fusion se passe bien
- La branche `deepseek` a beaucoup de retard sur `main`. Rester dans `mobile/` et `docs/journal-deepseek.md`. Ne plus modifier `docs/STRATEGIE-100.md` : écrire le score proposé dans le journal, l'équipe le reporte. Sinon, conflits à la fusion.
- Petits enregistrements Git, un par travail fini, avec `npx tsc --noEmit` et `npx expo lint` passés.
