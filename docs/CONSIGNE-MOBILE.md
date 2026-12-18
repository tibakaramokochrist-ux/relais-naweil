# Consigne pour DeepSeek : l'application mobile (18/12/2026)

Défauts trouvés par l'équipe sur un vrai téléphone. Travailler seulement dans `mobile/` et `docs/journal-deepseek.md`, branche `deepseek`.
Lire un fichier de `main` sans fusionner : `git show main:dabord/src/Envoi.cs`.
Faire les points **dans l'ordre**, un enregistrement Git par point terminé. S'arrêter proprement si le temps manque.

## 1. Recevoir du PC par le Wi-Fi, sans Internet (le plus important)
Le PC sert les paquets en HTTP sur le port 8642 (`ServeurClasse` dans `Envoi.cs`, déjà fait et testé) :
- `GET http://ADRESSE:8642/paquet/NUMERO` donne le paquet JSON ; `POST http://ADRESSE:8642/ouvert/NUMERO` (corps vide) dit au professeur que c'est rangé.
- Le PC montre maintenant un code QR par élève (onglet Envoyer). Deux formes : `RELAIS1|…` (sans réseau, déjà lu par `recevoir()`) et `http://ADRESSE:8642/paquet/NUMERO` (copies écrites à la main).

À faire :
- `app/eleve/scanner.tsx` : si le code lu correspond à `^http://(adresse IPv4 privée):8642/paquet/([A-Za-z0-9-]+)$`, faire `fetch` (délai maximal 8 s), donner le texte à `recevoir()`, puis envoyer `ouvert`. Refuser toute autre adresse.
- Un bouton « Recevoir par Wi-Fi » à côté de « Scanner le code » : deux champs (adresse affichée par le professeur, numéro d'élève).
- **Android bloque le HTTP simple dans un APK** : `npx expo install expo-build-properties`, puis dans `app.json` le plugin avec `android.usesCleartextTraffic: true`. Sans cela, l'envoi marche dans Expo mais pas dans l'APK.
- Message clair si le PC ne répond pas : « Vérifie que tu es sur le même Wi-Fi que ton professeur. »
- Le téléphone du professeur n'envoie pas par Wi-Fi (il faudrait un module natif) : il garde le code QR. Ne pas écrire le contraire.

## 2. L'emploi du temps
L'écran existe (`app/eleve/cours.tsx`), mais l'équipe n'a pas réussi à s'en servir.
- Aujourd'hui (accueil) : tant qu'il n'y a aucun cours, une carte « Ajoute ton emploi du temps » avec un bouton qui mène à Cours.
- Plus d'heures tapées au clavier : des boutons pour choisir le début et la fin (7 h à 19 h, par demi-heure). Plusieurs jours en une fois.
- Le clavier ne doit pas cacher le bouton « Ajouter le cours ». Dire « Cours ajouté » et le montrer tout de suite dans « Ma semaine ».
- Essayer sur Android (pas seulement sur le web), et écrire dans le journal ce qui bloquait.

## 3. Les mêmes thèmes que le PC
- Reprendre les palettes de la classe `Palette` et le calcul de `Ui.Choisir` (`dabord/src/Ui.cs` et le fichier qui contient `class Palette` : `git grep "class Palette" main -- dabord/src`). Trois choix d'apparence : comme le téléphone, sombre, clair.
- Choix dans Réglages, avec un aperçu des couleurs, gardé après fermeture. Contraste d'au moins 4,5 pour le texte.

## 4. Plus simple à comprendre
- Un seul gros bouton jaune par écran : l'action suivante la plus utile. Le reste en discret.
- Premier lancement élève : trois étapes courtes (ton numéro, ton emploi du temps, recevoir tes résultats), qu'on peut passer.
- Professeur : d'abord la moyenne et les élèves à aider, puis « Montrer les codes ». Pas plus d'une phrase d'explication par carte.
- Boutons d'au moins 48 points de haut, phrases courtes, accents.

## Vérifier avant de dire « fini »
`npx tsc --noEmit`, `npx expo lint`, `npm test` (les 14 essais actuels passent toujours). Ajouter un essai pour l'adresse du code QR (acceptée, refusée).
Noter dans le journal : ajouté, modifié, retiré, **pas vérifié**. Ne rien pousser, ne rien fusionner, pas d'IA en ligne.
