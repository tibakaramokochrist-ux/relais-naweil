# Rapport d'essais

Ce rapport explique comment chaque fonction a été testée, avec quelles données, et ce que les résultats prouvent ou ne prouvent pas.

> **Règle :** le cahier des charges interdit de présenter une simulation comme un résultat réel. Chaque essai indique donc s'il porte sur des **données synthétiques** (fabriquées par programme) ou **réelles**.

---

## Démarche scientifique : l'hypothèse principale

> Exigence 08 du cahier des charges : une hypothèse principale, des variables et des indicateurs, une comparaison avec une approche conventionnelle, un protocole reproductible, en distinguant le réel, le simulé et le projeté.

**Hypothèse principale (H1).** À temps de rattrapage égal, cibler chaque élève sur la **vraie cause** de ses erreurs, trouvée grâce au graphe des notions, corrige **plus de lacunes** que la remédiation classique. Et cela sans demander plus de temps au professeur.

**Hypothèse nulle (H0).** Le ciblage par la vraie cause ne fait pas mieux que de revoir les notions les plus ratées.

| | |
|---|---|
| **Variable indépendante** | La méthode de rattrapage : classique collective, classique individuelle ou Relais |
| **Variables dépendantes** | Part des lacunes corrigées ; note au contrôle suivant (sur 20) |
| **Variables contrôlées** | Mêmes élèves, même contrôle, même budget (2 séances de rattrapage par élève), même efficacité d'une séance |
| **Indicateurs secondaires** | Cause juste trouvée (essai 3) ; temps de correction par copie (essais 1 et 2) ; erreurs non signalées (biais, crayon pâle) |

**La méthode conventionnelle de référence** est ce que fait un professeur avec 80 copies : il note, repère les 2 notions les plus ratées par la classe, et les revoit avec tout le monde (« classique collective »). Une seconde référence, plus exigeante, donne à chaque élève les 2 notions où il a fait le plus de fautes (« classique individuelle »). À la main, elle est irréaliste pour 80 copies, mais elle isole l'apport du graphe.

## Essai 7 — Relais contre la méthode classique

**Données : entièrement synthétiques (simulation). Ce ne sont pas des résultats réels.**

### Comment on l'a fait
- 50 classes de 80 élèves virtuels. 20 % n'ont pas de lacune, les autres en ont une, tirée au hasard. Les élèves répondent comme dans l'essai 3.
- Chaque méthode donne 2 séances de rattrapage par élève.
- Modèle de rattrapage, qui est une **hypothèse à vérifier sur le terrain** :
  - une séance sur la notion qui manque vraiment la corrige 6 fois sur 10 ;
  - une séance sur une notion qui en dépend la corrige 15 fois sur 100 ;
  - une séance sur une autre notion ne change rien.
- Chaque élève repasse ensuite le contrôle.
- On fait varier les hypothèses pour voir si la conclusion tient.
- Programme : `correcteur/essais/essai_comparaison.py` (graines fixées, résultats identiques à chaque lancement). Résultats : `resultats_essai7_comparaison.json`.

### Résultats (note avant rattrapage : 13,9/20)
| Réglage | Classique collective | Classique individuelle | **Relais** |
|---|---|---|---|
| Référence | 26 % corrigées, 15,1/20 | 48 %, 15,8/20 | **55 %, 16,3/20** |
| Élèves différents du modèle | 23 %, 14,2/20 | 37 %, 14,5/20 | **41 %, 14,8/20** |
| Rattrapage indirect efficace (40 %) | 45 %, 16,3/20 | 59 %, 16,6/20 | **61 %, 16,7/20** |
| Rattrapage moins efficace (40 %) | 22 %, 15,0/20 | 35 %, 15,5/20 | **40 %, 15,8/20** |

### Ce qu'on en retient
- Dans les 4 réglages, Relais corrige le plus de lacunes : **2,1 fois plus** que la révision collective, la vraie méthode d'aujourd'hui, dans le réglage de référence. H0 est rejetée **dans cette simulation**.
- L'avance sur la méthode « individuelle » est plus faible, de +4 à +7 points. Elle diminue quand une séance indirecte devient efficace. L'essentiel du gain vient d'abord de **l'individualisation**, que seule la correction automatique rend possible pour 80 élèves, puis du graphe.
- **Limite importante :** les élèves virtuels suivent les mêmes hypothèses que le diagnostic, et le modèle de rattrapage est supposé. La simulation montre que l'idée tient sous ces hypothèses. Elle **ne prouve pas** l'efficacité réelle.

### Temps du professeur (projection, à mesurer)
- Mesuré (essai 2, synthétique) : 0,11 s de lecture par feuille. Il faut ajouter le temps de présenter la feuille à la caméra, estimé à environ 3 s. Pour 80 copies, cela fait **environ 5 min**.
- Correction à la main : hypothèse de 1 à 2 min par copie de QCM, soit **1 h 20 à 2 h 40** pour 80 copies. C'est une hypothèse, à mesurer avec un vrai professeur.

### Comment le vérifier en vrai (protocole terrain)
1. Deux classes de 6e comparables, même professeur ou même niveau, avec l'autorisation de l'établissement et des parents. Les élèves sont repérés par un numéro, sans nom.
2. Même contrôle de départ pour les deux classes.
3. Classe A : remédiation classique. Classe B : paquets et rattrapage Relais. Même temps de rattrapage : 2 séances.
4. Même contrôle suivant, une semaine après. On compare la progression des notes, la part des notions passées à « acquise », et le temps de correction chronométré.
5. Avec deux classes seulement, le résultat est un **premier signal**, pas une preuve statistique. On le dira.

---

## Essai 1 — Lecture d'images fixes

**Date :** 15/12/2026  **Données :** synthétiques  **Programme :** `correcteur/essais/essai_images.py`  **Résultats bruts :** `correcteur/essais/resultats_essai1_images.json`

### Comment on l'a fait
1. Le programme fabrique une feuille-réponse, puis la remplit avec un numéro d'élève et des réponses tirées au hasard (5 % de questions laissées vides).
2. Les ronds sont noircis comme au crayon : forme irrégulière, gris plus ou moins foncé, légèrement décalés.
3. La feuille est posée dans une image de caméra de 1280 × 720 pixels, puis abîmée :
   - feuille penchée (perspective) ;
   - éclairage inégal (ombre sur un côté) ;
   - flou de mise au point ou de mouvement ;
   - bruit du capteur et compression JPEG de mauvaise qualité.
4. Le correcteur lit l'image, et on compare avec les vraies réponses, que l'on connaît puisqu'on les a tirées.

Mêmes graines aléatoires pour tous les essais : on peut les refaire et obtenir les mêmes chiffres.

### Résultats (40 images par situation)

| Situation | Feuilles trouvées | Réponses lues justes | Réponses fausses non signalées | Temps par image |
|---|---|---|---|---|
| 1 feuille, conditions normales | 37 / 40 (93 %) | 740 / 740 | 0 | ~0,15 s |
| 1 feuille, conditions difficiles (+ traits parasites) | 24 / 40 (60 %) | 480 / 480 | 0 | ~0,16 s |
| 2 feuilles dans le même cadre | 56 / 80 (70 %) | 1 120 / 1 120 | 0 | ~0,17 s |
| 3 feuilles dans le même cadre | 60 / 120 (50 %) | 1 199 / 1 200 | **1** | ~0,19 s |

*Une image n'est comptée comme réussie que si toutes ses feuilles sont trouvées. Le temps varie d'une exécution à l'autre.*

*Relancé le 15/12 après le changement de la lecture des ronds (comparaison à l'encre de l'élève, voir la console de crise) : mêmes résultats, lecture plus rapide.*

### Ce qu'on en retient
- **Quand une feuille est trouvée, la lecture est presque parfaite** : 1 seule erreur non signalée sur 3 540 réponses.
- **Les échecs viennent du flou** : les repères des coins ne sont plus reconnaissables. Sur une image fixe floue, la feuille est perdue.
- C'est pour cela que le correcteur travaille sur une **vidéo** : sur les dizaines d'images où la feuille apparaît, il suffit de quelques-unes de nettes (essai 2).

**Correction faite après le premier passage :** repères agrandis et deuxième détection sur une image agrandie et rendue plus nette. Une feuille seule était trouvée dans 75 % des images au premier passage (sur 20 images), et dans 93 % après la correction (sur 40).

---

## Essai 2 — Feuilles qui défilent devant la caméra

**Date :** 15/12/2026  **Données :** synthétiques  **Programme :** `correcteur/essais/essai_video.py`  **Résultats bruts :** `correcteur/essais/resultats_essai2_video.json`

### Comment on l'a fait
1. On fabrique une séquence de caméra à 30 images par seconde, avec 30 élèves (numéros 001 à 030).
2. Chaque feuille **entre par la droite** en 0,3 s, **reste devant l'objectif** un moment en tremblant un peu (comme tenue à la main), puis **sort par la gauche** en 0,3 s. Pendant les mouvements, l'image est floue.
3. **Temps réel :** le correcteur ne traite que les images qu'il a le temps de traiter. S'il met 0,3 s sur une image, les 9 images suivantes sont perdues, comme avec une vraie caméra. Le temps de calcul est mesuré sur ce PC.
4. Pour imiter un ordinateur d'école plus modeste, on refait l'essai en comptant chaque calcul **deux fois plus long**.

### Résultats (30 feuilles par situation)

| Situation | Feuilles validées | Réponses justes | Fausses non signalées | Validation moyenne | Validation la plus lente | Durée pour 30 copies |
|---|---|---|---|---|---|---|
| 1 feuille à la fois, montrée 0,9 à 1,6 s | **30 / 30** | 600 / 600 | 0 | 0,11 s | 0,60 s | 65 s |
| 1 feuille à la fois, montrée vite (0,6 à 1 s) | **30 / 30** | 600 / 600 | 0 | 0,09 s | 0,27 s | 51 s |
| Ordinateur 2 fois plus lent | **30 / 30** | 600 / 600 | 0 | 0,17 s | 0,34 s | 65 s |
| 3 feuilles dans le même cadre | **30 / 30** | 600 / 600 | 0 | 0,31 s | 0,59 s | 25 s |

*La validation est comptée à partir du moment où la feuille est vue pour la première fois. Chiffres du second passage, après le changement de la lecture des ronds.*

### Ce qu'on en retient
- **L'objectif des 3 secondes est tenu** sur ce PC : une feuille est validée en moins d'une seconde.
- **Projection, pas mesure :** à ce rythme, 100 copies prendraient environ **3 à 4 minutes** une par une, et **1 minute et demie** par trois. Pour 400 copies, cela ferait 6 à 15 minutes au lieu de plusieurs heures à la main. C'est à vérifier avec de vraies feuilles.
- **Ordinateur lent :** au premier passage, une feuille sur 30 était manquée et une autre dépassait les 3 s (3,29 s). Depuis que la lecture est plus rapide, les 30 sont validées en 0,34 s au plus. Piste encore utile : un son quand la feuille est validée, pour que l'enseignant sache quand passer à la suivante.

---

## Essai 3 — Le diagnostic trouve-t-il la vraie cause ?

**Données : synthétiques.**

### Comment on l'a fait
- On fabrique des élèves dont on **connaît la lacune** : par exemple « ne maîtrise pas les fractions égales (CM2) ». Une notion fragile, ou qui dépend d'une notion fragile, reçoit une réponse juste 25 % du temps ; une notion solide, 90 % du temps.
- 200 élèves par lacune possible, plus 200 élèves sans lacune.
- On compare deux méthodes :
  - **avec le graphe des notions** : celle de RELAIS, qui compare les hypothèses ;
  - **méthode simple** : elle désigne la notion où l'élève a fait le plus d'erreurs.
- Programme : `correcteur/essais/essai_diagnostic.py`. Résultats : `resultats_essai3_diagnostic.json`.

### Résultats
| Élèves | Cause juste (graphe) | Cause juste (simple) | Fausses alertes chez les élèves sans lacune |
|---|---|---|---|
| Conformes au modèle (90 % / 25 %) | **74 %** | 42 % | 14 % |
| Différents du modèle (80 % / 40 %) | **45 %** | 29 % | 34 % |
| Deux lacunes à la fois | **71 %** | 61 % | — |

### Ce qu'on en retient
- Le graphe des notions aide vraiment : environ **1,7 fois plus de causes justes** que la méthode simple.
- Le diagnostic n'est pas toujours sûr. C'est pourquoi il affiche un **degré de certitude**, et dit « piste à vérifier » quand il hésite.
- Trois notions ont trop peu de questions pour être bien diagnostiquées : la fraction d'une quantité, l'addition avec des dénominateurs différents, et le passage au nombre décimal. Le contrôle suivant en tient compte.
- **Limite importante :** les élèves de l'essai sont fabriqués avec les mêmes hypothèses que le diagnostic. Le cas « différents du modèle » montre ce qui arrive quand ce n'est plus vrai : la qualité baisse nettement. **Seul un essai avec de vraies classes dira la vraie valeur.**

---

## Essai 4 — Les questions du contrôle suivant sont-elles justes ?

**Données : questions fabriquées par le programme, vérifiées par une autre méthode.**

### Comment on l'a fait
- On fabrique 2 000 questions pour chacune des 10 notions, soit 20 000 en tout.
- Pour chaque question, un second programme recalcule la réponse à partir du **texte** de la question, sans réutiliser le calcul du générateur.
- On vérifie que la réponse marquée comme bonne est juste, et qu'aucune autre réponse proposée ne l'est aussi.
- On vérifie aussi qu'il y a bien 4 réponses différentes, et que chaque piège renvoie à une erreur connue.
- Programme : `correcteur/essais/essai_generateur.py`. Résultats : `resultats_essai4_generateur.json`.

### Résultats
- Premier passage : **226 fautes sur 2 000** pour la notion « partager en parts égales ».
  - Quand l'élève prend exactement la moitié (3 parts sur 6), la part prise est égale au reste.
  - La bonne réponse était donc aussi marquée comme piège.
  - Le défaut a été corrigé.
- Après correction : **0 faute sur 20 000 questions.**
- Défauts trouvés en relisant le sujet imprimé, puis corrigés :
  - deux questions identiques ;
  - un accord faux (« Mariam … a-t-il pris »).

---

## Essai 5 — Une IA locale lit-elle n'importe quel sujet et n'importe quelle copie ?

**Données : images fabriquées par le programme. Copies écrites avec des polices manuscrites, pas par de vrais élèves.**

### Comment on l'a fait
- `correcteur/essais/fabriquer_lecteur.py` fabrique 28 images, chacune en version « scan » et en version « photo » (penchée, floue, ombre, compression JPEG) :
  - 2 sujets imprimés : un QCM et un sujet à réponses ouvertes avec un problème ;
  - 12 copies, avec 6 écritures et 2 élèves par écriture. L'élève B fait des erreurs typiques (`4/12`, `6/9`, `3,4`).
- Trois modèles gratuits tournent sur le PC du professeur avec llama.cpp, sans Internet (`correcteur/lecteur_ia.py`).
- PC d'essai : Intel i5-1155G7, 8 Go de mémoire, puce graphique intégrée Iris Xe, sans carte graphique.
- On mesure :
  - la recopie : la part de caractères justes ;
  - les réponses : notre code retrouve la réponse finale de chaque exercice dans le texte lu. On vérifie que c'est bien celle que l'élève a écrite, juste ou fausse ;
  - la compréhension : le modèle retrouve-t-il les questions du sujet ?
- Script : `correcteur/essais/essai_lecteur.py`. Résultats : `resultats_essai5_lecteur.json`.

### Résultats

| Modèle (licence, taille) | Réponses bien lues (scan / photo) | Caractères justes | Questions du sujet retrouvées | Temps médian par copie |
|---|---|---|---|---|
| GLM-OCR (MIT, 0,9 milliard) | **144/144** (72/72 / 72/72) | 99,7 % | ne sait pas le faire | 86 s (processeur) |
| Qwen3-VL 2B (Apache 2.0) | 139/144 (72/72 / 67/72) | 99,4 % | 100 % | 73 s (processeur) |
| Gemma 4 E2B (Apache 2.0) | 142/144 (72/72 / 70/72) | 98,3 % | 100 % | **40 s** (puce graphique) |

- **La puce graphique Intel n'est pas fiable avec tous les modèles.** Avec GLM-OCR et Qwen3-VL, le pilote Vulkan a planté dès la 1ʳᵉ ou la 2ᵉ image (« device lost »). Le moteur a redémarré, puis il est passé seul sur le processeur. Aucune image n'a été perdue. Avec Gemma 4, il n'y a eu aucune panne sur les 28 images.
- Une image a pris 25 minutes pendant la nuit, avec un calcul 25 fois plus lent : le PC s'était probablement mis en veille. Elle est comptée dans les résultats.
- Le barème « questions retrouvées » a été corrigé le 16/12. Il refusait une question retrouvée sans son préfixe « Exercice 1. », ou une question où 1 a) et 1 b) étaient regroupés. Les réponses des modèles n'ont pas changé, seul le comptage a changé.

### Ce qu'on en retient
- Sur ces images, une IA gratuite qui tient sur un PC d'école **lit des copies manuscrites et comprend un sujet**, sans Internet.
- **Gemma 4 E2B** fait les deux tâches, et c'est le seul qui reste sur la puce graphique : c'est le meilleur candidat pour la chaîne complète. GLM-OCR reste le plus précis pour recopier.
- **C'est trop lent pour un direct** de 10 minutes : 40 s par copie au mieux. Il faut lire les copies pendant la présentation, et accélérer (images plus petites, lecture zone par zone).

### Limite
- **Aucune vraie copie.** Une police manuscrite est bien plus régulière qu'une vraie écriture d'élève. Les chiffres réels seront plus bas. Il faut refaire cet essai sur au moins 10 vraies copies, avec les noms cachés.
- Les réponses du sujet ouvert sont courtes (nombres, fractions). Les réponses rédigées en plusieurs phrases ne sont pas encore mesurées.

## Essai 6 — Les devoirs d'entraînement sont-ils justes ?

**Données : devoirs fabriqués par le programme, vérifiés par une autre méthode. Aucun élève réel.**

### Comment on l'a fait
- On fabrique 3 000 devoirs d'entraînement, chacun sur 1 à 4 notions tirées au hasard, et 300 interrogations.
- Exercice 1 (vrai ou faux) : un second programme relit chaque affirmation, refait le calcul, et compare avec « Vrai » ou « Faux » du corrigé.
- Exercice 3 (relier) : chaque flèche du corrigé doit relier deux valeurs égales, et la réponse en trop ne doit aller avec aucune expression.
- Exercices à choix (devoir et interrogation) : 3 réponses différentes. La justesse des questions elles-mêmes est vérifiée par l'essai 4.
- Programme : `correcteur/essais/essai_devoirs.py`.

### Résultats
- Premier passage : **38 fautes**, toutes dans l'exercice « relier ». La réponse en trop avait parfois la même valeur qu'une bonne réponse, écrite autrement (2/6 et 1/3). L'exercice était donc ambigu. Le défaut a été corrigé.
- Après correction : **0 faute** sur 12 000 affirmations, 12 000 flèches et 300 interrogations.
- Défauts trouvés en relisant les feuilles imprimées, puis corrigés :
  - un accord faux (« Un pizza est coupé »), qui venait du générateur de questions ;
  - un devoir répétitif pour un élève qui n'a qu'une lacune (4 fois la même notion) ;
  - une consigne perdue dans l'exercice 4.

### Limite
- Les explications et l'exercice 4 viennent du corpus de rattrapage, **pas encore relu par un enseignant**.

---

## Essai 8 — La correction des copies écrites à la main

**Données : synthétiques.** 9 copies fabriquées avec 6 polices manuscrites, pas de vraies copies d'élèves.

### Comment on l'a fait
- `correcteur/essais/fabriquer_copies.py` : copies plus proches de la réalité que l'essai 5. Fractions posées à la verticale, calculs sur plusieurs lignes, numéro d'élève en haut, questions dans le désordre ou sautées, photo penchée avec une ombre.
- `correcteur/essais/essai_copies.py --ia` : le vrai programme (`copies.py`) lit les photos, puis on compare avec ce qui est écrit.
- Partie sans IA : on rejoue les 444 réponses lues à l'essai 5 par trois IA, et 12 écritures difficiles.

### Résultats
- **54 réponses bien lues sur 54**, aucune erreur cachée, 12 signalées au professeur. Numéro d'élève lu sur 9 copies sur 9.
- Temps : 38 s par copie en médiane (de 26 à 54 s), sur le processeur (Intel i5-1155G7, 8 Go).
- **Gemma 4 E2B, choisi à l'essai 5, est écarté pour lire les copies** : il lisait mal les fractions posées (« 8/8 » au lieu de 7/8). GLM-OCR les lit, et demande deux fois moins de mémoire.
- Couper le papier vide autour de l'écriture a réduit le temps : 85 s par copie avant, 38 s après.

### Limite
- **Aucune vraie copie.** Une police manuscrite est plus régulière qu'une vraie écriture : le résultat réel sera moins bon. C'est pour cela que le professeur valide chaque copie.
- Réponses courtes seulement. Les rédactions et les démonstrations sont jugées par le professeur.

## Essai 9 — Les copies écrites à la main, montrées à la caméra

**Données : synthétiques.** Vidéo fabriquée avec les 9 copies de l'essai 8 : la copie arrive, est tenue en tremblant un peu, repart. Une copie est montrée deux fois, deux copies se suivent sans pause. Programme : `correcteur/essais/essai_camera_copies.py`.

| Caméra | Pages prises seules | Numéros lus | Réponses bien lues | Mal lues sans signal | Temps par copie |
|---|---|---|---|---|---|
| 1080p | 9/9 | 9/9 | 53/54 | 0 | 47 s |
| 720p | 9/9 | 9/9 | 47/54 | 0 | 39 s |

- Au premier passage en 720p, 3 numéros sur 9 n'étaient pas reconnus (« N. 032 », « N 004 ») : corrigé.
- **Défaut trouvé et corrigé** : un élève qui recopie l'énoncé (« écris 3/4 sous forme décimale » : 3/4) avait juste, car 3/4 = 0,75. C'est maintenant signalé.
- Ni page blanche, ni image sombre, ni bruit ne déclenche de prise.
- **Limite** : jamais essayé avec une vraie webcam, une vraie main et une vraie copie. Les règles ont été ajustées sur ces mêmes copies.

## Console de crise — les pannes du cahier des charges

**Données : synthétiques.** Programme : `correcteur/crise.py`, que l'on peut lancer devant le jury. Résultats : `correcteur/essais/resultats_crise.json`.

### Comment on l'a fait
Chaque scénario fait tourner le **vrai programme** de bout en bout dans une situation de panne :

**caméra → correction → diagnostic → paquets → fiches papier → contrôle suivant → Dabord**

Pour couper Internet, le programme bloque toute connexion réseau et compte les tentatives.

### Résultats

| Scénario | Verdict | Ce qui a été mesuré |
|---|---|---|
| 1. Internet coupé, IA du fournisseur en panne | Tient | 0 tentative de connexion. 12 copies sur 12 corrigées, 12 paquets et le contrôle suivant fabriqués. Il n'y a aucun fournisseur d'IA. |
| 2. Coupure de courant pendant la correction | Tient | Coupure pendant la copie 18 sur 30. Les 17 copies déjà validées sont retrouvées dans le journal, et la ligne à moitié écrite est ignorée. Il faut remontrer 1 feuille. 30 copies sur 30 à la fin, aucune erreur. |
| 3. Synchronisation interrompue | Tient | 19 paquets coupés à différents endroits : les 19 sont refusés. L'ancien fichier reste entier. Les tests de Dabord passent, dont le réimport sans doublon. |
| 4. Biais : crayon pâle contre stylo foncé | Tient **après correction** | Au premier passage, le crayon pâle donnait **17 réponses fausses non signalées sur 500** (0 au stylo foncé). La lecture a été corrigée : chaque rond est comparé à l'encre de l'élève. Ensuite, 620 sur 620 justes au crayon pâle et 0 erreur. |
| 5. Classe de 80 élèves | Tient, de justesse sur les 3 s | 80 copies sur 80, montrées par 3 en 57 s, sans aucune erreur. Le diagnostic, les 80 paquets, les fiches et le contrôle suivant prennent environ 8 s. Une feuille a été validée en **3,09 s**, juste au-dessus de la limite, alors que le PC était chargé. |
| 6. 10 PC pour 300 élèves | Tient, avec une limite | Un seul PC suffit pour corriger. Les élèves sans PC reçoivent une fiche papier : 150 pages A4 pour 300 élèves. 300 paquets pèsent 1,4 Mo. **Limite :** Dabord ne gère qu'un élève par compte Windows. |
| 7. 1 million d'utilisateurs, budget −80 % | Tient, avec une limite | Ni serveur, ni abonnement, ni appel payant : 0 F par copie en calcul. **Non chiffré :** la distribution du logiciel, les photocopies, et le matériel (caméra). |

### Ce qu'on en retient
- La console a trouvé **un vrai biais**, qui a été corrigé : c'est exactement son rôle. Sans elle, les élèves qui écrivent au crayon pâle auraient eu des réponses comptées fausses sans que personne ne le voie.
- Les deux défauts de robustesse trouvés en préparant la console ont été corrigés :
  - les résultats n'étaient écrits qu'à la fin de la correction ;
  - un fichier pouvait rester à moitié écrit.
- Les temps dépendent de la charge du PC. La même lecture a pris de 0,11 à 0,44 s par image selon le moment.

---

## Limites de ces essais

- **Tout est synthétique.** Les vraies feuilles peuvent être froissées, pliées, tachées, mal photocopiées, ou remplies au stylo bleu clair. La vraie caméra peut avoir un autofocus lent ou un contre-jour.
- Les élèves de l'essai répondent au hasard, alors que de vrais élèves font des erreurs typiques. Cela ne change rien à la lecture, mais compte pour le diagnostic.
- Un seul ordinateur a servi aux mesures de temps.
- Le diagnostic (essai 3) est testé avec des élèves fabriqués selon ses propres hypothèses. Sa vraie valeur ne sera connue qu'avec de vraies classes.
- Les explications et les exercices de rattrapage n'ont pas encore été relus par un enseignant.

## Prochain essai : vraies feuilles (protocole)

1. Imprimer `correcteur/feuille-fractions-6e.pdf` en 20 exemplaires, puis les photocopier une fois, pour reproduire la qualité d'une photocopie d'école.
2. Faire remplir les feuilles par 10 à 20 personnes, au crayon et au stylo. Noter à part les vraies réponses de chacun.
3. Poser la caméra (webcam ou téléphone utilisé comme webcam) à 40-60 cm, face à la zone où l'on présente les feuilles.
4. Lancer :
   ```powershell
   cd "C:\Data\MIAGE HACKTLON\correcteur"
   ..\.venv\Scripts\python scanner.py --evaluation evaluations\fractions-6e-01.json --camera 0
   ```
5. Passer les feuilles une à une, chronométrer, puis comparer `resultats\fractions-6e-01\resultats.json` avec les vraies réponses.
6. Refaire l'essai avec un éclairage faible et avec 2 feuilles à la fois.
7. Reporter les résultats ici, en les marquant **réels**.
