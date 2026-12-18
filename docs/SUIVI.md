# Document de suivi du projet

Projet : fusion de **Dabord** (application de l'élève) et de **RELAIS** (correction, diagnostic et entraide pour la classe), pour le NAWEIL Hackathon.

Ce document liste, dans l'ordre, tout ce qui est **ajouté**, **modifié** ou **retiré**. Il sert aussi à la déclaration demandée par le règlement (article 10) : outils d'IA utilisés et composants qui existaient avant le hackathon.

## Déclaration

| Élément | Origine |
|---|---|
| **Dabord** (dossier `dabord/`) | Application existante de Regal, écrite avant le hackathon (version 0.7, 15/12/2026). Copiée telle quelle, **sans la clé privée de signature**. |
| Code écrit avec une IA | Le code nouveau est écrit avec Claude (Anthropic), sous la direction de l'équipe. |
| Deuxième IA | DeepSeek (DeepSeek), utilisée dans OpenCode (outil libre, licence MIT), à partir du 15/12/2026, pour l'application mobile. Son journal : [journal-deepseek.md](journal-deepseek.md). |
| Organisation | Les deux IA travaillent en parallèle, chacune sur sa branche Git et dans sa zone de fichiers : voir `AGENTS.md`. |
| OpenCV 5.1, NumPy 2.5, Pillow | Bibliothèques libres (licences Apache 2.0, BSD, HPND), utilisées pour la vision et les images. |
| Repères ArUco | Système de repères visuels libre, fourni par OpenCV. |
| Expo 58, React Native 0.88, Expo Router, expo-camera, react-native-qrcode-svg, AsyncStorage | Bibliothèques libres (licence MIT), utilisées pour l'application mobile `mobile/`. |
| Identité Relais (logo, couleurs) | Dessinée par l'équipe avec Claude, le 15/12/2026, sans image ni modèle tout fait : `design/`. |
| Police Atkinson Hyperlegible | Braille Institute, licence libre SIL OFL 1.1, gratuite. |
| expo-font, expo-system-ui, react-native-web, @resvg/resvg-js | Bibliothèques libres (MIT ; MPL 2.0 pour resvg), pour la police, le mode sombre sur Android, la version web de démonstration et la fabrication des icônes. |
| llama.cpp (build b13345) | Moteur libre (licence MIT) qui fait tourner les IA de vision sur le PC, sans Internet. Téléchargé depuis son dépôt GitHub officiel, gardé hors du projet (`C:\Data\relais-ia`). |
| GLM-OCR (Zhipu), Qwen3-VL 2B (Alibaba), Gemma 4 E2B (Google) | Modèles d'IA de vision gratuits, à poids ouverts (licences MIT et Apache 2.0), en cours d'essai pour le lecteur universel. Utilisés tels quels, sans réentraînement. Gardés hors de Git (plusieurs Go). |
| Polices manuscrites Caveat, Patrick Hand, Kalam, Indie Flower, Shadows Into Light, Homemade Apple | Google Fonts, licences libres OFL et Apache 2.0. Servent seulement à fabriquer des copies d'essai synthétiques. |

> ⚠️ Le travail a commencé le 15/12/2026, **avant le lancement officiel du 17/12**. Il faut vérifier auprès des organisateurs que c'est permis, ou le déclarer.

## Journal

### 15/12/2026 — Mise en place et correcteur de feuilles

**Ajouté**
- `dabord/` : copie de Dabord 0.7 (code, tests, script de fabrication). La version publiée de Dabord n'est pas touchée.
- `correcteur/feuille.py` : la **feuille-réponse générique**, à photocopier pour toute la classe.
  - 4 repères carrés aux coins pour retrouver la feuille dans l'image.
  - Le numéro de l'élève, sur 3 chiffres, est noirci par l'élève lui-même : **aucune feuille personnalisée à imprimer**.
  - Jusqu'à 40 questions à 4 choix (A, B, C, D).
- `correcteur/lecture.py` : lecture d'une image.
  - Trouve **plusieurs feuilles dans le même cadre**.
  - Redresse chaque feuille et corrige l'éclairage inégal (ombres).
  - Mesure le noircissement de chaque rond, et **signale les réponses douteuses** (deux ronds noircis, rond à moitié rempli) au lieu de deviner.
- `correcteur/scanner.py` : correction en direct depuis une caméra ou une vidéo.
  - Une feuille est validée dès que 2 lectures concordent, **en 3 secondes au plus**.
  - La meilleure image de chaque copie est gardée comme preuve (`copies/<numéro>.jpg`), utile si un élève conteste.
  - Les résultats sont écrits dans `resultats.json` : note, réponses, questions à vérifier, erreurs de raisonnement repérées.
- `correcteur/evaluations/fractions-6e-01.json` : première évaluation, 20 questions sur les fractions.
  - 10 notions reliées entre elles, du CE2 à la 6e (graphe des prérequis).
  - 8 erreurs de raisonnement typiques. Chaque mauvaise réponse est reliée à l'erreur qu'elle révèle, par exemple « 1/4 est plus grand que 1/2 » → « croit que plus le dénominateur est grand, plus la fraction est grande ».
- `correcteur/essais/` : les programmes d'essai et leurs résultats (voir [RAPPORT-ESSAIS.md](RAPPORT-ESSAIS.md)).
- `correcteur/feuille-fractions-6e.pdf` : la feuille prête à imprimer.

**Modifié** (après le premier essai)
- Repères agrandis de 90 à 120 unités, et deuxième détection sur image agrandie et rendue plus nette : la feuille est trouvée plus souvent dans les images floues.

**Retiré**
- Rien de Dabord pour l'instant.
- Idées abandonnées en route : la **simulation de classe** (jugée trop abstraite par l'équipe) et la **photo copie par copie** (trop lente pour 400 copies), remplacée par le défilé des feuilles devant la caméra.

### 15/12/2026 — Socle de l'application mobile (Android et iPhone)

**Ajouté**
- `mobile/` : application Expo (React Native + TypeScript), une seule base de code pour Android et iPhone, sans Internet. Mode d'emploi : `mobile/README.md`.
- `mobile/src/coeur/` : logique sans dépendance au téléphone, testée (5 tests) :
  - correction d'une copie, mêmes règles que `correcteur/scanner.py` ;
  - **diagnostic** : état de chaque notion, et cause probable en remontant le graphe des prérequis (ex. « addition de fractions ratée parce que les fractions égales ne sont pas acquises »), avec un degré de certitude. Première version simple, présentée comme une piste ;
  - **paquet QR** : le résultat d'un élève tient en moins de 100 caractères dans un QR, sans réseau ni Bluetooth ;
  - **programme de révision** : une séance par cause, revue à J+3. Reprend la notion de tâche de Dabord.
- Écrans enseignant : classe, erreurs fréquentes, saisie d'une copie, détail avec QR à montrer à l'élève.
- Écrans élève : scan du QR, diagnostic, tâches du jour à cocher.

**Vérifié** : types, tests, fabrication des bundles Android et iOS, `expo-doctor` (20/20). **Pas encore essayé sur un vrai téléphone.**

**Pas encore fait** : la lecture des feuilles par la caméra du téléphone (OpenCV n'est pas disponible dans Expo Go, voir `mobile/README.md`). En attendant, l'enseignant saisit les réponses à la main.

### 15/12/2026 — Diagnostic, Dabord branché, contrôle suivant, console de crise

**Ajouté**
- `correcteur/diagnostic.py` : diagnostic de chaque élève par **comparaison d'hypothèses**. Exemple d'hypothèse : « la lacune vient des fractions égales (CM2), et tout ce qui en dépend est fragile ». On garde celle qui explique le mieux ses réponses, avec un degré de certitude. Il compte aussi les réponses justes qui ont pu être données au hasard.
- `correcteur/ressources/fractions.json` : explication et exercice de rattrapage pour chaque notion, et un conseil pour chaque erreur de raisonnement. **Brouillon, pas encore validé par un enseignant.**
- `correcteur/paquet.py` : le **paquet élève** (`<numéro>.relais.json`, environ 5 Ko). Il contient :
  - la note, la cause et les conseils ;
  - le plan de rattrapage : 3 séances au plus, puis des révisions espacées à J+2 et J+6.
- **Fiches papier** (`fiches-papier.pdf`) : le même plan pour les élèves sans PC, 2 élèves par page A4, à découper.
- `correcteur/prochain_controle.py` : le **contrôle suivant composé automatiquement** selon les lacunes de la classe.
  - Les questions sont fabriquées par calcul, pas par une IA générative : la bonne réponse est juste par construction.
  - Chaque mauvaise réponse proposée correspond à une erreur connue.
  - Il produit aussi le sujet imprimable, et un fichier qui explique pourquoi il pose ces questions. Il s'utilise avec la même feuille-réponse.
- `correcteur/crise.py` : la **console de crise**, qui rejoue devant le jury 7 situations de panne avec le vrai programme. Elle couvre internet coupé, coupure de courant, synchronisation interrompue, biais, classe de 80, 10 PC pour 300 élèves, et budget −80 %.
- Scanner : **journal de reprise** (`journal.jsonl`). Chaque copie validée est écrite sur le disque aussitôt. Après une coupure de courant, on reprend là où on s'était arrêté.
- Écriture sûre des fichiers : on écrit d'abord à côté, puis on remplace. Un fichier n'est jamais laissé à moitié écrit.
- Dabord, `src/Apprentissage.cs` :
  - import d'un paquet (`Paquet.Importer`), sans doublon si on l'importe deux fois ;
  - le **coach** (`Coach.Conseils`). Il signale les rattrapages en retard, donne les conseils du contrôle et compare le temps passé sur les réseaux au temps de travail. Après 3 contrôles, il montre la tendance entre travail et notes, présentée comme une tendance et non comme une preuve.
- Dabord, nouvelle page **Progrès** (`src/FenetreProgres.cs`), avec glisser-déposer d'un paquet sur la fenêtre. Elle montre :
  - la note et le vrai blocage ;
  - les conseils du coach, avec leur « Pourquoi » ;
  - le plan de rattrapage ;
  - la maîtrise de chaque notion ;
  - l'historique des contrôles.
- Dabord : temps de travail compté par jour (`Etude`), pour le coach.
- Dabord, tests : import, refus d'un paquet abîmé, réimport sans doublon, blocage des réseaux le jour d'un rattrapage, conseils du coach.
- Essais 3 (diagnostic), 4 (justesse des questions fabriquées) et console de crise : voir le rapport d'essais.

**Modifié**
- Diagnostic : la première méthode, qui propageait vers les notions de base, a été **remplacée**. Elle trouvait la vraie cause moins souvent que la méthode simple (31 % contre 42 %).
- Lecture des ronds : chaque rond est désormais comparé à **l'encre de l'élève**, mesurée sur son numéro, et non plus à un seuil fixe.
  - Pourquoi : la console de crise a montré que le crayon pâle donnait 17 réponses fausses **non signalées** sur 500.
  - Après la correction : 0.
- Dabord devient l'**édition Relais**, qui ne touche jamais le vrai Dabord :
  - son propre dossier de données (`%APPDATA%\Dabord-Relais`) ;
  - pas de lancement avec Windows, pas de raccourci ;
  - **mises à jour coupées**, sinon la mise à jour installerait le Dabord publié par-dessus.
  - Le programme s'appelle `Dabord-Relais.exe`.
- Dabord : la page Progrès s'insère en 2e position. Les numéros des autres pages sont décalés de 1, y compris dans les captures de test.
- Textes vus par l'élève : accents ajoutés. Au plus 2 conseils d'erreur, pour ne pas noyer l'essentiel.
- Contrôle suivant : correction de deux défauts trouvés par les essais.
  - Une bonne réponse était parfois aussi marquée comme piège (prendre 3 parts sur 6 : la part prise est égale au reste).
  - Deux questions identiques pouvaient sortir.

**Retiré**
- Dabord (édition Relais) : la recherche et l'installation des mises à jour, et le lancement avec Windows.

### 15/12/2026 — Git et travail à deux IA

**Ajouté**
- Dépôt Git pour tout le projet (branche `main`). L'historique montre désormais chaque changement.
- `.gitignore` : exclut l'environnement Python, les programmes fabriqués, les sorties d'essais, les résultats de vraies classes et toute clé.
- `AGENTS.md` (et `CLAUDE.md`, qui y renvoie) : règles communes aux IA, avec la zone de chacune.
- Branche `deepseek` et dossier de travail `C:\Data\MIAGE HACKTLON-deepseek` pour DeepSeek, et son journal `docs/journal-deepseek.md`.

**Retiré**
- Le dépôt Git vide que l'outil Expo avait créé dans `mobile/` : il n'avait aucun historique. Mis de côté, pas supprimé ; `mobile/` fait maintenant partie du dépôt unique.

### 15/12/2026 — Identité Relais, mode clair et mode sombre (idée I1)

Réponse au défi DESIGN & BUDGET ZÉRO. Détail : [IDENTITE.md](IDENTITE.md).

**Ajouté**
- `design/` : le logo (`logo.svg`, un R avec un témoin de relais), la palette claire et sombre (`couleurs.json`), la police libre et `fabriquer.mjs`. Ce script fabrique toutes les icônes et vérifie chaque contraste (WCAG AA). Il échoue si un contraste est trop faible.
- Application mobile :
  - thème clair et sombre qui suit le téléphone, avec un bouton pour forcer un mode (appui long : revenir au téléphone), choix gardé sur le téléphone ;
  - police Atkinson Hyperlegible ;
  - logo dans l'en-tête et sur l'accueil ;
  - mise en page centrée, sur deux colonnes pour les écrans larges ;
  - version web pour la démonstration (`npm run web`).
- Feuille-réponse : petit logo noir en haut à droite, police libre (avec repli sur Arial si le dossier `design/` manque).

**Modifié**
- Icônes de l'application : les images par défaut d'Expo sont remplacées par le logo Relais.
- `app.json` : `userInterfaceStyle` passe de `light` à `automatic`.
- Tous les écrans prennent leurs couleurs dans le thème au lieu de couleurs fixes.
- Diagnostic : « acquise » passe en vert. Avant, il avait la couleur des boutons.
- Données de l'application mobile : les accents sont remis (« même dénominateur », « parts égales »), comme dans le correcteur.
- `crise.py` : relancer seulement quelques scénarios ne remplace plus les résultats des autres. Avant, `crise.py 1 4` ne gardait que les scénarios 1 et 4.

**Retiré**
- Les icônes par défaut d'Expo.

**Vérifié** (données synthétiques)
- Contrastes : toutes les paires de couleurs passent WCAG AA dans les deux modes.
- `npx tsc --noEmit` sans erreur, `npm test` 5/5, `npx expo-doctor` 20/20.
- Version web, largeur téléphone et tablette, en clair et en sombre : accueil, liste, saisie d'une copie, détail avec QR et diagnostic. Captures dans `docs/captures/identite/`.
- Feuille avec le logo : console de crise, scénario 1, 240/240 réponses justes ; scénario 4, crayon pâle 620/620, stylo foncé 660/660, 0 erreur non signalée. Ce sont les mêmes chiffres qu'avant.

**Pas vérifié**
- Sur un vrai téléphone. Les nouvelles icônes Android demandent une nouvelle fabrication de l'application.
- La zone `mobile/` était celle de DeepSeek (`AGENTS.md`). Claude l'a reprise pour ce travail, car l'API DeepSeek est payante. `AGENTS.md` n'est pas encore changé : c'est à l'équipe de le décider.

### 15/12/2026 — Dépôt GitHub privé et README

**Ajouté**
- `README.md` à la racine : présentation du projet, schéma de la chaîne, résultats des essais (marqués synthétiques), démarrage de chaque partie.
- Dépôt **privé** `tibakaramokochrist-ux/relais-naweil`, à la demande de l'équipe. Branches `main` et `deepseek` poussées.

**Vérifié**
- Le dépôt est bien privé.
- Aucune clé, aucun mot de passe, aucun `.env` dans tout l'historique (recherche de motifs de clés).
- Le dossier `cle/` de Dabord n'est pas dans le dépôt. `dabord/src/Cle.cs` ne contient que la clé **publique**.

**Pas vérifié**
- L'affichage du README sur la page GitHub : la page est privée et je ne l'ai pas ouverte.

### 15/12/2026 — Fusion des branches en une seule (`main`)

À la demande de l'équipe : tout le projet (correcteur, Dabord, mobile, design, docs) est maintenant sur la branche `main` du dépôt privé `relais-naweil`. Le code de Dabord y était déjà, dans `dabord/` ; le dépôt public `dabord` reste à part : il ne contient que la vitrine (README et captures), pas de code.

**Ajouté** (depuis la branche `deepseek`)
- Le journal de DeepSeek (`docs/journal-deepseek.md`) et une ligne du `.gitignore` mobile.

**Retiré**
- La deuxième version de l'identité visuelle du mobile, faite par DeepSeek en même temps que celle de Claude (thème, logo, icônes). Les deux faisaient la même chose ; on garde celle de `main`, reliée à `design/` (couleurs aux contrastes vérifiés, police libre, logo commun avec la feuille-réponse). La version de DeepSeek reste lisible dans l'historique Git (commit `3bd81e5`).

**Modifié** : à la demande de l'équipe, la ligne « Co-Authored-By: Claude » est retirée des messages de tous les commits (historique réécrit, contenu des fichiers inchangé). L'usage de Claude reste déclaré dans le tableau de déclaration ci-dessus, comme le demande le règlement.

**Vérifié** : types et tests du mobile (5 tests).

### 15/12/2026 — Fusion officielle de Dabord et Relais en un seul dépôt

À la demande de l'équipe, `relais-naweil` devient la seule source officielle de Dabord et de Relais.

**Ajouté**
- `dabord/public/` : le contenu du dépôt public `dabord` (README, licence, captures), **avec son historique** (versions 0.5 à 0.7), importé par fusion Git. La mention Claude a été retirée des messages importés.
- `dabord/signer.ps1` : le script de signature des versions, repris du dossier d'origine. Il ne contient aucun secret ; la clé privée reste hors de Git (`dabord/cle/`, exclu).
- `dabord/NOTES-CODE.md` : où vit désormais chaque chose.

**Gardé à part, volontairement**
- Le dépôt public `tibakaramokochrist-ux/dabord` : les Dabord déjà installés y cherchent leurs mises à jour. Le supprimer les casserait.
- L'édition Relais garde ses mises à jour coupées et son dossier de données, pour ne pas remplacer le Dabord installé chez les utilisateurs.

**Vérifié** : Dabord se fabrique, tests : 1 332 724 vérifications, 0 échec.

**Décision de l'équipe (15/12/2026)** : deux produits.
- **Dabord** reste le projet personnel de Regal, commencé avant le hackathon : dépôt public `dabord`, mises à jour, utilisateurs actuels. Il n'est pas modifié.
- **L'application combinée Dabord + Relais** vit dans ce dépôt, avec Dabord à l'intérieur et branché sur Relais. Elle aura un **nouveau nom, pas encore choisi**. En attendant, le nom affiché est défini à un seul endroit : `Edition.Titre` dans `dabord/src/App.cs`.

### 15/12/2026 — Lanceur en un clic (idée I13)

**Ajouté**
- `LANCER-RELAIS.bat` à la racine : un double-clic installe ce qui manque la première fois, puis ouvre un menu (démonstration, correction par caméra, feuille à imprimer, Dabord-Relais, console de crise).
- `outils/lancer.ps1` : le script appelé par ce fichier. Il cherche Python 3.10 ou plus récent (et propose de l'installer avec winget s'il manque), prépare `.venv`, installe les bibliothèques et fabrique `dabord/Dabord-Relais.exe` quand le code a changé.
- `correcteur/requirements.txt` : la liste des bibliothèques Python.

**Vérifié** : sur une copie neuve du dépôt, sur ce PC : installation complète en 31 s (bibliothèques prises dans le cache), menu, deuxième lancement sans réinstallation, console de crise (scénario 1 tient).

**Pas vérifié** : un autre PC, un PC sans Python, la caméra depuis le menu.

### 15-16/12/2026 — Lecteur universel : banc d'essai des IA de vision (banc terminé)

But : lire la photo de **n'importe quel sujet** et de **n'importe quelle copie manuscrite**, pas seulement les ronds du QCM, avec une IA qui tourne sur le PC du professeur, sans Internet.

**Ajouté**
- `correcteur/lecteur_ia.py` : le moteur. Il lance llama.cpp sur le PC, qui écoute seulement en local (127.0.0.1), et lui envoie l'image. Il survit aux pannes : si la puce graphique plante, il redémarre et refait l'image ; si elle replante, il passe sur le processeur.
- `correcteur/essais/fabriquer_lecteur.py` : 28 images d'essai **synthétiques**, toutes en version « scan » et « photo » (penchée, floue, ombre) :
  - 2 sujets imprimés (un QCM, un sujet à réponses ouvertes) ;
  - 12 copies écrites avec 6 polices manuscrites, avec les erreurs typiques d'élèves.
- `correcteur/essais/essai_lecteur.py` : essai 5. Il mesure la recopie (caractères justes), les réponses finales retrouvées et comparées par le calcul, la compréhension du sujet (questions retrouvées) et le temps.

**Premiers résultats** (données synthétiques, 15/12)
- GLM-OCR, sur 8 copies : **100 % des réponses bien lues**, recopie à 99-100 %.
- Le temps est de 23 à 32 s par page avec la puce graphique Intel Iris Xe (Vulkan), et de 90 à 110 s avec le processeur seul.
- **Incident** : le pilote Vulkan de la puce Intel a planté au milieu d'une image (« device lost »). D'où la reprise automatique ajoutée au moteur.

**Mesure complète** (16/12, 28 images, données synthétiques). Détail : `docs/RAPPORT-ESSAIS.md`, essai 5.
- GLM-OCR : 144/144 réponses bien lues, 86 s par copie sur le processeur.
- Qwen3-VL 2B : 139/144, et 100 % des questions des sujets retrouvées.
- Gemma 4 E2B : 142/144, 100 % des questions retrouvées, 40 s par copie sur la puce graphique, sans aucune panne. C'est le meilleur candidat pour la chaîne.
- Pannes du pilote graphique avec GLM-OCR et Qwen3-VL : rattrapées seules, aucune image perdue.
- Barème de compréhension corrigé : il refusait une question retrouvée sans « Exercice 1. ».

**Reste à faire**
- La chaîne complète : sujet → corrigé validé par le professeur → copies → comparaison → certitude de chaque réponse → diagnostic.
- Aller plus vite : la présentation dure 10 minutes en tout, et une copie prend 40 s au mieux.

**Pas vérifié**
- Aucune **vraie** copie d'élève. Une police manuscrite est plus régulière qu'une vraie écriture. Il faut 10 vraies copies, avec les noms cachés, pour savoir si ça marche vraiment.

### 16/12/2026 — Une seule application : Relais dans Dabord (idée I14)

Demande de l'équipe : fusionner les deux applications. Relais corrige les feuilles, analyse les erreurs et transmet les résultats ; Dabord organise le temps et fait les graphiques. Elles sont maintenant **une seule application**, `Dabord-Relais.exe`.

**Ajouté**
- `dabord/src/Classe.cs` : la lecture du bilan d'une classe à partir des fichiers du correcteur (`resultats.json` et paquets des élèves) : notes, vraies causes, notions maîtrisées, idées fausses, durée de lecture par copie. Aussi le lancement du correcteur Python sans terminal, et sa préparation une seule fois (`.venv` et bibliothèques).
- `dabord/src/FenetreClasse.cs` : la page **Classe** du professeur, dans le menu de Dabord :
  - correction à la caméra, puis paquets préparés tout seuls ;
  - graphique des notes, vraies causes, carte des notions de la classe, idées fausses repérées ;
  - envoi : dossier des paquets, fiches papier, et « Voir comme l'élève » qui ouvre le résultat dans l'espace élève ;
  - contrôle suivant (le sujet PDF s'ouvre, avec la raison de chaque question) ;
  - les 7 scénarios de la console de crise.
- Page « Aujourd'hui » : une carte du dernier contrôle (note, vrai blocage, séances de rattrapage du jour), là où la correction et le temps se rejoignent.
- Page « Progrès » : un graphique des notes des contrôles, à partir de deux contrôles reçus.
- Tests : 35 vérifications de la page Classe. La classe de démonstration est comparée à un calcul fait à part en Python, et une classe sans paquets ni sujet est testée elle aussi.
- `dabord/tests/Captures.cs` : mode `classe`, qui photographie la page en clair et en sombre.
- `Dabord-Relais.exe` à la racine : l'application complète, à lancer en double-cliquant. Elle se refait avec `dabord\build.ps1 -Sortie ..\Dabord-Relais.exe`.

**Retiré**
- `LANCER-RELAIS.bat` et `outils/lancer.ps1` (le menu texte de la veille), et le lanceur graphique `Relais.exe` essayé le 15/12, qui n'a jamais été enregistré. Ils sont remplacés par la page Classe.

**Vérifié** : fabrication, tests : 1 332 759 vérifications, 0 échec. Captures de la page Classe et de la carte « Aujourd'hui », en clair et en sombre. Commande du contrôle suivant essayée à la main.

**Pas vérifié** : la correction à la caméra lancée depuis la page Classe (pas de feuilles imprimées ici), un autre PC.

**Nouveau dépôt (16/12/2026)** : à la demande de l'équipe, l'application fusionnée est envoyée dans un nouveau dépôt **privé**, `tibakaramokochrist-ux/dabord-relais` (même historique). L'ancien dépôt `relais-naweil` est gardé tel quel, sans ces derniers enregistrements.

### 16/12/2026 — Nouvelle icône de l'application

**Ajouté** : `dabord/Dabord-Relais.ico`, fabriqué à partir du logo Relais du projet (`design/sorties/logo-tuile.png`, tiré de `design/logo.svg`), en 10 tailles de 16 à 256 pixels.
**Modifié** : `dabord/build.ps1` prend cette icône quand elle existe. L'exécutable, la fenêtre et l'icône près de l'horloge la reprennent. `Dabord.ico` (la coche jaune de Dabord) reste pour le Dabord d'origine.
**Vérifié** : planche des 10 tailles lisible, icône lue dans `Dabord-Relais.exe`, tests : 1 332 759 vérifications, 0 échec.
**Pas vérifié** : l'Explorateur de Windows peut garder l'ancienne icône en mémoire un moment.

### 16/12/2026 — Devoirs d'entraînement personnalisés et mini-interrogation (idée I15)

Demande de l'équipe : des devoirs d'entraînement réalistes, présentés comme les devoirs de lycée qu'elle a montrés en exemple, et une mini-feuille pour les interrogations.

**Ajouté**
- `correcteur/devoirs.py` : pour chaque élève, un devoir d'entraînement sur 20 points, avec son corrigé en dernière page :
  - en-tête : établissement à remplir, année scolaire, classe, durée, matière encadrée, numéro de l'élève ;
  - exercice 1 : vrai ou faux, en tableau ;
  - exercice 2 : tableau à choix A, B ou C ;
  - exercice 3 : relier, avec une réponse en trop ;
  - exercice 4 : situation tirée du rattrapage.
  Il vise les notions non acquises, en commençant par la vraie cause. Un élève sans lacune reçoit un devoir d'approfondissement. Le corrigé explique l'idée fausse derrière chaque mauvaise réponse.
- Une **interrogation écrite** de 10 minutes sur 10 points : deux sujets, A et B, sur une page A4 à couper, sur les lacunes les plus fréquentes de la classe, et le corrigé du professeur.
- `correcteur/essais/essai_devoirs.py` : essai 6 (voir le rapport d'essais).
- Page Classe de Dabord-Relais : bouton « Devoirs d'entraînement et interro », boutons « Tous les devoirs (PDF) » et « Interrogation (PDF) », et « Son devoir » pour chaque élève.

**Modifié**
- `correcteur/prochain_controle.py` : accord des noms féminins dans les questions (« Une pizza est coupée », « de la pizza »). Le tirage au hasard ne change pas : les sujets déjà fabriqués restent les mêmes, sauf ces mots.

**Choix** : aucun nom d'établissement réel ni emblème sur les feuilles. L'établissement est une ligne à remplir, ou se donne avec `--etablissement`.

**Vérifié** : essai 6, 0 faute (après correction de 38 réponses en trop ambiguës). Essai 4 toujours à 0 faute. Feuilles relues en image (élève faible, élève fort, interrogation, corrigé). Dabord : 1 332 759 vérifications, 0 échec. Page Classe photographiée.

**Pas vérifié** : un vrai enseignant n'a pas relu les devoirs. L'impression n'a pas été essayée sur une vraie imprimante. Les PDF de la classe de démonstration (13 Mo) ne sont pas enregistrés dans Git : le bouton les refait.

### 17/12/2026 — Exigences du cahier des charges : coût par élève, dernier mot au professeur, langue de l'élève

**Ajouté**
- `correcteur/economie.py` et `ressources/economie.json` : coût par élève et par an, simulation à 1 000, 100 000 et 1 000 000 d'élèves. **Estimation, pas une mesure** : chaque hypothèse dit si elle est mesurée par nos essais ou supposée (prix de la photocopie, de la webcam, du courant : à vérifier). Résultat avec les hypothèses de base : 270 F CFA par élève et par an, dont 0 F de logiciel et de serveur, le même à toutes les tailles. Le papier fait 96 % du coût. En lisant les cahiers avec l'IA locale, avec le téléphone du professeur et les QR : 0 F (option `--cahier --webcam 0 --sans-telephone 0`).
- `correcteur/avis.py` et bouton « Changer la cause » dans la page Classe de Dabord : le professeur remplace la cause trouvée par l'IA, ou l'annule (« Aucune lacune »), ou revient au choix de l'IA. La décision est gardée dans `avis-professeur.json` avec la cause proposée par l'IA, le paquet de l'élève est refait aussitôt, et l'élève lit « Cause choisie par ton professeur ». Le choix survit quand on refait tous les paquets.
- `correcteur/ressources/langues/dioula.json` : le message principal de la fiche papier aussi en dioula (police Ebrima de Windows, qui a les lettres ɛ, ɔ, ɲ). **Les phrases sont un brouillon écrit par une IA, non relu** : à faire corriger par un locuteur natif de l'équipe. Une autre langue s'ajoute en copiant le fichier.

**Modifié**
- `correcteur/paquet.py` : décision du professeur, langue de l'élève (`--langue`, dioula par défaut, `aucune` pour le français seul).
- Paquets et fiches papier de la classe de démonstration refaits (même date).

**Vérifié** : tests de Dabord 1 332 759 vérifications, 0 échec ; console de crise scénario 1 « tient » (240/240, 0 connexion) ; avis testé sur une copie de la démo (autre cause, aucune lacune, retour à l'IA, notion inconnue refusée) ; fiche papier dessinée et relue.
**Non vérifié** : le bouton « Changer la cause » cliqué dans la fenêtre (compilé et testé par le code seulement) ; la justesse du dioula.

### 17/12/2026 — Refonte demandée par l'équipe (vue du professeur)

**Ajouté**
- Trois profils au lancement : élève, professeur, administrateur. Le professeur et l'administrateur ont un code (empreinte SHA256 seulement). L'élève ne voit pas la page Classe ; la console de crise est réservée à l'administrateur (page « Crise »).
- Page Classe en onglets : « En bref » (notes, vraies causes, 3 choses à faire), « Notions » (à reprendre, fragiles, acquises), « Idées fausses » (une carte par notion, avec barres), « Élèves » (une carte par élève avec sa note, sa cause et qui l'a choisie).
- Page Progrès de l'élève : trois cartes côte à côte, « L'IA propose », « Ton professeur propose », « Le plus important maintenant » (le choix du professeur passe devant, la séance est déjà dans le programme, bouton Commencer). Notions en pastilles. L'explication n'est montrée que pour la prochaine séance.
- Devoirs d'entraînement au format des devoirs de lycée fournis par l'équipe : logo et établissement à gauche, cadre « Année scolaire / Durée / Classe » à droite, titre centré, « EXERCICE n : (points) ». L'exercice 4 est un vrai problème de la vie courante (marché, coopérative, classe) en 4 questions qui s'enchaînent ; son corrigé est calculé.

**Modifié**
- Programme : un rattrapage ou une révision est placé à son jour, jamais plus tôt (avant, toutes les séances s'empilaient le premier matin). Un paquet reçu en retard décale tout le plan au lieu de tout mettre aujourd'hui.

**Retiré**
- La phrase « Ce devoir est fait pour toi » en haut des devoirs (elle reste en pied de page).

**Vérifié**
- Tests Dabord : 1 239 131 vérifications, 0 échec (dont : séance à son jour, paquet en retard sur au moins 4 jours, 2 séances au plus aujourd'hui).
- Captures des pages Classe (4 onglets), Progrès (avec un avis du professeur sur une copie de la démo), choix du profil.
- Exercice 4 : 500 problèmes tirés au hasard, toutes les réponses du corrigé justes.

**Pas vérifié**
- Les boutons « Changer la cause » et le code du professeur cliqués dans la vraie fenêtre (seulement en capture et en test).
- `Dabord-Relais.exe` à la racine n'est pas reconstruit : le fichier était ouvert sur le PC. À refaire une fois l'application fermée.

### 17/12/2026 — Hypothèse principale et comparaison avec la méthode classique (essai 7)

**Ajouté**
- `docs/RAPPORT-ESSAIS.md` : section « Démarche scientifique » (hypothèse H1 et H0, variables, indicateurs, méthode conventionnelle de référence, protocole terrain), et essai 7.
- `correcteur/essais/essai_comparaison.py` et `resultats_essai7_comparaison.json` : simulation de 50 classes de 80 élèves virtuels. Trois méthodes de rattrapage avec le même budget, et quatre réglages des hypothèses.

**Résultat (simulation, pas réel)** : Relais corrige 55 % des lacunes, contre 26 % pour la révision collective et 48 % pour la révision individuelle des notions ratées. Il reste en tête dans les 4 réglages.

**Pas vérifié** : l'efficacité réelle d'une séance de rattrapage, qui est supposée. Le temps de correction à la main est une hypothèse. Il faut le protocole terrain décrit dans le rapport.

### 17/12/2026 — Dabord attirant pour l'élève, étape 1 : la récompense et la fête (idée I17)

Demande de l'équipe : rendre Dabord très attirant pour les élèves, idée par idée, sans toucher au travail des autres IA. Tout le nouveau code est dans deux fichiers neufs de la zone de Claude ; les fichiers existants ne reçoivent que quelques lignes de branchement. Fiches I17 à I21 ajoutées à `docs/STRATEGIE-100.md`.

**Ajouté**
- `dabord/src/Motivation.cs` (calculs, sans affichage, testés) : la phrase de récompense, le message de fête après une tâche, la comparaison « avant / après » de chaque notion entre les deux derniers contrôles.
- `dabord/src/FenetreMotivation.cs` (affichage) : une pluie de confettis de 3 s quand une tâche est finie (coupée si Windows demande moins d'animations), et la carte « Depuis ton dernier contrôle, tu as avancé » sur la page Progrès.
- Tests : 12 vérifications (récompense le matin et le soir, sans blocage pas de promesse de déblocage, montées et reculs, tri par date du contrôle).
- Captures : mode `motivation` de `tests/Captures.cs` (deux contrôles du même élève, puis la fête), en clair et en sombre.

**Modifié**
- Page Aujourd'hui : sous la tâche du moment, « Finis cette tâche et ta soirée est libre : réseaux et jeux débloqués » au lieu de seulement « restent bloqués ». Le blocage lui-même ne change pas.
- `Moteur.Terminer` annonce chaque tâche finie (événement `Fini`) ; le message « Tout est fait » est remplacé par le message de fête, qui dit ce qui reste.
- `dabord/build.ps1` : `Motivation.cs` entre dans le programme de test.

**Retiré**
- La phrase « Les réseaux et les jeux restent bloqués tant qu'elle n'est pas faite » de la carte du dernier contrôle (remplacée par « c'est par elle que tu avances »).

**Vérifié**
- Tests Dabord : 1 239 143 vérifications, 0 échec.
- Captures des pages Progrès, Aujourd'hui, de la fête et du message, en clair et en sombre.

**Pas vérifié**
- La fête dans la vraie fenêtre, après un vrai clic sur « J'ai fini la tâche » (seulement en capture).
- L'effet réel sur la motivation des élèves : aucun élève ne l'a encore essayé.
- Le premier contrôle des captures est fabriqué à partir de l'élève 001 de la classe de démonstration (synthétique).

### 17/12/2026 — Dabord attirant pour l'élève, étape 2 : la flamme qui pardonne et l'alerte de décrochage (idée I18)

**Ajouté**
- `dabord/src/Motivation.cs`, classes `Flamme` et `Decrochage` :
  - la flamme compte les jours de travail de suite : 10 minutes mesurées, ou une tâche finie ;
  - un jour manqué par semaine est pardonné (jour de grâce : coupure de courant, PC partagé, imprévu) ; deux jours manqués de suite, ou deux en moins de 7 jours, l'éteignent ;
  - le record sur les 60 jours gardés par Dabord ;
  - trois signaux de décrochage (flamme de 3 jours ou plus éteinte, travail de la semaine en baisse de plus de 60 %, au moins 2 rattrapages en retard de 2 jours). Un seul signal ne déclenche rien ; deux déclenchent la carte.
- `dabord/src/FenetreMotivation.cs` : la carte de la flamme sur « Aujourd'hui » (flamme dessinée, sans image ; 7 ronds pour la semaine, un cœur pour le jour pardonné) et la carte « On reprend doucement ? », qui donne ses raisons et dit qu'elle peut se tromper.
- Tests : 6 016 vérifications (dont 3 000 semaines tirées au hasard : jamais plus d'une grâce par semaine, flamme jamais plus longue que les jours travaillés).
- Captures : flamme avec un jour de grâce, et élève qui décroche, en clair et en sombre.

**Modifié**
- Page Aujourd'hui (`Fenetre.cs`) : 3 lignes pour placer les deux cartes.

**Vérifié**
- Tests Dabord : 1 245 159 vérifications, 0 échec.

**Pas vérifié**
- Les seuils (10 minutes, 60 %, 2 jours) sont des choix de départ : aucun vrai élève ne les a essayés.
- L'alerte n'arrive pas chez le professeur : elle reste sur le PC de l'élève, qui peut la montrer.

### 17/12/2026 — Dabord attirant pour l'élève, étape 3 : le chemin des notions (idée I19)

**Ajouté**
- `dabord/src/Motivation.cs`, classe `Chemin` : range les notions du dernier contrôle en colonnes par classe (CP à Terminale), relie chaque notion à ses prérequis, et place « Tu es ici » sur la vraie cause (ou, si elle est acquise, sur la première notion dont tous les prérequis sont acquis).
- `dabord/src/FenetreMotivation.cs` : la carte « Ton chemin, du CE2 à la 6e » sur la page Progrès. Village allumé = notion acquise ; trait plein = chemin déjà ouvert, pointillés = à ouvrir ; anneau jaune qui clignote sur « Tu es ici » (coupé si Windows demande moins d'animations).
- `EtatNotion.Prerequis` (`dabord/src/Apprentissage.cs`), lu dans le paquet.
- Tests : 9 vérifications (colonnes, « tu es ici », prérequis absents ignorés, prérequis de secours, lecture dans le paquet).

**Modifié**
- `correcteur/paquet.py` : chaque notion du paquet porte maintenant ses prérequis. Un ancien paquet reste lisible : Dabord cherche alors les prérequis dans le sujet du contrôle, s'il est sur le PC, sinon il range seulement les notions par classe.

**Vérifié**
- Tests Dabord : 1 245 168 vérifications, 0 échec.
- Paquet fabriqué par le correcteur modifié (élève 001 de la démo, synthétique) : prérequis présents et chemin tracé, en clair et en sombre.

**Pas vérifié**
- Les paquets de la classe de démonstration n'ont pas été refabriqués : ils n'ont pas les prérequis. Dans l'application lancée depuis le dossier du projet, Dabord les lit dans le sujet ; ce cas n'a pas été photographié (l'outil de photo tourne hors du projet).
- Un contrôle avec beaucoup de notions dans une même classe (le chemin devient haut).

### 17/12/2026 — Dabord attirant pour l'élève, étape 4 : les badges de relayeur (idée I20)

**Ajouté**
- `dabord/src/Motivation.cs`, classes `Aide` et `Relayeur` : les notions que l'élève peut expliquer (acquises au dernier contrôle, les plus avancées d'abord), l'aide notée (une par notion et par jour), 4 badges : Relayeur (1 aide), Relayeur confirmé (3), Grand relayeur (6), Pilier de la classe (10).
- `dabord/src/FenetreMotivation.cs` : la carte « Tu peux aider tes camarades » sur la page Progrès, avec confirmation (« Note-le seulement si c'est vrai ») et une fête quand un badge est gagné.
- Tests : 7 vérifications.

**Modifié**
- `dabord/src/Coeur.cs` : un champ `Aides` dans les données de l'élève (une ligne).
- La pluie de confettis est devenue une fonction à part (`Pluie`), utilisée par la fête et par les badges.

**Vérifié**
- Tests Dabord : 1 245 175 vérifications, 0 échec.
- Capture de la carte avec 3 aides (2 badges), en clair et en sombre.

**Pas vérifié**
- L'aide est déclarée par l'élève, sans contrôle : elle deviendra vérifiable avec les binômes d'entraide (idée I5).
- Le bouton cliqué dans la vraie fenêtre (seulement en test et en capture).

### 17/12/2026 — Dabord attirant pour l'élève, étape 5 : le blocage dans sa langue, à lire et à écouter (idée I21)

**Ajouté**
- `dabord/src/FenetreMotivation.cs` : dans le grand panneau de la page Progrès, le vrai blocage dans la langue de l'élève (aujourd'hui le dioula), avec l'étiquette « Brouillon, pas encore relu » ou « Relu par un locuteur », et un bouton « Écouter l'explication » quand une vraie personne l'a enregistrée.
- `dabord/src/Motivation.cs` : `LangueRelue`, qui ne montre jamais un brouillon comme relu.
- `correcteur/paquet.py` : la voix enregistrée (`ressources/langues/voix/<langue>/<notion>.wav`, 700 Ko au plus) est jointe au paquet de l'élève dont c'est la vraie cause, avec le nom de la personne (`voix_par`). Jamais de voix de synthèse.
- `correcteur/README.md` : comment relire le texte et enregistrer une voix.
- Tests : 5 vérifications dans Dabord (texte et voix lus, brouillon jamais montré comme relu, son illisible ignoré, paquet sans langue) ; essai du correcteur dans un dossier temporaire (voix jointe, voix trop grosse refusée, notion sans voix).

**Modifié**
- `dabord/src/Apprentissage.cs` : le bilan garde la langue, le statut, le texte et la voix.

**Vérifié**
- Tests Dabord : 1 245 180 vérifications, 0 échec.
- Capture de la page Progrès avec le dioula (lettres ɛ, ɔ, ɲ bien affichées). Le bouton « Écouter » de la capture utilise un son vide d'essai, marqué comme tel.

**Pas vérifié**
- **Aucune vraie voix n'est enregistrée, et le texte dioula est toujours un brouillon écrit par une IA, non relu.** Il faut un locuteur de l'équipe.
- La lecture d'un vrai son dans la fenêtre (seulement le chargement, en test).

`Dabord-Relais.exe` (racine) refabriqué le 17/12 après les étapes 1 à 5 : il contient la récompense, la flamme, le chemin, les badges et la langue. Pas encore ouvert pour l'essayer à la main.

### 17/12/2026 — La même démonstration pour une classe de Terminale (idée I22)

**Ajouté**
- `correcteur/evaluations/analyse-tle-01.json` : « Dérivation et exponentielle - Terminale », 10 notions de la 2de à la Tle reliées par leurs prérequis, 8 idées fausses, 20 questions à 4 choix (bonnes réponses placées au hasard). **Brouillon écrit avec une IA**, à faire relire par un professeur de Terminale.
- `correcteur/ressources/terminale-analyse.json` : explication, exercice et durée du rattrapage de chaque notion, conseil pour chaque idée fausse. Brouillon, même remarque.
- `correcteur/demo_classe.py` : fabrique une classe d'élèves **inventés** pour n'importe quel sujet, sans caméra, puis passe par le vrai programme (correction, diagnostic, paquets, fiches papier). `verite.json` garde la vraie lacune de chaque élève.
- Classe `correcteur/resultats/demo-TleD` : 40 élèves inventés, note moyenne 14,1/20, paquets en dioula, fiches papier.
- Dabord : le titre du chemin s'accorde (« du CE2 à la 6e », « de la 2de à la Tle »), avec 2 vérifications.
- `correcteur/README.md` : comment fabriquer une classe de démonstration.

**Vérifié**
- Les 18 questions de calcul vérifiées numériquement (dérivées, limites, signes, équations) ; les 2 questions de cours relues.
- Diagnostic sur la classe inventée : vraie lacune retrouvée pour 17 élèves sur 28 (61 %), données synthétiques.
- Fiche papier et page Progrès d'un élève de Terminale (élève 003 : bloqué sur « Propriétés de l'exponentielle », notion de 1re) : capture.
- Tests Dabord : 1 245 182 vérifications, 0 échec.

**Pas vérifié / limites**
- **Le contrôle suivant et les devoirs automatiques ne savent faire que les fractions** : lancés sur la classe de Terminale depuis la page Classe, ils fabriqueraient des questions de fractions. Pas corrigé ici, parce que `prochain_controle.py`, `devoirs.py` et `FenetreClasse.cs` étaient en cours de modification par une autre session au même moment.
- Le dossier `resultats/demo-TleD` n'est pas dans Git : `.gitignore` n'accepte que `demo-6eB`, et ce fichier ne se change qu'à la demande de l'équipe. La classe se refabrique en une commande (voir le README du correcteur).
- Aucun professeur de Terminale n'a relu le sujet ni les rattrapages.
- Correction : la carte « tu as avancé » comparait deux notions sur leur seul numéro (N3 des fractions avec N3 de Terminale). Elle exige maintenant le même nom (1 vérification de plus, 1 245 183 en tout, 0 échec).

### 17/12/2026 — Page Classe claire, éditeur du professeur, envoi rapide avec accusé de réception, code de l'élève

Demande de l'équipe (vue du professeur) : on ne voyait pas ce que représentaient « 12 copies, moyenne 13,3/20 », tout avait la même taille, les actions étaient collées au résumé, on ne savait pas de quel contrôle venait la note d'un élève, on ne pouvait pas modifier ce que l'IA propose, et il manquait l'envoi direct et le scan du code de l'élève.

**Ajouté**
- Haut de la page Classe : trois chiffres avec leur nom (« Moyenne de la classe, à ce contrôle », « Copies corrigées, n élèves sous 10/20 », « Ce qui bloque vraiment »), le contrôle et sa date en titre.
- Onglets en deux groupes : RÉSULTATS (En bref, Notions, Idées fausses, Élèves) et ACTIONS (Corriger, Devoirs et interro, Contrôle suivant, Envoyer).
- Onglet Corriger : les trois gestes dans l'ordre, chacun expliqué (à quoi sert la feuille-réponse, le choix du sujet, la caméra).
- Carte d'un élève : « Note au contrôle « Fractions - 6e », 15 déc. », ses notes aux autres contrôles de la classe et leur moyenne quand il y en a plusieurs ; tri « par numéro » ou « les plus en difficulté d'abord ».
- Éditeur du professeur (`dabord/src/FenetreEditeur.cs`) : devoir de chaque élève, interrogation (sujets A et B) et contrôle suivant. L'IA propose, le professeur modifie chaque texte et coche la bonne réponse, enregistre (les PDF sont refaits), ou revient à la proposition de l'IA. Ses changements ne sont jamais effacés quand on refait les devoirs.
- `devoirs.py` : chaque devoir et l'interrogation sont décrits en JSON (`entrainement/devoir-NNN.json`, `interrogation.json`) ; `--rendre DOSSIER` refait les PDF depuis ces fichiers. `prochain_controle.py --rendre` fait de même pour le sujet du contrôle suivant.
- Envoi rapide (`dabord/src/Envoi.cs`) : le PC du professeur sert les paquets sur le réseau local (Wi-Fi de l'école ou partage de connexion du téléphone, sans forfait Internet), port 8642. L'élève les prend depuis Dabord (« Recevoir de mon professeur ») ou depuis le navigateur de son téléphone. Accusés de réception par élève : « reçu » (fichier pris) puis « ouvert » (rangé dans son Dabord), gardés dans `envois.json`.
- Code de l'élève : Dabord affiche un QR code (« Mon code » : numéro + adresse, encodeur QR écrit dans `dabord/src/Qr.cs`, sans bibliothèque) ; la webcam du professeur le lit (`correcteur/code_eleve.py`, OpenCV) et Relais envoie le paquet directement à l'élève, qui répond quand il l'a rangé.
- Boutons Bluetooth (assistant de Windows), WhatsApp et clé USB dans l'onglet Envoyer.

**Modifié**
- Les gestes « Corriger », « Devoirs », « Contrôle suivant », « Feuille-réponse » ne sont plus dans le haut de la page mais dans leurs onglets. « Lues à la caméra en 0,3 s » n'est plus en haut (petite ligne dans l'onglet Corriger).

**Vérifié**
- Tests Dabord : 0 échec.
- QR code : relu par OpenCV pour des textes de 1 à 134 caractères ; un code d'élève est reconnu par `code_eleve.py`. La version 1 du QR (moins de 18 caractères) n'était pas relue : le code commence à la version 2.
- Réseau, sur ce PC : paquet pris (« reçu » noté), « ouvert » noté, élève inconnu et chemin piégé refusés, page pour téléphone, envoi après scan reçu identique.
- Éditeur : captures de tous les onglets ; modification enregistrée comme le fait l'application puis PDF refait, texte du professeur présent, proposition de l'IA gardée.

**Pas vérifié**
- Deux vrais appareils sur un vrai Wi-Fi ou partage de connexion (Windows demandera d'autoriser l'application dans le pare-feu la première fois).
- Le scan avec une vraie webcam devant un vrai écran.
- L'envoi par Internet entre deux réseaux différents : non fait volontairement, il faudrait un serveur (coût et souveraineté). L'envoi rapide marche sans Internet sur le même réseau.

**Pour l'application mobile (zone DeepSeek)** : même protocole. Prendre son paquet : `GET http://<adresse>:8642/paquet/<numéro>` ; dire qu'il est ouvert : `POST /ouvert/<numéro>`. Code de l'élève : QR `RELAIS|<numéro>|<adresse>:8643`, le professeur envoie le paquet par `POST http://<adresse>:8643/paquet`, réponse `ok`.

### 17/12/2026 — Écriture mathématique à l'écran : de vrais exposants

Demande de l'équipe : « Dériver e^u » se lit mal.

**Ajouté**
- `dabord/src/Motivation.cs`, classe `Ecriture` : sépare le texte normal des exposants (« e^u », « e^(3x) », parenthèses imbriquées), sans rien changer à un texte sans exposant ou mal formé.
- `dabord/src/Ui.cs` : tous les textes de Dabord passent par `Ui.T` ; un exposant y est posé en petit, collé en haut de la lettre (eᵘ, e³ˣ). Un seul endroit corrigé, tous les écrans en profitent.
- Tests : 6 vérifications.

**Vérifié**
- Tests Dabord : 1 245 189 vérifications, 0 échec.
- Captures de la page Progrès d'un élève de Terminale (titre, message en dioula, chemin, cartes, pastilles), en clair et en sombre.

**Pas vérifié**
- Les fiches papier et les PDF du correcteur écrivent encore « e^u » : ils sont dessinés par un autre programme (Python).
- Les infobulles gardent l'écriture avec « ^ ».

### 17/12/2026 — Console de crise : le scénario 7 donne le vrai coût

**Modifié** : le scénario 7 (« 1 million d'utilisateurs, budget -80 % ») ne dit plus « non chiffré ». Il reprend `economie.py` : 270 F par élève et par an pour 1 million d'élèves (270 434 667 F en tout, presque tout en photocopies), puis le mode économique quand le budget baisse de 80 % (réponses dans le cahier, téléphone du professeur à la place de la webcam, envoi par réseau ou Bluetooth) : 0,2 F par élève et par an, l'électricité du PC. Le texte affiché a ses accents.

**Vérifié** : `crise.py 7` → TIENT.

**Limite** : le mode cahier suppose que l'IA locale lit les réponses écrites ; cette lecture est moins sûre que la feuille à cases (voir le rapport d'essais).

### 17/12/2026 — Formules en LaTeX pour toutes les classes : correction à la source (idée I23)

Demande de l'équipe : que le problème « e^u » ne revienne sur **aucune** classe, au lieu de le corriger écran par écran.

**Cause trouvée**
1. Aucune règle d'écriture des formules dans le contenu : « e^u » était du texte simple, rien ne le vérifiait.
2. Chaque sortie (Dabord, fiches papier, sujet PDF, mobile) affichait le texte tel quel.
3. Tout avait été conçu et essayé avec les fractions de 6e, sans formule.
4. La correction d'avant (découpeur de « ^ ») devinait où finit l'exposant, et seulement dans Dabord.

**Ajouté**
- `correcteur/FORMULES.md` : la règle. Une formule s'écrit en LaTeX entre deux `$` (`$e^{u}$`, `$\frac{3}{4}$`, `$H_{2}O$`, `$\sqrt{2}$`), avec la liste des commandes connues.
- `correcteur/formules.py` : lecteur LaTeX (sans rien télécharger), **contrôleur** de contenu (`python formules.py <fichiers>`), texte simple (eᵘ, √2) et dessin des formules sur papier (exposants, indices, fractions empilées, racines).
- `paquet.fabriquer` appelle le contrôleur : un sujet, un rattrapage ou une langue mal écrits arrêtent la fabrication, avec l'endroit de la faute. Rien de mal écrit ne part vers les élèves.
- `correcteur/essais/formules-corpus.json` : jeu d'essai **commun** au correcteur et à Dabord (19 textes de plusieurs matières : fractions, exponentielle, suites, chimie, racines, unités, ensembles, dioula ; 10 textes mal écrits qui doivent être refusés). `essais/essai_formules.py` le passe et contrôle tout le contenu réel du projet.
- `dabord/src/Formules.cs` : le même lecteur en C#. `Ui.T` dessine les formules sur tous les écrans ; les infobulles reçoivent le texte simple. Un texte illisible s'affiche tel quel, Dabord ne plante jamais.
- Captures : mode `formules` qui dessine tout le jeu d'essai dans Dabord.

**Modifié**
- Fiches papier (`paquet.imprimer_fiches`) et sujet imprimé (`prochain_controle.imprimer_sujet`) dessinent les formules. Les colonnes A) B) C) D) gardent leurs espaces.
- Sujet de Terminale et rattrapages réécrits en LaTeX (mêmes questions, mêmes bonnes réponses), classe de démonstration refaite (40 élèves inventés, 17 vraies lacunes sur 28 retrouvées, comme avant).

**Retiré**
- Le découpeur qui devinait les exposants (`Ecriture`, dans `Motivation.cs`) et ses 6 vérifications.

**Vérifié**
- Essai formules (Python) : 37 essais dont 8 fichiers de contenu, 0 échec.
- Tests Dabord : 1 245 242 vérifications, 0 échec, dont le jeu d'essai commun (mêmes résultats qu'en Python).
- Regardé à l'œil : sujet imprimé de Terminale, fiches papier de deux élèves, page Progrès et Aujourd'hui en clair et en sombre, jeu d'essai complet dans Dabord.

**Pas vérifié / reste à faire**
- Application mobile : zone de DeepSeek. Elle doit suivre la même règle (`correcteur/FORMULES.md`) et passer le même jeu d'essai (`correcteur/essais/formules-corpus.json`).
- L'éditeur du professeur dans Dabord montre et enregistre le LaTeX tel quel ; il ne le contrôle pas encore pendant la saisie.
- Seules les commandes de la liste sont connues ; les autres sont refusées clairement, pas dessinées.

### 17/12/2026 — Dossier technique synthétique (livrable obligatoire)

**Ajouté** : `docs/DOSSIER-TECHNIQUE.pdf` (12 pages) et sa source `docs/dossier/dossier-technique.html` (le PDF se refait avec Edge : `msedge --headless --print-to-pdf`). Contenu demandé par la partie 11 du cahier des charges : spécifications, architecture (schéma), modèles d'IA, données, souveraineté, analyse des biais, résultats expérimentaux, faisabilité économique, plus les 7 scénarios, les limites et les outils déclarés.

**Vérifié** : chaque chiffre repris du rapport d'essais, du calcul des coûts ou des tests ; « synthétique » ou « simulation » écrit à côté de chaque résultat. Mise en page regardée à l'écran.

**Pas vérifié** : relecture par l'équipe ; impression papier. L'application mobile est décrite comme « en cours », sans chiffres (branche DeepSeek non fusionnée).

### 17/12/2026 — Devoirs, interrogation et contrôle suivant pour tous les sujets (plus seulement les fractions)

**Ajouté** : `correcteur/banque.py`. Sans générateur dédié, l'application fabrique elle-même les questions à partir de la **banque du sujet** (les questions de `evaluations/<id>.json`) : réponses mélangées, la bonne lettre et les pièges suivent ; tirage sans répétition dans un devoir. Il trouve aussi tout seul le fichier de rattrapages qui va avec le sujet.

**Modifié** : `devoirs.py` (fabricants du sujet, formules dessinées dans le PDF et jamais coupées, vrai ou faux et relier pour tout énoncé, exercice 4 = exercice de rattrapage du sujet), `prochain_controle.py` (fabricants du sujet), `paquet.py` (rattrapages trouvés d'après le sujet : avant, Dabord fabriquait les paquets de Terminale avec les rattrapages des fractions), Dabord : message « Pas encore disponible » retiré.

**Retiré** : le refus hors fractions (`sait_fabriquer`).

**Vérifié** : Terminale de démonstration, 40 devoirs + interrogation + contrôle suivant : 190 questions comparées au sujet, 0 réponse fausse ; PDF et corrigé regardés (formules en exposant). Fractions : essai des devoirs 0 faute sur 12 000 affirmations et 12 000 flèches ; contrôle suivant 0 faute. Dabord : 1 245 242 vérifications, 0 échec ; onglets de Terminale photographiés.

**Limite** : hors fractions, les énoncés ne changent pas (réponses mélangées seulement) ; l'exercice 4 n'a pas de réponse calculée, il est corrigé par le professeur.

### 17/12/2026 — Conseils pour l'application mobile, dans les règles de DeepSeek

**Ajouté**, à la demande de l'équipe, dans le dossier de DeepSeek (`MIAGE HACKTLON-deepseek`, `mobile/AGENTS.md`, non enregistré : DeepSeek l'enregistre avec son travail) : une partie « Conseils de Claude », classée par points. 1) Remplacer le diagnostic mobile (méthode simple, 42 % à l'essai 3) par la copie exacte du diagnostic bayésien (74 %), mêmes constantes, avec un jeu d'essai commun. 2) Lire les paquets `relais-paquet/1` et l'envoi rapide du PC (port 8642), pour garder le choix du professeur. 3) Tous les sujets : Terminale, formules LaTeX sur le jeu d'essai commun, idée de `banque.py`. 4) Essai sur un vrai téléphone en mode avion. 5) Parcours de démo en moins d'une minute. 6) Ne plus toucher `docs/STRATEGIE-100.md`, pour éviter les conflits.

**À faire par l'équipe** : fournir à DeepSeek le jeu d'essai du diagnostic (copies et causes attendues), et fusionner bientôt la branche `deepseek` (très en retard sur `main`).

### 17/12/2026 — Jeu d'essai commun du diagnostic (pour l'application mobile)

**Ajouté** : `correcteur/essais/corpus_diagnostic.py` et `correcteur/essais/diagnostic-corpus.json` (240 copies synthétiques, 120 par sujet : 6e fractions et Terminale). Pour chaque copie : les réponses et ce que `diagnostic.py` conclut (cause, certitude, probabilité de chaque hypothèse sans arrondi, état de chaque notion, idées fausses, notions à travailler). Le fichier donne aussi les constantes et les règles du calcul, pour recopier le diagnostic dans une autre langue. Cas limites inclus : tout juste, tout vide, tout faux, pièges partout, une lacune nette par notion.

**Vérifié** : relu avec `diagnostic.py` (`--verifier`) : 240 copies, 0 différence ; 205 avec une cause, dont 21 « piste à vérifier ». Le sujet de 6e embarqué dans le mobile est identique à celui du PC (notions, questions, bonnes réponses, pièges).

**Pas vérifié** : la version mobile elle-même (à écrire par DeepSeek).

### 17/12/2026 (soir) — Dabord-Relais en entier sur téléphone Android (branche `deepseek`)

À la demande de l'équipe, DeepSeek arrêté ; Claude reprend `mobile/` dans `C:\Data\MIAGE HACKTLON-deepseek` (branche `deepseek`, son travail en cours gardé) et transforme tout l'exe en application mobile : trois profils avec code, espace élève (Aujourd'hui, Progrès, Programme, Cours, Réglages, concentration), page Classe du professeur (en-tête, 8 onglets, copie d'un élève avec changement de cause, éditeur des questions, codes QR d'envoi, partage), console de crise. Détail dans `docs/journal-deepseek.md` de cette branche.

**Vérifié** : types et lint sans erreur, 14/14 tests (diagnostic 240/240 et paquets 12/12 identiques au PC, formules 19/19, 268 questions fabriquées justes) ; parcours regardés dans la version web à taille de téléphone. SDK Android installé sur le PC (`C:\Android\Sdk`, licences acceptées avec l'accord de l'équipe) pour fabriquer l'APK sans compte.

**APK (18/12/2026)** : `Dabord-Relais.apk`, 58 Mo, fabriqué sur le PC sans compte ni serveur (à la racine du dossier principal, pas mis dans Git). Processeurs arm64 et arm 32 bits. Signé avec la clé d'essai d'Android : si l'ancien APK fabriqué par EAS est installé, il faut d'abord le désinstaller. Android liste encore la permission Internet (ajoutée par les bibliothèques), mais le code de l'application ne fait aucun appel réseau.

**Refaire l'APK** : copier `mobile/` dans un dossier court (`C:\rd\m`, sinon les chemins dépassent 260 caractères), `npx expo prebuild --platform android`, mettre `sdk.dir` et `cmake.dir` (CMake 3.31.6) dans `android/local.properties`, puis `gradlew assembleRelease` avec le JDK 21.

**Pas vérifié** : l'APK sur un vrai téléphone (ouverture, caméra, mode avion) ; aucun téléphone n'était branché.

### 18/12/2026 — Guide à jour, PDF du code source et PDF des algorithmes

**Décision (fiche courte)** : critères C5 (architecture), C8 (rigueur) et livrables obligatoires ; coût faible, aucun risque pour la démo ; avis : faire maintenant, le guide est exigé par le règlement. Score estimé inchangé (70) : ce sont des documents, pas une nouvelle preuve.

**Ajouté** : `docs/CODE-SOURCE-EXPLIQUE.pdf` (organisation du code, fichier par fichier) et `docs/ALGORITHMES.pdf` (calculs pas à pas, exemple chiffré de l'élève 001) ; sources dans `docs/dossier/` (`code-source.html`, `algorithmes.html`, `style-code.css`, `fabriquer-pdf.ps1` pour les refaire).

**Modifié** : `README.md`, partie « Démarrer » réécrite (profils, 8 onglets de la page Classe, envois, console de crise, dépannage) et passages devenus faux retirés ; `correcteur/README.md` (devoirs et contrôle suivant pour tous les sujets).

**Corrigé** : `correcteur/avis.py` prenait toujours les rattrapages de fractions. Quand le professeur changeait la cause d'un élève de Terminale, l'élève recevait un rattrapage de fractions. Le fichier est maintenant trouvé d'après le sujet (`banque.ressources_pour`).

**Vérifié** : 572 changements de cause rejoués (440 en Terminale, 132 en 6e), 0 faute ; calcul de l'exemple refait et égal au programme ; toutes les pages des deux PDF regardées.

**Pas vérifié** : le guide suivi par quelqu'un d'autre sur un PC neuf ; relecture par l'équipe.

### 18/12/2026 — Présentation complète (22 diapositives)

**Décision (fiche courte)** : critère C9 (démonstration et défense) et livrable obligatoire ; coût faible, aucun risque pour la démo ; avis : faire maintenant. Score estimé inchangé (70) : c'est un support, pas une nouvelle preuve.

**Ajouté** : `docs/PRESENTATION-COMPLETE.pptx` : sept problèmes précis, notre réponse, l'avancement, puis chaque critère avec son algorithme, son code et sa preuve, les sept scénarios, les limites et la suite. Notes de l'orateur sur chaque diapositive. Diaporama personnalisé « Soutenance 4 min » (6 diapositives). Générateur `docs/presentation/faire-complete.js` et ses images `docs/presentation/images/`.

**Non modifié** : `docs/PRESENTATION-RELAIS.pptx` (15 diapositives), dont certains passages ne sont plus à jour (dioula, Terminale).

**Vérifié** : fichier ouvert dans PowerPoint, 22 diapositives regardées ; chiffres comparés au rapport d'essais ; noms de fonctions retrouvés dans le code ; captures refaites avec l'application actuelle.

**Pas vérifié** : durée à voix haute ; démonstration répétée avec une vraie webcam et de vraies feuilles ; relecture par l'équipe.

### 18/12/2026 — Corriger de vraies copies, écrites à la main

**Pourquoi** : l'équipe l'avait demandé dès le début et l'application ne corrigeait que des feuilles à cocher. Aucun professeur ne va transformer ses devoirs en QCM.

**Décision (fiche courte)** : critères C1 (ancrage), C2 (innovation) et C9 (démonstration) ; coût moyen, risque faible (la feuille à cocher reste intacte) ; avis : faire maintenant.

**Ajouté** : `correcteur/copies.py` (devoir du professeur, lecture, comparaison au corrigé, doutes signalés), `dabord/src/FenetreCopies.cs` (onglet Corriger : décrire son devoir, choisir les photos, vérifier avec la photo à côté), essai 8 (`essais/fabriquer_copies.py`, `essai_copies.py`, `essais_commun.py`), photos d'essai `essais/copies-demo/`, devoir de démonstration `evaluations/demo-devoir-6e.json`.

**Modifié** : `diagnostic.py` (chance de deviner plus faible quand il n'y a pas de choix A à D ; numéros de question du devoir), `banque.py`, `paquet.py`, `prochain_controle.py` (devoir suivant à écrire sur une copie, avec corrigé, sans cases à noircir), `Classe.cs`, `FenetreClasse.cs`, `Captures.cs` ; présentation, guide, PDF du code et des algorithmes, rapport d'essais.

**Outil** : GLM-OCR (Zhipu, licence MIT) avec llama.cpp, sur le PC, sans Internet. Déjà déclaré à l'essai 5.

**Vérifié** : 54 réponses bien lues sur 54 (9 copies fabriquées), aucune erreur cachée ; chaîne complète jusqu'aux rattrapages, aux devoirs et au contrôle suivant ; correction et refus par le professeur ; numéro en double refusé ; autre matière (français) avec deux pages par copie ; essai du diagnostic inchangé (74 % contre 42 %) ; tests de Dabord, 0 échec.

**Pas vérifié** : de vraies copies d'élèves ; un clic réel dans la fenêtre de choix des photos (écrans photographiés, programme lancé en ligne de commande) ; un autre PC.

### 18/12/2026 — Codes QR sur le PC du professeur

**Pourquoi** : essai de l'équipe sur un vrai téléphone ; le PC savait lire le code d'un élève, mais n'en montrait aucun.

**Ajouté** : onglet Envoyer, « Montrer les codes QR » (un code par élève, Précédent et Suivant). Feuille à cocher : tout le résultat est dans le code, sans réseau. Copie écrite à la main : le code donne l'adresse du paquet sur le Wi-Fi de la classe. `docs/CONSIGNE-MOBILE.md` : travail demandé à DeepSeek (réception Wi-Fi, emploi du temps, thèmes, simplicité).

**Vérifié** : les 52 codes des classes de démonstration relus par le code de l'application mobile, notes et causes identiques ; code relu à l'écran par OpenCV ; paquet pris par le serveur identique au fichier, accusé de réception noté ; tests de Dabord.

**Pas vérifié** : la lecture avec un vrai téléphone. La réception par Wi-Fi n'existe pas encore dans l'application mobile.

### 18/12/2026 — Les copies écrites à la main, à la caméra

**Pourquoi** : la promesse du projet est la correction à la caméra, et elle ne marchait qu'avec les feuilles à cocher (fiche courte : C2 et C9, coût faible, risque moyen à cause de la webcam ; avis : faire maintenant).

**Ajouté** : `correcteur/camera_copies.py` (prise automatique des pages), bouton « Montrer les copies à la caméra » dans l'onglet Corriger, essai 9.

**Modifié** : `copies.py` (image de webcam moins réduite, numéros d'élève mal lus mieux reconnus, énoncé recopié signalé), `FenetreCopies.cs`, message de la feuille à cocher, présentation, guide, PDF.

**Vérifié** : essai 9 sur vidéo fabriquée (53/54 en 1080p, 47/54 en 720p, 0 erreur non signalée), essais 8 rejoués sans IA, chaîne complète, tests de Dabord.

**Pas vérifié** : une vraie webcam et de vraies copies.

### 18/12/2026 — Vérification complète

**Vérifié sur une copie neuve du projet** : essais 1 à 9 (hors relecture par l'IA), console de crise (7 pannes, 7 tiennent), tests de Dabord et de l'application mobile (14 sur 14), parcours complet du bouton caméra dans l'application (webcam remplacée par une vidéo fabriquée).

**Corrigé** : utiliser la caméra retirait de la liste les copies déjà lues depuis des photos ; l'application demande maintenant « Ajouter » ou « Recommencer », et garde l'ancien travail. L'essai d'images tourne sur 40 images, comme dans le rapport. Le guide pointe vers la bonne présentation.

**Ajouté** : `correcteur/resultats/demo-devoir-6e/` (3 copies **synthétiques** déjà lues), pour que la démonstration marche sur un autre PC.

**À savoir** : le scénario 2 de la console de crise (coupure de courant) a pris de 2 à 4 minutes sur ce PC ; ne pas le lancer en direct.

### 18/12/2026 — Guide pour reprendre les ajouts I17 à I23 dans l'application mobile

Demande de l'équipe : expliquer dans `AGENTS.md` comment mettre dans l'application mobile tout ce que la session « Dabord attirant, Terminale, formules » a ajouté à l'exe.

**Ajouté** : `AGENTS.md`, partie 6 : liste des 14 ajouts avec leur source, leur place et leur état sur le téléphone, règles de calcul, textes, pièges et essais à reprendre. Aucun code de l'application n'a changé, le score non plus.

**Écarts trouvés sur le téléphone (branche `deepseek`), pas encore corrigés** : une seule grâce pour toute la flamme au lieu d'une par 7 jours (13 au lieu de 19 sur un cas) ; jamais de dioula après un code QR ; 8 textes mal écrits sur 10 transformés en silence par `lineaire` ; quelques textes montrent encore le LaTeX brut.

**Vérifié** : code du téléphone lu et exécuté sur ces cas, calcul de la flamme donné dans le guide essayé (7 cas sur 7), essais du mobile 14 sur 14, sujets, rattrapages et classe de Terminale identiques au PC.

**Pas vérifié** : un vrai téléphone, la lecture de la voix avec Expo.

### 18/12/2026 — Application mobile : Wi-Fi, thèmes du PC, verre liquide

**Décision** : Claude tient `mobile/` (relais avec DeepSeek, `docs/RELAIS.md`). Le `mobile/` de `main` est l'ancienne version : on part de la branche `deepseek` (celle de l'APK), dans la branche **`claude-mobile`**, dossier `C:\Data\MIAGE HACKTLON-claude`.

**Ajouté** : `coeur/wifi.ts` (adresses acceptées, délai de 8 s, accusé), `app/eleve/wifi.tsx`, `theme/palettes.ts` (palettes du PC et mélange personnel), verre liquide dans `ui.tsx` (`Fond`, `Verre`), choix de palette et d'effet dans `composants/Reglages.tsx`, plugin `expo-build-properties` (HTTP simple dans l'APK), essais `wifi.test.ts` et `themes.test.ts`.

**Modifié** : `ui.tsx`, `stockage.ts`, `_layout.tsx`, `eleve/_layout.tsx` (barre du bas en verre), `eleve/index.tsx`, `eleve/scanner.tsx` (code Wi-Fi), trois couleurs écrites en dur remplacées par celles de la palette.

**Vérifié** : 37 essais, `tsc`, lint ; navigateur (accueil, Aujourd'hui, Réglages avec palette Forêt, Wi-Fi). **.exe** : refabriqué depuis le code, 1 245 242 vérifications, 0 échec ; `Dabord-Relais.exe` (18/12 10:20) démarre et reste ouvert.

**Pas vérifié** : un vrai téléphone (flou du verre sur Android, Wi-Fi vers le PC, APK refait) ; les modules du .exe « qui ne démarrent pas » (en attente du nom du module) ; l'ancien `mobile/` de `main`, modifié plus tôt (non enregistré), à jeter ou à garder pour mémoire.

### 18/12/2026 — Application mobile : le système de progression (I17 à I20)

**Pourquoi** : demande de l'équipe, AGENTS.md partie 6 (reprendre dans le téléphone les ajouts de l'exe).

**Ajouté** (branche `claude-mobile`) : `coeur/motivation.ts` (réécriture de `Motivation.cs`), `composants/Fete.tsx` (message et 70 confettis, calmes si le téléphone le demande), `useTerminer.ts` (une seule façon de finir une tâche), cartes `CarteFlamme`, `CarteDecrochage`, `CarteDernierControle`, `CarteAvancees`, `CarteChemin`, `CarteRelayeur`, `tests/motivation.test.ts`.

**Modifié** : `etat.tsx` (minutes par jour et aides, anciennes sauvegardes lues sans rien faire), `LigneTache.tsx`, `concentration.tsx` (minutes entières comptées, fête), `eleve/index.tsx`, `eleve/progres.tsx`, `coeur/eleve.ts` (l'ancienne flamme est retirée : une seule grâce pour toute la série, au lieu d'une par 7 jours).

**Retiré** : la bulle 🔥 et l'ancienne `flamme` de `coeur/eleve.ts`.

**Vérifié** : 44 essais (flamme 7 cas sur 7 comme l'exe, 19 jours avec grâces, décrochage, avancées avec même nom et même numéro, chemin et titres, relayeur 1/3/6/10, jamais « débloqué »), types, lint sans erreur ; navigateur à 375 px : flamme 8 jours avec jour pardonné, carte du dernier contrôle, chemin du CE2 à la 6e avec « Tu es ici », badges, fête « Ta flamme : 9 jours » en cochant une tâche.

**Pas vérifié** : un vrai téléphone ; confettis (vus seulement par le message, pas à l'œil) ; carte de décrochage et « tu as avancé » à l'écran (seulement dans les essais, il faut un 2e contrôle) ; mode clair et largeur 360 de ces cartes. Non fait : I21a, I21b, I23a/b/c.

### 18/12/2026 — Application mobile : langue de l'élève et formules (I21a, I23a/b/c)

**Ajouté** (branche `claude-mobile`) : choix de la langue dans Réglages, texte en dioula aussi par code QR et Wi-Fi (`enLangue`, `langue-dioula.json`), étiquette « Brouillon, pas encore relu » (jamais retirée tant que le statut dit brouillon ou non relu), lecteur de formules réécrit d'après `Formules.cs` (`coeur/formules.ts`), composant `Formule.tsx` (fraction empilée, exposant, indice, racine), `tests/langue.test.ts`, test qui lit tous les JSON embarqués.

**Modifié** : `lineaire` ne devine plus, un texte mal écrit reste tel quel ; tables alignées sur l'exe (° ℂ, exposants o h m) ; noms de blocage et titres de tâches passent par `Formule`/`lineaire`.

**Vérifié** : 49 essais (19 formules justes comme le PC, 10 refusées et gardées telles quelles, tout le contenu embarqué bien écrit, langue identique au paquet du PC), types, lint sans erreur ; navigateur à 360 px : titre de tâche avec e³ˣ, fraction et racine, carte « En Dioula » avec l'étiquette brouillon.

**Pas vérifié** : vrai téléphone ; le dioula n'est pas relu par un locuteur ; la voix (I21b) n'est pas faite, aucune voix n'existe.

### 18/12/2026 — Langues écrites avec les lettres du français (demande de l'équipe)

**Pourquoi** : les caractères spéciaux (ɛ, ɔ, ɲ) sont illisibles pour un élève qui lit à voix haute comme en français.

**Modifié** : `correcteur/ressources/langues/dioula.json` réécrit avec les lettres du français (è, é, dj, tch, gn) ; 67 paquets de démonstration remis à jour (seul le texte de la langue change).

**Ajouté** : brouillons wolof, swahili, lingala (même format), copiés dans `mobile/src/donnees/`, proposés dans Réglages. Test : aucun caractère spécial, chaque langue reste un brouillon (50 essais).

**Pas vérifié** : aucune de ces langues n'est relue par un locuteur ; le swahili est le plus sûr, le dioula, le wolof et le lingala sont à relire en priorité, baoulé, bété, sénoufo et mooré non écrits faute de pouvoir les écrire sans erreur. La police Ebrima du PC n'est plus nécessaire pour ces textes.

### 18/12/2026 — Transfert téléphone ↔ PC par le Wi-Fi de la classe (dans les deux sens)

**Pourquoi** : demande de l'équipe, le partage de données entre téléphone et ordinateur doit marcher pour la soutenance.

**Ajouté** : PC (`dabord/src/Envoi.cs`) : `POST /retour/NUMERO` (JSON : minutes, flamme, tâches finies, dernier contrôle) et `POST /copie/NUMERO` (photo JPEG ou PNG, 15 Mo au plus) rangés dans `retours/` et `copies/` du dossier de la classe, avec « retour reçu » / « copie reçue » sur la carte de l'élève. Téléphone (branche `claude-mobile`) : écran « Envoyer au professeur » (retour, photo d'une copie, partage en texte), boutons « Partager mon résultat » et « Partager mon programme ». `Dabord-Relais.exe` refabriqué.

**Vérifié** : le vrai serveur du PC (exe de contrôle) contre le vrai code du téléphone, en boucle locale : prendre le paquet, dire « ouvert », envoyer un retour, envoyer une photo de 4 Mo (reçue octet pour octet), refuser un nom dangereux et un envoi vide ; `envois.json` à jour ; 54 essais du téléphone, 1 245 242 vérifications du PC, 0 échec.

**Pas vérifié** : un vrai téléphone sur un vrai Wi-Fi ; le pare-feu de Windows (au premier envoi, il demande d'autoriser Dabord sur le réseau privé : accepter) ; la caméra de la photo de copie ; le bon fonctionnement des copies déposées dans le lecteur de copies du correcteur (les fichiers sont dans `copies/`, à lire à la main). **L'APK avec tout cela n'est pas fabriqué** : la compilation plante par manque de mémoire (7,8 Go).

### 18/12/2026 — Mise à jour de l'application par câble USB, et fabrication de l'APK

**Pourquoi** : ne pas refaire l'APK (plus de 40 minutes et beaucoup de mémoire) à chaque modification ; demande de l'équipe : brancher le téléphone au PC et mettre à jour directement.

**Ajouté** (branche `claude-mobile`, 7292d8a) : `expo-updates` dans l'application, réglé sur `http://localhost:8650/manifest` (`app.json` : `runtimeVersion` « 1 », vérification au lancement, HTTP simple déjà autorisé) ; `mobile/outils/mise-a-jour-usb.mjs` (fabrique le code avec `expo export`, le sert sur le port 8650, `adb reverse`, ouvre l'application deux fois : télécharger puis appliquer) ; `mobile/outils/manifeste.mjs` (manifeste du protocole expo-updates) ; `tests/mise-a-jour.test.ts`.

**Limites** : ne change que le code et les images ; un composant natif ajouté oblige à refaire l'APK et à augmenter `runtimeVersion`. La mise à jour n'est pas signée (elle ne passe que par le câble, sur le PC de l'équipe).

**Fabrication de l'APK** : plusieurs échecs, aucun dû au code. Compilateur x86 planté faute de mémoire (42 min perdues) ; lanceur Gradle introuvable en PowerShell (à lancer depuis Bash) ; machine à court de mémoire à cause d'un processus `msedgewebview2` de 14 Go (pas le nôtre, libéré ensuite) ; leftover Expo et Kotlin que j'ai arrêtés. Réglages qui marchent : arm64 seulement (`-PreactNativeArchitectures=arm64-v8a`), 2 travaux en parallèle, Java à 2 Go, depuis `C:\rd\m`. **Compilation réussie** (18 min, 2 travaux en parallèle) : `Dabord-Relais-v2.apk` à la racine (38,6 Mo, arm64, pas dans Git). Contient le Wi-Fi dans les deux sens, les thèmes, le verre liquide, la progression, les langues, les formules et la mise à jour par câble.

**Vérifié** : types propres, lint sans erreur, 55 essais sur 55 (mobile) ; manifeste de mise à jour testé.

**Pas vérifié** : l'APK fini et installé ; le téléchargement et l'application réels d'une mise à jour sur un téléphone ; `adb reverse` avec le vrai téléphone (le débogage USB doit être allumé).

## À faire

- [ ] Essai avec de **vraies feuilles** imprimées et une vraie caméra (voir le protocole dans le rapport d'essais).
- [x] Diagnostic de chaque élève : remonter le graphe des notions jusqu'à la cause, avec un degré de certitude (première version, dans `mobile/`).
- [ ] Essayer l'application mobile sur un vrai Android et un vrai iPhone (Expo Go).
- [ ] Lecture des feuilles par la caméra du téléphone.
- [x] Envoi des notes et du diagnostic vers le Dabord de chaque élève : fichier paquet, envoi rapide sur le réseau local avec accusé de réception, code QR de l'élève scanné par la webcam, Bluetooth (assistant de Windows).
- [x] Dans Dabord : programme de la semaine adapté aux lacunes, et conseils de coach.
- [x] Identité visuelle, mode clair et sombre (défi design).
- [x] Partage par QR code (code de l'élève) et Bluetooth (assistant de Windows). Reste : essai entre deux vrais appareils, et le même geste dans l'application mobile.
- [x] Tableau de bord de l'enseignant : page Classe dans Dabord-Relais (notes, vraies causes, notions, idées fausses, envoi).
- [ ] Plan de classe du lendemain, binômes d'entraide.
- [x] Console de crise et test d'équité crayon pâle / stylo foncé.
- [x] Langue africaine (dioula, brouillon à faire relire par un locuteur) et calcul des coûts (`economie.py`, branché sur le scénario 7 de la console de crise).
- [ ] Dabord : plusieurs élèves sur un même PC (aujourd'hui, un élève par compte Windows).
- [ ] Faire relire les explications et les exercices de rattrapage par un enseignant.
