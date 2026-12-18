# Relais Claude ↔ DeepSeek pour l'application mobile

**Qui tient `mobile/` maintenant : Claude** (depuis le 18/12/2026).
Quand les crédits de Claude approchent 99 %, Claude met ce fichier à jour, met « DeepSeek » ci-dessus, écrit son travail dans `docs/SUIVI.md`, et enregistre dans Git. DeepSeek lit ce fichier en premier et continue à « Prochain pas ». Quand DeepSeek s'arrête, il fait pareil dans `docs/journal-deepseek.md`.

## But
Faire de l'application mobile (.apk) l'**alliance** du programme Windows (.exe) : le .exe reste le poste complet du professeur, le .apk reçoit, range et partage les fichiers (résultats, paquets, programme de la semaine), et fait de plus en plus ce que fait le .exe. Tout marche **sans Internet**.

Liste détaillée des travaux : `docs/CONSIGNE-MOBILE.md` (Wi-Fi, emploi du temps, thèmes, simplicité). Règles Expo : `mobile/AGENTS.md`.

## Où travailler (important)
La version de l'application mobile à jour est celle de la branche **`deepseek`** (`Dabord-Relais.apk`, 3 profils, console de crise…). Le `mobile/` de `main` est l'ancienne version : **ne pas y travailler**.
Travail en cours : branche **`claude-mobile`**, créée depuis `deepseek` (2daa16d), dans le dossier `C:\Data\MIAGE HACKTLON-claude` (`git worktree`). Ni `main` ni `deepseek` ne sont modifiées. Fusion : décision de l'équipe.
Pour reprendre (DeepSeek) : travailler dans ce dossier, branche `claude-mobile`.

## Fait (branche claude-mobile, enregistré)
- Réception par Wi-Fi : code QR `http://adresse:8642/paquet/N` (adresses du réseau local seulement), écran « Recevoir par Wi-Fi » (adresse + numéro, dernière adresse gardée), message clair si le PC ne répond pas, accusé « ouvert ». `app.json` : HTTP simple autorisé dans l'APK (`expo-build-properties`).
- Thèmes : les 8 palettes du PC + Relais + « Mon mélange » (3 couleurs du nuancier), calcul repris de `Ui.cs` ; clair, sombre, comme le téléphone. Contraste ≥ 4,5 vérifié sur toutes les palettes.
- Verre liquide : fond en dégradé avec halos, cartes et barre du bas en verre flouté (`expo-blur`), interrupteur dans Réglages.
- 37 essais, types et lint propres. Vu dans le navigateur : accueil, Aujourd'hui, Réglages, Wi-Fi.

- Progression (AGENTS.md partie 6), branche claude-mobile : base `coeur/motivation.ts` (flamme qui pardonne une fois par 7 jours, record, 7 ronds, récompense, fête, décrochage, « tu as avancé », chemin des notions, relayeur), minutes de travail comptées (`etude`), une seule fonction pour finir une tâche (`useTerminer`) avec confettis, cartes Flamme, Décrochage, Dernier contrôle, Tu as avancé, Chemin, Relayeur. 44 essais, écrans vus dans le navigateur (6e B n° 001).

- Transfert téléphone ↔ PC : réception (Wi-Fi) et envoi du retour et des photos de copies (`/retour`, `/copie` sur le port 8642), partage du résultat et du programme en texte. Essayé en boucle locale contre le vrai serveur du PC, pas sur un téléphone.
- Mise à jour par câble USB : `mobile/outils/mise-a-jour-usb.mjs` (voir SUIVI, 18/12). Pas essayée sur un téléphone.
- Langues avec les lettres du français : dioula (réécrit), wolof, swahili, lingala, toutes en brouillon.

## Prochain pas
1. Essai sur un vrai Android (flou du verre, Wi-Fi vers le PC, APK refait avec `expo-build-properties`).
2. Emploi du temps plus simple (consigne point 2) et interface plus intuitive (point 4 : un seul gros bouton par écran, premier lancement en trois étapes).
3. Progression, reste à faire : I21b voix (seulement si une vraie voix existe) ; regarder les nouvelles cartes en mode clair ; APK à refaire ; vrai téléphone. Fait : I21a langue, I23a/b/c formules (49 essais).
4. Partage de fichiers (envoyer et recevoir un paquet par le partage du téléphone).

## Ensuite
Fonctions du .exe à reproduire : voir le tableau ci-dessous.

## Fonctions du .exe et état dans le .apk
| Fonction du .exe | Dans le .apk |
|---|---|
| Feuille à cocher, diagnostic, paquet, QR | Fait (14 essais) |
| Réception par Wi-Fi | Fait (branche claude-mobile), à essayer sur téléphone |
| Copies écrites à la main (IA locale) | Prévu : la photo part vers le PC par le Wi-Fi de la classe (IA sur téléphone trop lourde avant le 19/12) |
| Emploi du temps, programme de la semaine | Écran présent, à refaire |
| Coach | À reprendre |
| Thèmes et verre liquide | Fait (branche claude-mobile) |

## Pour refaire l'APK (réglages qui marchent, 18/12)
Depuis Bash : copier `mobile/` dans `C:\rd\m`, `npx expo prebuild --platform android --clean`, `local.properties`, puis `./gradlew assembleRelease --no-daemon -PreactNativeArchitectures=arm64-v8a --max-workers=2 -Dorg.gradle.jvmargs=-Xmx2g` avec le JDK 21 et `CMAKE_BUILD_PARALLEL_LEVEL=2`. Fermer les programmes lourds avant (7,8 Go de mémoire seulement). Ne pas lancer `gradlew.bat` en PowerShell.

Ancienne méthode, pour mémoire :
Voir `docs/SUIVI.md` (« Refaire l'APK ») : copier `mobile/` dans `C:\rd\m`, `npx expo prebuild --platform android`, `sdk.dir` et `cmake.dir` dans `android/local.properties`, `gradlew assembleRelease` avec le JDK 21.
