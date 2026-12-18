# Stratégie 100/100 — tableau de score

Document commun à toutes les IA du projet et à l'équipe. Règles d'usage : skill `strategie-100` (`.claude/skills/strategie-100/SKILL.md`).

**Score estimé au 18/12/2026 : 72 / 100** (somme des critères ; 70 avant les copies écrites à la main, 68 avant I2, 67 avant I23, 65 avant I24, 64 avant I22, 63 avant I19, 62 avant I18, 61 avant I16, 60 avant I15, 59 avant I14, 58 avant I1). E3 design est rempli ; E4 budget côté outils reste une question pour les organisateurs.

Estimation honnête, faite par Claude : ce que le jury peut vérifier aujourd'hui, ni plus, ni moins.

---

## 1. Score par critère

### C1 — Pertinence et ancrage africain : 6 / 10
- **Le jury attend :** une vraie réalité africaine (inégalités d'accès, diversité des langues, contraintes d'équipement), traitée par un « écosystème inclusif, résilient, soutenable ».
- **On a :** un problème réel et chiffré, celui de l'enseignant qui a 4 classes de 80 à 100 élèves et ne peut pas corriger en détail. Exemples et prénoms locaux. Écoles sans PC prises en compte (fiches papier).
- **Il manque :**
  - des chiffres sourcés sur la Côte d'Ivoire : effectifs, taux d'équipement, Internet ;
  - un récit d'utilisateur réel, par exemple un vrai enseignant interrogé ;
  - la langue africaine (voir C7).

### C2 — Innovation scientifique et technologique : 11 / 15
- **Le jury attend :** de la valeur pédagogique apportée par l'IA. Une plateforme de cours, une gestion scolaire ou un chatbot branché sur une API ne suffisent pas.
- **On a :**
  - correction de plusieurs feuilles par vidéo, en 3 s ;
  - vraie cause cherchée dans les classes précédentes ;
  - contrôle suivant composé tout seul ;
  - coach qui relie le temps de travail aux notes.
- **Risque :** les correcteurs de QCM par caméra existent déjà, et le jury peut le savoir.
- **Fait le 18/12 (+2) :** le professeur garde son devoir, une IA locale lit les copies écrites à la main sur le PC, sans connexion. Preuve : essai 8, 54/54 sur 9 copies **fabriquées** (`docs/RAPPORT-ESSAIS.md`).
- **Il manque :** un essai sur de **vraies copies** (prochain meilleur coup), la même lecture sur le téléphone, et un effet « waouh » démontrable en direct.

### C3 — Adaptation pédagogique et modélisation : 14 / 15
- **Le jury attend :**
  - niveau initial, lacunes et prérequis non maîtrisés ;
  - profil mis à jour **dynamiquement** ;
  - parcours individualisés et difficulté ajustée ;
  - graphe, modèle probabiliste ou suivi des connaissances dans le temps (Knowledge Tracing) ;
  - **signaux de décrochage** ;
  - **limites et incertitude** des prédictions.
- **On a :**
  - graphe des prérequis du CE2 à la 6e ;
  - comparaison d'hypothèses bayésienne, avec certitude et contrôle du hasard ;
  - plan de rattrapage, révisions espacées et contrôle suivant ciblé (essai 3 : 74 % de causes justes, contre 42 % pour la méthode simple).
- **Il manque :**
  - un profil qui s'**accumule d'un contrôle à l'autre** (aujourd'hui, chaque contrôle est analysé seul) ;
  - que l'alerte de décrochage **arrive chez le professeur** : aujourd'hui elle s'affiche seulement chez l'élève (I18, `dabord/src/Motivation.cs`, classe `Decrochage`) ;
  - une **différenciation pour toute la classe** de 80 : groupes et binômes (scénario 2).

### C4 — Fiabilité et contextualisation de l'IA : 7 / 10
- **Le jury attend :**
  - des ressources adaptées au programme et à la culture ;
  - une **vérification des connaissances, la traçabilité des sources** et la correction des erreurs générées (RAG, corpus validé…) ;
  - un **enseignant qui peut modifier ou invalider** les recommandations.
- **On a :**
  - questions générées justes par construction (0 faute sur 20 000) ;
  - les doutes sont signalés au lieu d'être devinés ;
  - les ressources ne sont pas générées par une IA ;
  - le professeur **change ou annule la cause** trouvée par l'IA (la proposition de l'IA reste notée) et **modifie** les devoirs, l'interrogation et le contrôle suivant avant de les imprimer ou de les envoyer, ou revient à la proposition de l'IA (I24).
- **Il manque :**
  - un **corpus validé** : nos ressources sont un brouillon, sans source citée ;
  - l'apprentissage à partir de ces corrections.

### C5 — Architecture et qualité du prototype : 9 / 10
- **Le jury attend :** une architecture modulaire documentée (composants, flux, modèles, stockage, évolution), l'accès hors connexion sur du matériel modeste ou partagé, et la **synchronisation avec gestion des conflits**.
- **On a :**
  - modules séparés (correcteur, Dabord, mobile), réunis sur PC dans **une seule application** : page « Classe » pour le professeur, journée et progrès pour l'élève (I14) ;
  - écritures sûres et journal de reprise ;
  - 1,3 million de vérifications automatiques dans Dabord, plus les essais ;
  - une règle unique pour les formules de toutes les matières (LaTeX, `correcteur/FORMULES.md`), un contrôleur qui refuse le contenu mal écrit avant de l'envoyer, et un jeu d'essai commun au correcteur et à Dabord (I23) ;
  - Git.
- **Il manque :**
  - ~~un schéma d'architecture et le dossier technique~~ : faits (I2, `docs/DOSSIER-TECHNIQUE.pdf`) ;
  - les **conflits quand plusieurs personnes modifient les mêmes données** (scénario 6) ;
  - un PC partagé par plusieurs élèves.

### C6 — Souveraineté et continuité hors connexion : 9 / 12
- **Le jury attend :**
  - données portables, formats ouverts, possibilité de **changer de modèle d'IA** ;
  - hébergement local, continuité et migration ;
  - dépendances propriétaires et leurs coûts ;
  - provenance et limites des données ;
  - recommandations **explicables et contestables**.
- **On a :**
  - tout fonctionne sans Internet (console de crise : 0 connexion) ;
  - formats JSON ouverts ;
  - aucun fournisseur d'IA ;
  - un « Pourquoi » derrière chaque conseil.
- **Il manque :**
  - un document de **gouvernance des données** ;
  - la liste des dépendances (Windows, Google ML Kit…) avec leurs solutions de rechange ;
  - un bouton **« contester »** pour l'élève.

### C7 — Inclusion et équité algorithmique : 4 / 10
- **Le jury attend :**
  - **une langue africaine** en plus du français, avec la préservation du sens scientifique ;
  - le handicap, le niveau de lecture et l'équipement ;
  - la **comparaison de profils équivalents** et la correction des écarts.
- **On a :**
  - le biais crayon pâle trouvé et corrigé (17 erreurs, puis 0) ;
  - les fiches papier pour les élèves sans PC.
- **Il manque :**
  - **aucune langue africaine : c'est le plus gros trou du projet** ;
  - rien pour le handicap ni pour les faibles lecteurs ;
  - pas de comparaison d'équité entre groupes d'élèves.

### C8 — Rigueur scientifique et faisabilité économique : 5 / 8
- **Le jury attend :**
  - une **hypothèse**, des variables, des indicateurs ;
  - une **comparaison avec l'approche classique** ;
  - un protocole reproductible, avec le réel, le simulé et le projeté bien séparés ;
  - les **coûts : développement, exploitation, formation, connectivité, coût mensuel par élève** ;
  - une **simulation à 1 000, 100 000 et 1 000 000 d'utilisateurs** (coût, énergie, accessibilité).
- **On a :** 4 essais et la console de crise, avec le synthétique toujours signalé et les limites écrites.
- **Il manque :**
  - l'hypothèse formelle ;
  - la comparaison avec la correction à la main, mesurée ;
  - **le calcul des coûts et de l'énergie** ;
  - la simulation à trois échelles ;
  - tout essai avec de **vraies** feuilles.

### C9 — Démonstration et défense : 7 / 10
- **Le jury attend :** une démonstration convaincante en 7 min, la réponse au test surprise en 4 min, une défense des choix et la reconnaissance des limites.
- **On a :** une console de crise prête pour le test surprise, une chaîne complète qui tourne sur PC, et une identité visuelle propre (logo, mode clair et sombre) qui rend la démonstration lisible. Preuve : `docs/IDENTITE.md`. Tout se lance en un double-clic sur `Dabord-Relais.exe` (I13, puis I14).
- **Il manque :**
  - **pas encore essayé avec de vraies feuilles ni sur un vrai téléphone** ;
  - pas de scénario de démonstration répété ;
  - pas de support de présentation.

### Contraintes éliminatoires
| Code | État |
|---|---|
| E1 Honnêteté | Respectée : le synthétique est signalé partout. |
| E2 Fonction centrale démontrée | À sécuriser : faire une démonstration avec de vraies feuilles. |
| E3 Design | **Rempli le 15/12** : logo dessiné par l'équipe, icônes fabriquées depuis ce logo, palette claire et sombre aux contrastes vérifiés (WCAG AA), police libre, écrans larges. Preuve : `docs/IDENTITE.md`. Reste à voir sur un vrai téléphone. |
| E4 Budget zéro | Le produit est conforme. **L'API DeepSeek est payante.** L'abonnement Claude est une question à poser aux organisateurs. |

---

## 2. Registre des idées

Classé par **avis stratégique**, puis par **points par heure**. Avis rédigé par Claude le 15/12/2026.

### I1 — Identité « Relais » et mode sombre (défi design) — FAIT le 15/12
- Critère(s) : **E3** (éliminatoire), C9 (+1)
- Résultat : E3 rempli, C9 5 → 6. Détail et preuves : `docs/IDENTITE.md`. Non vérifié : vrai téléphone.
- Pourquoi : exigence imposée à toutes les équipes. Sans elle, on risque une pénalité sur toute la note.
- Coût : ~4 h   Risque : faible
- Avis : **FAIRE MAINTENANT.** Ce n'est pas un bonus : c'est le droit de concourir.

### I2 — Dossier technique et schéma d'architecture
- Critère(s) : C5 (+2), C6 (+1), C8 (+1)
- Pourquoi : c'est un livrable obligatoire (partie 11). Le jury note ce qu'il lit.
- Coût : ~3 h   Rapport : ~1,3 pt/h   Risque : faible
- Avis : **FAIRE MAINTENANT**, en même temps que le code. Beaucoup d'équipes le bâclent.

### I3 — Langue africaine par la voix : « explications vocales relayées »
- Critère(s) : **C7 (+3)**, C1 (+1), C4 (+1), C2 (+1)
- L'idée : aucune IA ne traduit bien le dioula ou le baoulé hors connexion, et une mauvaise traduction casse le sens scientifique. Alors **on ne traduit pas avec l'IA.**
  - Un enseignant ou un élève bilingue enregistre une seule fois, sur le téléphone, l'explication de chaque notion dans la langue locale.
  - Un deuxième locuteur la valide.
  - Le diagnostic envoie automatiquement à chaque élève l'audio de *sa* vraie cause.
  - Sur la fiche papier, un QR code ouvre l'audio sur n'importe quel téléphone de la famille.
  - Un petit glossaire des mots mathématiques en langue locale est relu par des humains.
- Pourquoi le jury donnera ces points : la langue africaine est **exigée** (partie 05, scénario 3), avec la « préservation du sens scientifique ». Notre réponse est honnête (validation humaine), sans connexion, et inattendue.
- Coût : ~5 h   Rapport : ~1,2 pt/h   Risque : moyen, il faut quelqu'un qui parle la langue pour la démo.
- Avis : **FAIRE MAINTENANT.** C'est le plus gros trou du barème, et cette réponse transforme une faiblesse en point fort.

### I4 — Le prof a le dernier mot : corriger, invalider, et l'IA apprend
- Critère(s) : **C4 (+3)**, C6 (+1), C3 (+1)
- L'idée : sur chaque diagnostic, le prof peut répondre « faux, la vraie cause est X ». Cette correction est enregistrée et tracée (qui, quand, pourquoi). Elle ajuste les probabilités de départ du modèle pour la classe. L'élève peut aussi contester.
- Pourquoi : c'est mot pour mot la partie 04 (« modifier ou invalider ») et la partie 07 (« possibilités de contestation »).
- Coût : ~4 h   Rapport : ~1,25 pt/h   Risque : faible
- Avis : **FAIRE MAINTENANT.**

### I5 — Le plan de classe du lendemain, pour 80 élèves
- Critère(s) : **C3 (+2)**, C1 (+1), C2 (+1)
- L'idée : à partir des vraies causes, le système fabrique pour le lendemain :
  - 4 à 6 **groupes de besoin** ;
  - des **binômes d'entraide** : un élève qui maîtrise la notion X avec un élève dont la vraie cause est X ;
  - une fiche par groupe.

  Le prof gère 80 élèves en 15 minutes de différenciation.
- Pourquoi : c'est le scénario 2, « différenciation compatible avec la gestion collective ».
- Coût : ~3 h   Rapport : ~1,3 pt/h   Risque : faible
- Avis : **FAIRE MAINTENANT.** Très démontrable : on montre la classe, puis le plan.

### I6 — Calcul des coûts et simulation à 1 000, 100 000 et 1 000 000 d'élèves
- Critère(s) : **C8 (+3)**, C6 (+1)
- L'idée : un petit outil qui calcule, à partir de **nos mesures** (secondes et énergie par copie, taille des paquets) et d'hypothèses écrites (prix du papier, des téléphones, de la formation), le coût mensuel par élève et la consommation à chaque échelle, avant et après une baisse de budget de 80 %.
- Pourquoi : c'est exigé presque mot pour mot (partie 08, scénario 7).
- Coût : ~3 h   Rapport : ~1,3 pt/h   Risque : faible
- Avis : **FAIRE MAINTENANT.** Peu d'équipes le feront sérieusement.

### I7 — Essai avec de vraies feuilles, et comparaison avec la correction à la main
- Critère(s) : C8 (+2), C9 (+2), C1 (+1), et sécurise **E2**
- L'idée : 20 personnes remplissent la feuille. On chronomètre la correction à la main et la correction par Relais, et on compare les erreurs des deux. C'est l'hypothèse principale, mesurée pour de vrai.
- Coût : ~3 h, plus l'aide de l'équipe   Risque : moyen, la lecture réelle peut révéler des problèmes, et c'est justement mieux de les voir avant le jury.
- Avis : **FAIRE AVANT LE 17/12.** Indispensable, et c'est l'équipe qui doit l'organiser.

### I8 — Lecture des réponses écrites à la main sur le téléphone (étage 1)
- Critère(s) : **C2 (+3)**, C9 (+1), C4 (+1)
- L'idée : une feuille à cases, puis la lecture de texte du téléphone, puis la comparaison intelligente avec le corrigé (3/4 = 0,75). Les réponses ne sont plus seulement des QCM.
- Coût : ~8 h, plus un vrai téléphone Android   Risque : **fort** (fabrication native, qualité de lecture réelle)
- Avis : **FAIRE APRÈS I1 à I6.** C'est le plus gros gain d'innovation, mais aussi le plus risqué. À commencer dès qu'un téléphone est disponible.

### I9 — Profil qui s'accumule et alerte de décrochage
- Critère(s) : C3 (+2), C7 (+1)
- L'idée : la maîtrise de chaque notion est mise à jour d'un contrôle à l'autre (suivi des connaissances dans le temps). Une alerte part quand la courbe casse, ou quand le temps de travail mesuré par Dabord s'effondre.
- Coût : ~3 h   Rapport : 1 pt/h   Risque : faible
- Avis : **FAIRE APRÈS I5.**

### I10 — Audit d'équité automatique dans la console de crise
- Critère(s) : C7 (+2), C4 (+1)
- L'idée : comparer des élèves aux réponses équivalentes mais de groupes différents (crayon pâle ou stylo, école rurale ou urbaine, filles ou garçons). Le diagnostic et la lecture doivent donner le même résultat. Afficher l'écart, et la correction quand il y en a un. On a déjà le premier cas, il faut l'étendre et l'afficher.
- Coût : ~2 h   Rapport : 1,5 pt/h   Risque : faible
- Avis : **FAIRE APRÈS I3.**

### I11 — Accessibilité : lecture à voix haute et mode « gros texte »
- Critère(s) : C7 (+1)
- Coût : ~2 h   Avis : **FAIRE SI LE TEMPS LE PERMET**, avec I1.

### I12 — Synchronisation à plusieurs sans conflit
- Critère(s) : C5 (+2), C6 (+1)
- L'idée : chaque changement est un événement daté et signé par appareil. La fusion se fait sans rien écraser, et les vrais conflits sont montrés au prof (scénario 6).
- Coût : ~5 h   Rapport : 0,6 pt/h   Risque : moyen
- Avis : **PLUS TARD.** On peut d'abord le défendre à l'oral avec le journal de reprise et l'import sans doublon, qui existent déjà.

### I13 — Lanceur en un clic — FAIT le 15/12
- Critère(s) : C9 (+0,5 estimé), C5 (+0,5 estimé)
- Pourquoi : la démonstration et le test surprise ne doivent pas dépendre de commandes tapées ; un coéquipier ou le jury lance tout sur un PC neuf.
- Coût : ~1 h   Risque : faible (PC sans Python : le lanceur propose de l'installer)
- Contraintes : E1 à E4 respectées (gratuit, hors connexion après la première installation).
- Avis : **FAIRE MAINTENANT** (fait).
- Résultat : `LANCER-RELAIS.bat` essayé sur une copie neuve du dépôt : installation, fabrication de Dabord-Relais, menu, console de crise (scénario 1 tient). Gain réel : **0 point affiché**, le score reste 59 ; c'est une réduction du risque de démonstration ratée. Non vérifié : un autre PC, un PC sans Python.

### I14 — Une seule application : Relais dans Dabord — FAIT le 16/12
- Critère(s) : C5 (+1), C9 (+0,5), E3 (cohérence de l'interface)
- Pourquoi : le jury attend un prototype cohérent et une « architecture modulaire documentée ». Deux logiciels d'aspect différent (un lanceur et Dabord) donnaient l'image de deux projets collés.
- Coût : ~3 h   Risque : faible (le correcteur Python ne change pas ; Dabord garde ses 1,3 million de vérifications)
- Rapport : 0,5 pt/h
- Contraintes : E1 respectée (la classe de démonstration est annoncée « élèves inventés » à l'écran), E2 à E4 respectées.
- Avis : **FAIRE MAINTENANT** (fait). C'était la demande de l'équipe, et la démonstration se fait désormais dans une seule fenêtre.
- Résultat : page « Classe » dans Dabord (notes, vraies causes, notions maîtrisées, idées fausses, envoi des paquets, contrôle suivant, console de crise) et carte du dernier contrôle sur « Aujourd'hui ». 35 vérifications de plus (classe de démonstration comparée à un calcul fait à part en Python). Le lanceur séparé (`LANCER-RELAIS.bat`, `Relais.exe`) est retiré. Gain estimé : **+1** (C5), score 60. Non vérifié : la caméra depuis la page Classe (pas de feuilles imprimées ici).

### I15 — Devoirs d'entraînement personnalisés et mini-interrogation — FAIT le 16/12
- Critère(s) : C3 (+1), C9 (+0,5), C1 (présentation des devoirs du système scolaire local)
- Pourquoi : le jury attend des « parcours individualisés » et une « difficulté ajustée ». Chaque élève reçoit un devoir papier sur ses propres lacunes, qui commence par la vraie cause. Il est présenté comme les devoirs qu'il connaît et peut être photocopié pour une école sans ordinateur.
- Coût : ~2 h   Risque : faible (les réponses sont calculées et vérifiées par l'essai 6)
- Rapport : 0,75 pt/h
- Contraintes : E1 respectée (classe de démonstration inventée, aucun nom d'établissement réel ni emblème), E2 à E4 respectées, tout hors connexion.
- Avis : **FAIRE MAINTENANT** (fait). Démonstration en 30 s : bouton « Devoirs d'entraînement et interro », puis « Son devoir » d'un élève faible et d'un élève fort, qui ne reçoivent pas le même devoir.
- Résultat : `correcteur/devoirs.py`, essai 6 (0 faute après correction de 38 ambiguïtés), boutons dans la page Classe. Gain estimé **+1** (C3), score 61. Non vérifié : avis d'un enseignant sur les devoirs.

### I16 — Hypothèse principale comparée à la méthode classique (essai 7) — FAIT le 17/12
- Critère(s) : C8 (+1), C3 (+0,5)
- Pourquoi : l'exigence 08 demande une hypothèse, des variables et des indicateurs, et une comparaison avec une approche conventionnelle, en séparant le réel, le simulé et le projeté.
- Coût : ~1 h   Risque : faible (tout est annoncé comme simulation)
- Avis : **FAIRE MAINTENANT** (fait). Une diapo de la présentation : « 55 % contre 26 % des lacunes corrigées, en simulation, et voici comment on le vérifiera en vrai ».
- Résultat : `docs/RAPPORT-ESSAIS.md` (démarche et essai 7). Gain estimé **+1** (C8), score 62.

### I17 à I21 — Rendre Dabord attirant pour l'élève (demande de l'équipe, 17/12)
Principe : un élève de 12 ans doit avoir envie d'ouvrir Dabord, pas seulement le subir. Chaque idée n'est gardée que si elle prouve aussi quelque chose au jury. Tout le nouveau code est dans `dabord/src/Motivation.cs` (calculs, testés) et `dabord/src/FenetreMotivation.cs` (affichage), un enregistrement Git par idée. **Interdit : un classement de la classe** (humilie les faibles dans une classe de 80, contraire à C7).

#### I17 — Le déblocage devient une récompense, et chaque progrès se voit — FAIT le 17/12
- Critère(s) : C3 (+0,5)
- Pourquoi : un parcours individualisé que l'élève abandonne ne sert à rien ; le message « Fais ta séance, tu gagnes ta soirée » et le « avant / après » sur une notion rendent le progrès visible.
- Coût : ~1 h   Risque : faible   Rapport : 0,5 pt/h
- Contraintes : E1 à E4 respectées.
- Avis : **FAIRE MAINTENANT**, avec I18 : presque gratuit, gros effet sur l'élève.
- Résultat : `dabord/src/Motivation.cs` et `FenetreMotivation.cs` (message de récompense, confettis, carte « tu as avancé » entre deux contrôles), 12 vérifications de plus. Gain réel : **+0,5 non compté**, le score affiché reste 62 (on ne compte que des points entiers que le jury peut voir). Non vérifié : un vrai élève.

#### I18 — La flamme qui pardonne, et l'alerte de décrochage — FAIT le 17/12
- Critère(s) : C3 (+2), C7 (+1)
- Pourquoi : le jury demande des « signaux de décrochage » (partie 05). La série de jours de travail garde 1 jour de grâce par semaine (coupure de courant, PC partagé) : on ne punit pas l'élève pour son équipement (C7). Quand elle casse et que le temps de travail s'effondre, l'alerte part, avec sa raison.
- Coût : ~3 h   Risque : faible   Rapport : 1 pt/h
- Contraintes : E1 à E4 respectées. Seuils écrits et présentés comme des réglages à valider sur le terrain.
- Avis : **FAIRE MAINTENANT.** Remplace I9 côté élève.
- Résultat : la flamme (jours de travail de suite, 1 jour de grâce par semaine, record, les 7 derniers jours) et la carte « On reprend doucement ? » quand 2 des 3 signaux sont là (flamme éteinte après 3 jours ou plus, travail en baisse de plus de 60 %, 2 rattrapages en retard). 6 016 vérifications de plus. Gain réel : **C3 +1** (12 → 13), score 63. C7 : +0,5 non compté. Limites : l'alerte reste sur le PC de l'élève (pas encore chez le professeur), les seuils ne sont pas réglés sur de vrais élèves.

#### I19 — Le chemin des notions — FAIT le 17/12
- Critère(s) : C3 (+1), C9 (+1)
- Pourquoi : le graphe des prérequis (CE2 à 6e) devient un chemin que l'élève parcourt : on voit d'un coup d'œil la modélisation des connaissances et la vraie cause.
- Coût : ~3 h   Risque : faible   Rapport : 0,7 pt/h
- Avis : **FAIRE APRÈS I18.**
- Résultat : carte « Ton chemin, du CE2 à la 6e » sur la page Progrès (une colonne par classe, un village par notion, traits des prérequis, « Tu es ici » qui clignote sur la vraie cause). Les paquets portent désormais les prérequis (`correcteur/paquet.py`) ; pour un ancien paquet, Dabord les lit dans le sujet s'il est sur le PC. 9 vérifications de plus. Gain réel : **C9 +1** (6 → 7 : le modèle des connaissances se montre en 5 secondes pendant la démonstration), score 64. C3 inchangé (le graphe existait déjà, il est seulement montré).

#### I20 — Les badges de relayeur (entraide) — FAIT le 17/12 (version simple)
- Critère(s) : C3 (+0,5), C1 (+0,5)
- Pourquoi : dans une classe de 80, l'élève qui maîtrise une notion peut expliquer à celui qui bloque. Le badge valorise l'entraide, pas la note.
- Coût : ~2 h   Risque : moyen (sans les binômes de I5, le badge se gagne sur la parole de l'élève)
- Avis : **FAIRE APRÈS I19**, en version simple ; à brancher sur I5 quand il existera.
- Résultat : carte « Tu peux aider tes camarades » sur la page Progrès : les notions acquises, un bouton « Je l'ai expliquée », 4 badges (1, 3, 6 et 10 aides). Une aide par notion et par jour ; le nom du camarade n'est pas gardé. 7 vérifications de plus. Gain réel : **+1 non compté** (C3 +0,5, C1 +0,5), le score reste 64. Limite : l'aide est déclarée par l'élève ; elle sera vérifiable avec les binômes de I5.

#### I21 — Entendre son blocage dans sa langue (I3 côté élève) — FAIT le 17/12 (sans voix enregistrée)
- Critère(s) : C7 (+1 à +3 selon la relecture humaine), C1 (+0,5)
- Pourquoi : le correcteur met déjà le message en dioula dans le paquet (brouillon IA **non relu**), mais Dabord ne l'affiche pas. L'afficher avec son statut honnête, et faire écouter l'explication enregistrée par une vraie voix.
- Coût : ~2 h   Risque : moyen (+3 seulement si un locuteur relit et enregistre)
- Contraintes : E1 : le statut « brouillon non relu » reste visible tant qu'il est vrai.
- Avis : **FAIRE APRÈS I20**, et demander à l'équipe un locuteur pour la relecture.
- Résultat : Dabord affiche le message dans la langue de l'élève sur la page Progrès, avec « Brouillon, pas encore relu » tant que c'est vrai. Le correcteur joint la voix enregistrée par une personne (`ressources/langues/voix/<langue>/<notion>.wav`) et Dabord la fait écouter. 5 vérifications de plus. Gain réel : **0 compté pour l'instant**, le score reste 64. **Prochain pas qui rapporte (C7 +2 à +3) : un locuteur du dioula relit le texte et enregistre « Fractions égales » (N5).** Ce n'est pas un travail d'IA : il faut l'équipe.

### I22 — La même démonstration pour une classe de Terminale (demande de l'équipe, 17/12) — FAIT en version courte
- Critère(s) : C3 (+0,5), C1 (+0,5), C9 (+0,5)
- Pourquoi le jury donnera ces points : il voit que le modèle des connaissances n'est pas écrit pour les fractions seulement. Le même diagnostic remonte d'une erreur de Terminale à une lacune de 1re ou de 2de ; c'est le même problème des classes chargées au lycée. Utile aussi au test surprise (« et pour un autre niveau ? »).
- Coût : ~3 h   Risque : moyen (questions de maths à écrire sans erreur ; le contrôle suivant et les devoirs, écrits pour les fractions, ne suivront pas tout de suite)
- Rapport : ~0,5 pt/h
- Contraintes : E1 : classe d'élèves inventés, annoncée comme telle ; sujet et explications marqués « brouillon, à faire valider par un professeur ». E2 à E4 respectées.
- Avis : **FAIRE MAINTENANT, en version courte** : sujet, explications, classe de démonstration et paquets. Le contrôle suivant et les devoirs pour la Terminale passent après.
- Résultat : sujet « Dérivation et exponentielle - Terminale » (10 notions de la 2de à la Tle, 20 questions vérifiées par le calcul), rattrapages, `correcteur/demo_classe.py` (classe d'élèves inventés pour n'importe quel sujet), classe `demo-TleD` de 40 élèves, paquets en dioula, fiches papier ; Dabord dit « de la 2de à la Tle ». Le diagnostic retrouve la vraie lacune de **17 élèves sur 28 (61 %, synthétique)**, contre 74 % en 6e. Gain réel : **C3 +1** (13 → 14 : le même modèle marche à un autre niveau), score 65. **Danger pour la démonstration :** les boutons « Contrôle suivant » et « Devoirs » de la page Classe fabriqueraient des questions de fractions pour cette classe ; ils ne doivent pas être montrés sur la Terminale tant qu'ils ne sont pas adaptés.

### I23 — Formules en LaTeX pour toutes les classes (demande de l'équipe, 17/12) — FAIT
- Critère(s) : C5 (+0,5), C9 (+0,5), sécurise **E2** pour tout niveau autre que la 6e
- Pourquoi : le contenu était du texte simple sans règle ; « e^u » s'affichait tel quel. Le problème aurait touché chaque nouvelle matière (exposants, indices de chimie, racines, suites). Le jury peut demander un autre niveau au test surprise.
- Correction à la source : une règle (LaTeX entre `$`, `correcteur/FORMULES.md`), un contrôleur qui refuse le contenu mal écrit avant toute fabrication, un afficheur par sortie (Dabord, fiches papier, sujet PDF), un jeu d'essai commun aux deux lecteurs.
- Coût : ~4 h   Risque : moyen (afficheur maison : seulement les signes courants, le reste est refusé clairement)
- Contraintes : E4 respectée (rien à télécharger). Mobile : zone DeepSeek, règle transmise.
- Avis : **FAIRE MAINTENANT.** Ce n'est pas un point de plus, c'est la condition pour montrer n'importe quelle classe sans risque.
- Résultat : C5 7 → 8 (68/100). Preuves : `correcteur/essais/essai_formules.py` (37 essais, 0 échec), tests Dabord sur le même jeu d'essai (0 échec), capture `formules` de Dabord, fiches papier et sujet de Terminale dessinés. C9 non compté : à confirmer en répétition. Reste : le mobile (DeepSeek) doit suivre la même règle.

### I24 — Page Classe lisible, éditeur du professeur, envoi rapide avec accusé de réception, code de l'élève (demande de l'équipe, 17/12) — FAIT
- Critère(s) : **C4 (+2)**, C6 (+0,5), C9 (+0,5), C5 (+0,5)
- Pourquoi le jury donnera ces points : le cahier des charges exige qu'un **enseignant puisse modifier ou invalider** les recommandations. Il le voit en direct : l'IA propose le devoir, l'interrogation et le contrôle suivant, le professeur corrige un texte, coche une autre bonne réponse, enregistre, et le PDF change ; il peut revenir à la proposition de l'IA. L'envoi rapide et le code QR de l'élève marchent sans Internet (réseau de la classe), avec un accusé de réception par élève.
- Coût : ~5 h   Risque : moyen (pas encore essayé entre deux vrais appareils)
- Contraintes : E1 : classes de démonstration annoncées comme telles. E4 : aucune bibliothèque téléchargée (QR écrit dans le projet). Pas d'envoi par Internet entre deux réseaux : il faudrait un serveur.
- Avis : **FAIT.** Le danger signalé dans I22 est fermé : pour un sujet autre que les fractions, les onglets Devoirs et Contrôle suivant disent « pas encore disponible » et Python refuse aussi.
- Résultat : voir `docs/SUIVI.md` (17/12, « Page Classe claire… »). Tests Dabord 0 échec, QR relu par OpenCV, circuit réseau essayé sur un PC, aller-retour de l'éditeur vers le PDF vérifié. Gain réel : **C4 +2** (5 → 7), score 67. Les demi-points (C5, C6, C9) ne sont pas comptés. **Prochain pas qui rapporte : essayer l'envoi et le scan sur deux vrais appareils pendant une répétition de la démonstration (C9), et faire relire un devoir par un enseignant (C4, C8).**

### I2 — Dossier technique synthétique et schéma d'architecture — FAIT le 17/12
- Résultat : `docs/DOSSIER-TECHNIQUE.pdf` (12 pages A4, source `docs/dossier/dossier-technique.html`). Il suit la liste du livrable obligatoire (partie 11) : spécifications et état de chaque exigence, schéma d'architecture et composants, modèles d'IA, données (provenance, synthétique signalé), souveraineté et dépendances, analyse des biais, résultats des essais 1 à 7, faisabilité économique (1 000, 100 000, 1 000 000 ; énergie ; budget −80 %), les 7 scénarios, limites, protocole terrain, outils déclarés. Chaque chiffre vient de `docs/RAPPORT-ESSAIS.md`, `economie.py` ou des tests.
- Gain réel : **C5 +1** (8 → 9 : schéma et dossier du livrable), **C8 +1** (4 → 5 : hypothèse, comparaison, coûts et trois échelles réunis dans le livrable). Score : somme des critères, 70. Non vérifié : relecture par l'équipe ; rendu du PDF regardé à l'écran, pas imprimé.
- Prochain pas qui rapporte : un essai sur de **vraies feuilles** (C8, E2), puis le mettre dans le dossier en le marquant « réel ».

### Gain total visé
Si I1 à I10 sont faits : **environ 88 à 92 / 100.** Les derniers points se gagnent à la démonstration, préparée et répétée (C9), et avec de vrais essais (C8).
