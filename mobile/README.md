# Relais, application mobile (Android et iPhone)

Une seule base de code pour les deux téléphones : **Expo (React Native) + TypeScript**. Tout fonctionne **sans Internet** : les données restent sur le téléphone.

## Essayer sur son téléphone, tout de suite

1. Installer **Expo Go** (Play Store ou App Store) sur le téléphone.
2. Sur le PC :
   ```powershell
   cd "C:\Data\MIAGE HACKTLON\mobile"
   npm install
   npx expo start
   ```
3. Scanner le QR code affiché : avec Expo Go sur Android, avec l'appareil photo sur iPhone. Le PC et le téléphone doivent être sur le même Wi-Fi (sinon : `npx expo start --tunnel`).

## Ce que fait le socle

| Espace | Écran | État |
|---|---|---|
| Enseignant | Choisir l'évaluation, voir la classe (moyenne, erreurs les plus fréquentes et quels élèves) | Fait |
| Enseignant | Corriger une copie en touchant les réponses A à D | Fait |
| Enseignant | Détail d'une copie : note, cause probable, erreurs de raisonnement, **QR du résultat** | Fait |
| Élève | Scanner le QR de l'enseignant : le résultat tient entièrement dans le QR | Fait |
| Élève | Diagnostic et programme de révision (une séance par jour, revue à J+3), tâches à cocher | Fait |
| Enseignant | **Lecture des feuilles par la caméra** | À faire, voir plus bas |

## Organisation du code

| Dossier | Rôle |
|---|---|
| `src/coeur/` | Logique pure, sans téléphone : correction (reprise de `correcteur/scanner.py`), diagnostic par le graphe des notions, paquet QR, programme de tâches (notion de tâche reprise de Dabord). Testée par `npm test`. |
| `src/donnees/` | Les évaluations embarquées (copie de `correcteur/evaluations/`). Le téléphone de l'élève en a besoin pour recalculer son diagnostic. |
| `src/app/` | Les écrans (Expo Router : un fichier = un écran). |
| `src/stockage.ts` | Sauvegarde locale (AsyncStorage). |
| `tests/` | Tests du cœur, lancés par Node sans téléphone. |

## Vérifier

```powershell
npm test               # tests du cœur
npm run typecheck      # types
npx expo-doctor        # configuration Expo
```

## Fabriquer l'application installable

Les fichiers `android/` et `ios/` ne sont pas dans le dépôt : Expo les génère. La fabrication se fait dans le cloud d'Expo (compte Expo gratuit nécessaire) :

```powershell
npx eas-cli@latest build --profile preview --platform android   # fichier .apk à installer directement
npx eas-cli@latest build --profile preview --platform ios       # demande un compte Apple Developer (payant)
```

Pour l'iPhone sans compte Apple payant, la démonstration se fait avec Expo Go.

## Lecture des feuilles par la caméra (prochaine étape)

La lecture actuelle (`correcteur/lecture.py`) utilise OpenCV et ses repères ArUco. **OpenCV n'existe pas dans Expo Go.** Deux voies :

1. **Build de développement** avec `react-native-vision-camera` et un module OpenCV natif : la lecture se fait dans le téléphone, sans réseau. Le plus propre, mais demande une fabrication EAS (`--profile development`) et du travail de portage.
2. **Le téléphone filme, le PC lit** : le téléphone envoie les images au `scanner.py` de l'enseignant sur le Wi-Fi local. Plus rapide à faire marcher pour la démonstration.

Dans les deux cas, la lecture remplira le même paquet (numéro, réponses, questions douteuses) que l'écran de saisie : le reste de l'application ne change pas.
