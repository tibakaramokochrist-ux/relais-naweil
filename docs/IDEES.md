# Idées pour éloigner le projet d'une application de gestion

Une application de gestion **range** des informations : notes, emploi du temps, tâches. Notre projet doit **comprendre** l'élève et **agir** sur son apprentissage. Chaque idée ci-dessous ajoute de la compréhension, pas du rangement.

| # | Idée | Ce qu'elle apporte au jury | Difficulté |
|---|---|---|---|
| 1 | **Le détecteur de cause** : remonter le graphe des notions jusqu'à la vraie lacune (« tu rates les additions de fractions parce que les fractions égales du CM2 ne sont pas acquises »), avec un degré de certitude | Cœur du critère « modélisation des connaissances » (15 pts) | Moyenne |
| 2 | **L'anti-coup de chance** : repérer l'élève qui réussit une question difficile mais rate ses prérequis, et qui a donc sans doute deviné. Le modèle de connaissance tient compte de la chance et de l'étourderie | Rigueur scientifique, rare dans un hackathon | Moyenne |
| 3 | **Le prochain contrôle sur mesure** : le système compose automatiquement le contrôle suivant, centré sur les erreurs de la classe, imprimable sur la même feuille-réponse | Boucle complète, de la correction à l'action | Faible |
| 4 | **La révision au bon moment** : Dabord programme chaque révision juste avant que l'élève oublie (révision espacée, courbe de l'oubli) | Science de l'apprentissage, pas de la gestion | Faible |
| 5 | **Le coach qui se sert des données de Dabord** : comparer le temps de concentration, l'heure des révisions et le temps d'écran avec les résultats (« tes notes montent quand tu révises le matin »). À présenter honnêtement comme des tendances, pas des causes | Seul Dabord peut le faire : c'est notre avantage | Moyenne |
| 6 | **L'explication adaptée à l'erreur** : pour chaque erreur de raisonnement, une explication et un exercice tirés d'un corpus validé par des enseignants, avec la source affichée. L'IA générative reformule, mais ne décide pas seule | Critère « fiabilité de l'IA » (10 pts) | Moyenne |
| 7 | **Les explications en dioula enregistrées par de vraies voix**, plutôt qu'une traduction automatique peu fiable | Critère « inclusion » (10 pts) | Faible si on trouve un locuteur |
| 8 | **La carte des erreurs** : l'inspection voit quelles erreurs dominent dans chaque école, sans aucun nom d'élève | Souveraineté et vision nationale | Moyenne |
| 9 | **La console de crise** : boutons pour couper Internet, couper l'IA, introduire un biais ou couper une synchronisation devant le jury | Prépare les 4 minutes de test surprise | Moyenne |

**Ma priorité :** 1, 3, 5 et 9. Elles transforment l'image d'« app de gestion » en « système qui comprend et qui agit ».

---

# Partage des données par QR code et Bluetooth — conception

**Statut : pas encore codé.**

## Le fonctionnement prévu
1. Après la correction, l'ordinateur de l'enseignant affiche **un QR code**.
2. L'élève le montre à la webcam de son Dabord, ou le scanne.
3. Le QR contient l'adresse de l'ordinateur de l'enseignant et une **clé à usage unique**.
4. Dabord se connecte et reçoit **uniquement son paquet** : sa note, son diagnostic et son programme de la semaine, chiffrés avec cette clé.

## Ce qu'il faut savoir honnêtement
- **Le Bluetooth n'est pas très rapide en débit,** de l'ordre d'un mégabit par seconde au mieux en pratique. Mais un paquet d'élève fait quelques kilo-octets, donc **le transfert lui-même prend moins d'une seconde**. Ce qui prend du temps, c'est la connexion : en général 1 à 3 secondes.
- **Windows peut exiger d'appairer les appareils** avant une connexion Bluetooth classique. Il faudra l'essayer sur deux vrais PC, ce que je ne peux pas faire seul.
- **Solution de secours sans aucun réseau :** un QR code peut contenir jusqu'à environ 2,9 Ko. Le paquet d'un élève, compressé, peut donc tenir **dans le QR lui-même**, sans Bluetooth ni Wi-Fi.
- Si l'école a un Wi-Fi local, il est plus rapide et plus fiable que le Bluetooth. Le QR peut alors donner l'adresse locale.

## Ordre de travail proposé
1. Le paquet dans le QR (fonctionne partout, facile à démontrer).
2. Le Wi-Fi local.
3. Le Bluetooth, testé sur deux vrais PC.
