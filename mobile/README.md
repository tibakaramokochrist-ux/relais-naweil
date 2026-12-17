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
npm run lint           # ESLint (expo lint)
npx expo-doctor        # configuration Expo
```

## Fabriquer l'application installable

Les fichiers `android/` et `ios/` ne sont pas dans le dépôt : Expo les génère. La fabrication se fait dans le cloud d'Expo (compte Expo gratuit nécessaire). Se connecter une fois (le mot de passe se saisit dans le navigateur ou le terminal, jamais dans un fichier du dépôt) :

```powershell
cd "C:\Data\MIAGE HACKTLON\mobile"
npx eas-cli@latest login
npx eas-cli@latest init                                         # une seule fois : crée le projet EAS
npx eas-cli@latest build --profile preview --platform android   # produit un fichier .apk
```

Le profil `preview` de `eas.json` fabrique bien un **`.apk`** (`android.buildType: "apk"`), à télécharger depuis le lien affiché à la fin de la fabrication. Pour l'iPhone, `--platform ios` demande un compte Apple Developer (payant) ; sans cela, la démonstration iOS se fait avec Expo Go.

### Installer le `.apk` sur Android

1. Copier le fichier `.apk` sur le téléphone (câble USB, Bluetooth, WhatsApp, ou téléchargement du lien EAS). L'installation ne demande pas Internet.
2. Ouvrir le fichier depuis l'application Fichiers (ou WhatsApp). Android demande d'autoriser les **sources inconnues** pour l'application qui ouvre le fichier : Paramètres → Applications → Accès spéciaux → Installer des applications inconnues (sur certains téléphones : Sécurité → Sources inconnues). Autoriser, revenir en arrière, puis toucher **Installer**.
3. Si Play Protect affiche un avertissement (application hors Play Store), toucher **Installer quand même**. C'est normal : l'application est signée par le compte Expo de l'équipe, pas par le Play Store.
4. Ouvrir **Relais** dans la liste des applications, activer le **mode avion**, puis essayer : Enseignant → choisir l'évaluation → classe → saisie d'une copie → QR ; Élève → scanner le QR. Tout reste sur le téléphone. La caméra n'est demandée que pour lire un QR code.
5. Désinstaller : appui long sur l'icône → Désinstaller (les copies et programmes locaux partent avec).

**État** : la compilation EAS est vérifiée ; l'installation et le parcours en mode avion sur un vrai téléphone restent à essayer par l'équipe (noter le modèle du téléphone et les temps).

## Lecture des feuilles par la caméra (prochaine étape)

La lecture actuelle (`correcteur/lecture.py`) utilise OpenCV et ses repères ArUco. **OpenCV n'existe pas dans Expo Go.** Deux voies :

1. **Build de développement** avec `react-native-vision-camera` et un module OpenCV natif : la lecture se fait dans le téléphone, sans réseau. Le plus propre, mais demande une fabrication EAS (`--profile development`) et du travail de portage.
2. **Le téléphone filme, le PC lit** : le téléphone envoie les images au `scanner.py` de l'enseignant sur le Wi-Fi local. Plus rapide à faire marcher pour la démonstration.

Dans les deux cas, la lecture remplira le même paquet (numéro, réponses, questions douteuses) que l'écran de saisie : le reste de l'application ne change pas.
