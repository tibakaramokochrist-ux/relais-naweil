# Stratégie 100/100 — tableau de score

Document commun à toutes les IA du projet et à l'équipe. Règles d'usage : skill `strategie-100` (`.claude/skills/strategie-100/SKILL.md`).

**Score estimé au 16/12/2026 : 62 / 100** (61 avant I16, 60 avant I15, 59 avant I14, 58 avant I1). E3 design est rempli ; E4 budget côté outils reste une question pour les organisateurs.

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

### C2 — Innovation scientifique et technologique : 9,5 / 15
- **Le jury attend :** de la valeur pédagogique apportée par l'IA. Une plateforme de cours, une gestion scolaire ou un chatbot branché sur une API ne suffisent pas.
- **On a :**
  - correction de plusieurs feuilles par vidéo, en 3 s ;
  - lecture de **n'importe quel sujet et de copies écrites à la main**, hors connexion (Gemma 4 E2B), corrigé proposé puis validé par le professeur ;
  - vraie cause cherchée dans les classes précédentes ;
  - contrôle suivant composé tout seul ;
  - coach qui relie le temps de travail aux notes.
- **Risque :** les correcteurs de QCM par caméra existent déjà, et le jury peut le savoir.
- **Il manque :** la lecture de **réponses écrites à la main** sur le téléphone, sans connexion, et un effet « waouh » démontrable en direct.

### C3 — Adaptation pédagogique et modélisation : 12 / 15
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
  - la détection du **décrochage** ;
  - une **différenciation pour toute la classe** de 80 : groupes et binômes (scénario 2).

### C4 — Fiabilité et contextualisation de l'IA : 5,5 / 10
- **Le jury attend :**
  - des ressources adaptées au programme et à la culture ;
  - une **vérification des connaissances, la traçabilité des sources** et la correction des erreurs générées (RAG, corpus validé…) ;
  - un **enseignant qui peut modifier ou invalider** les recommandations.
- **On a :**
  - questions générées justes par construction (0 faute sur 20 000) ;
  - les doutes sont signalés au lieu d'être devinés ;
  - le professeur **relit et valide le corrigé** avant toute note, et la transcription de chaque copie reste dans le résultat (trace) ;
  - les ressources ne sont pas générées par une IA.
- **Il manque :**
  - un **corpus validé** : nos ressources sont un brouillon, sans source citée ;
  - un **écran où le prof corrige ou invalide un diagnostic** ;
  - l'apprentissage à partir de ces corrections.

### C5 — Architecture et qualité du prototype : 7 / 10
- **Le jury attend :** une architecture modulaire documentée (composants, flux, modèles, stockage, évolution), l'accès hors connexion sur du matériel modeste ou partagé, et la **synchronisation avec gestion des conflits**.
- **On a :**
  - modules séparés (correcteur, Dabord, mobile), réunis sur PC dans **une seule application** : page « Classe » pour le professeur, journée et progrès pour l'élève (I14) ;
  - écritures sûres et journal de reprise ;
  - 1,3 million de vérifications automatiques dans Dabord, plus les essais ;
  - Git.
- **Il manque :**
  - un **schéma d'architecture** et le **dossier technique**, qui est un livrable obligatoire ;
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

### C8 — Rigueur scientifique et faisabilité économique : 3 / 8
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

### C9 — Démonstration et défense : 6 / 10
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

### I16 — Photo du sujet → corrigé validé → photo des copies → notes
- Critère(s) : **C2 (+2)**, **C4 (+1)**, C5 (+1), C9 (+0,5 estimé)
- Pourquoi le jury donnera ces points : à C2, il manque « la lecture de **réponses écrites à la main** sur le téléphone, sans connexion, et un effet « waouh » démontrable en direct ». À C4, « une **vérification des connaissances**, la traçabilité » et « un **enseignant qui peut modifier ou invalider** les recommandations ». Cette chaîne répond aux deux : l'IA propose, le professeur valide, la note est calculée.
- L'idée : le professeur photographie **n'importe quel sujet** (pas seulement notre feuille à cases). Le modèle local Gemma 4 E2B propose la liste des questions et le corrigé, dans un fichier JSON qu'il relit et corrige. Il le valide. Il photographie ensuite chaque copie ; le modèle recopie la réponse finale de chaque question, et **notre code compare par le calcul** (3/4 = 6/8 = 0,75), pas par le texte. Une réponse illisible ou ambiguë est déclarée « à vérifier par le professeur » : elle n'est jamais devinée.
- Coût : ~4 h pour la chaîne, plus ~15 min de calcul pour l'essai
- Risque : moyen (40 s par copie à l'essai 5, le modèle peut se tromper sur un corrigé — d'où la relecture humaine — et une écriture réelle est plus difficile qu'une police manuscrite).
- Rapport : ~0,9 pt/h estimé
- Contraintes : E1 respectée (essai sur images **synthétiques**, annoncé partout), E4 respectée (Gemma 4 Apache 2.0, llama.cpp, 0 F par copie, hors connexion), E2/E3 non concernées.
- Avis : **FAIRE MAINTENANT.** C'est exactement le trou de C2 : lire n'importe quelle copie, pas seulement nos ronds noircis. La validation par le professeur protège des erreurs du modèle, et le « jamais deviné » est un argument devant le jury.
- Résultat : chaîne livrée et mesurée sur **6 copies synthétiques** : 6/6 lues, notes justes 5/6, 34/36 questions d'accord, médiane **17,2 s/copie** (min 13,1 s, max 23,2 s, Gemma 4 E2B sur Vulkan, 23 s de chargement), aucune panne. Un seul passage par copie : le modèle transcrit, puis le code range les réponses par leur étiquette (« Ex 2 », « Exp 2 », « b) »...), sans rappeler le modèle ; le 2e passage n'est gardé qu'en secours pour une copie sans étiquette (essayé : 23,6 s). Le sujet synthétique est lu en **6 questions justes en 38 s**, validé sans correction. 1 rangement incomplet va « à vérifier » (jamais deviné) ; 1 réponse juste (1/2, police shadows) a été lue 1/3 et comptée fausse : erreur de transcription, que l'alignement par étiquette ne peut pas voir (il range, il ne relit pas). Gain estimé : **+1** (C2 +0,5 pour la lecture d'écriture manuscrite hors connexion sur le PC, C4 +0,5 pour le corrigé modifiable et la trace), score 62 ; la vitesse ne rapporte pas de point mais rend la démonstration et le téléphone plus crédibles. Non vérifié : vraies copies, téléphone, QCM.

### Gain total visé
Si I1 à I10 sont faits : **environ 88 à 92 / 100.** Les derniers points se gagnent à la démonstration, préparée et répétée (C9), et avec de vrais essais (C8).
