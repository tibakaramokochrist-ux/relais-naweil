---
name: strategie-100
description: Stratégie « 100/100 » du projet Relais pour le NAWEIL Hackathon. À utiliser AVANT de commencer et APRÈS avoir fini toute amélioration, idée, fonction ou correction du projet, et quand l'équipe demande « qu'est-ce qu'on fait ensuite », « ça vaut combien de points », « c'est une bonne idée ? », ou une idée innovante. Note chaque idée sur le critère du barème qu'elle touche, donne un avis stratégique tranché et met à jour le tableau de score docs/STRATEGIE-100.md.
---

# Stratégie 100/100

Objectif de l'équipe : **100/100** au NAWEIL Hackathon. Chaque heure de travail doit rapporter des points. Ce skill est commun à toutes les IA du projet (Claude, DeepSeek, autres).

Le tableau de score vivant est **`docs/STRATEGIE-100.md`**. Le lire avant de proposer quoi que ce soit.

## Le barème officiel (cahier des charges, partie 12)

| Code | Critère | Points |
|---|---|---|
| C1 | Pertinence de la problématique et ancrage africain | 10 |
| C2 | Innovation scientifique et technologique | 15 |
| C3 | Adaptation pédagogique et modélisation des connaissances | 15 |
| C4 | Fiabilité et contextualisation de l'IA | 10 |
| C5 | Architecture logicielle et qualité du prototype | 10 |
| C6 | Souveraineté numérique et continuité hors connexion | 12 |
| C7 | Inclusion et équité algorithmique | 10 |
| C8 | Rigueur scientifique et faisabilité économique | 8 |
| C9 | Démonstration et défense des choix techniques | 10 |

Contraintes **éliminatoires**, hors barème :
- **E1 :** prototype fictif, résultats falsifiés ou simulation présentée comme réelle (disqualification) ;
- **E2 :** fonction centrale non démontrée ;
- **E3 :** défi design (identité originale, logo, mode clair et sombre, interface responsive, aucun modèle d'interface préconçu) ;
- **E4 :** budget zéro (aucune API, aucun abonnement, aucun composant payant).

Le détail de ce que le jury attend pour chaque critère est dans `docs/STRATEGIE-100.md`.

## Ce que l'IA doit faire

### Avant une amélioration : la fiche de décision

Écrire cette fiche dans la réponse, puis l'ajouter au registre de `docs/STRATEGIE-100.md` :

```
### [Nom court de l'idée]
- Critère(s) : C? (+x pts estimés), C? (+y)
- Pourquoi le jury donnera ces points : (citer l'exigence du cahier des charges visée)
- Coût : ~N h   Risque : faible / moyen / fort (ce qui peut rater)
- Rapport : points / heure = …
- Contraintes : E1 à E4 respectées ? (oui, ou ce qui coince)
- Avis stratégique : FAIRE MAINTENANT / FAIRE APRÈS [X] / ABANDONNER, en une ou deux phrases tranchées
```

Règles de notation :
- **Être honnête.** Un point estimé est un point que le jury peut vérifier pendant la démonstration ou dans le dossier. Une fonction non démontrable vaut 0.
- On ne dépasse pas le maximum d'un critère : vérifier ce qui reste à gagner dans le tableau.
- Préférer ce qui rapporte sur **plusieurs critères à la fois**.
- Une idée qui touche une contrainte éliminatoire passe avant tout le reste.
- Si l'idée est mauvaise, le dire et proposer mieux. L'équipe veut un avis, pas un oui automatique.

### Après une amélioration : mettre à jour le score

1. Dans `docs/STRATEGIE-100.md`, mettre à jour le score estimé du critère, avec la **preuve** : fichier, essai ou capture.
2. Passer l'idée du registre à « Faite », avec le gain réel, qui peut être inférieur à l'estimation.
3. Dire à l'équipe, en deux ou trois lignes : score avant → après, et le prochain meilleur coup.

### Quand l'équipe demande des idées

Proposer des idées **vraiment innovantes**, pas des fonctions d'application de gestion scolaire (le cahier des charges les juge insuffisantes). Une bonne idée :
- répond à une réalité africaine précise (classes de 80, 2 h d'Internet par jour, langue peu numérisée, 10 PC pour 300 élèves) ;
- utilise l'IA pour une vraie valeur pédagogique, que l'on peut démontrer ;
- marche **hors connexion et gratuitement** ;
- se démontre en moins d'une minute devant le jury.

Toujours classer les idées par **points par heure**, et dire laquelle faire en premier.

## Rappels

- Soutenance de 20 min : problématique et architecture (4 min), démonstration (7 min), test surprise du jury (4 min), questions (5 min). Chaque idée doit trouver sa place dans ce déroulé.
- Le jury valorise la reconnaissance des limites : une limite bien expliquée rapporte des points (C8, C9).
- Respecter `AGENTS.md` : zones de chaque IA, journal, déclaration des outils.
