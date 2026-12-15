# Règles communes à toutes les IA du projet

Ce fichier est lu par OpenCode (DeepSeek ou autre) et par Claude Code (via `CLAUDE.md`). Toutes les IA qui travaillent sur le projet le suivent.

Projet : **Relais-Dabord**, pour le NAWEIL Hackathon (IA et systèmes éducatifs africains). Soutenance le 19/12/2026.

## 0. Objectif : 100/100 (règle prioritaire)

Chaque amélioration se décide **par les points qu'elle rapporte** au barème du hackathon.

- **Avant** toute amélioration : écrire la fiche de décision du skill `strategie-100` (`.claude/skills/strategie-100/SKILL.md`). Elle donne le critère visé, les points estimés, le coût, le risque, et un **avis stratégique tranché** (faire maintenant, faire après, ou abandonner).
- **Après** : mettre à jour le score et la preuve dans `docs/STRATEGIE-100.md`, puis annoncer à l'équipe le score avant et après, et le prochain meilleur coup.
- Donner son vrai avis, même s'il contredit la demande. Proposer des idées **innovantes**, gratuites et hors connexion, démontrables en moins d'une minute.

## 1. Qui travaille où

Deux IA travaillent **en même temps**, chacune dans son propre dossier et sur sa propre branche Git. Elles ne modifient jamais les fichiers de la zone de l'autre.

| IA | Dossier de travail | Branche | Sa zone (fichiers qu'elle modifie) |
|---|---|---|---|
| Claude (Claude Code) | `C:\Data\MIAGE HACKTLON` | `main` | `correcteur/`, `dabord/`, `docs/RAPPORT-ESSAIS.md` |
| DeepSeek (OpenCode) | `C:\Data\MIAGE HACKTLON-deepseek` | `deepseek` | `mobile/` |

- Besoin de changer un fichier hors de sa zone : ne pas le faire. L'écrire dans son journal (point 3), l'autre IA ou l'équipe s'en charge.
- `AGENTS.md`, `CLAUDE.md` et `.gitignore` ne se changent qu'à la demande de l'équipe.
- Quand une partie est finie, l'équipe fusionne la branche `deepseek` dans `main`. Une IA ne fusionne pas, ne réécrit pas l'historique (`rebase`, `reset --hard`, `push --force`) et ne pousse rien sur Internet sans l'accord de l'équipe.

## 2. Ce qui est interdit

- **Publier la clé de signature de Dabord** (dossier `cle/` de Dabord). Elle n'est pas dans ce projet et ne doit jamais y entrer. Le code de Dabord appartient à Regal : ne pas le mettre sur un dépôt public.
- Mettre des clés d'API, des mots de passe ou des fichiers `.env` dans Git.
- Mettre des données de vrais élèves dans Git (`correcteur/resultats/` est exclu, sauf la classe de démo synthétique).
- **Présenter une simulation comme un résultat réel** (règle du cahier des charges). Chaque essai dit s'il porte sur des données synthétiques ou réelles.
- Faire dépendre une fonction d'Internet ou d'une IA en ligne : tout doit marcher **sans connexion** (critère « souveraineté / hors connexion »). Une IA en ligne peut seulement être une option.

## 3. Le suivi (obligatoire)

Le règlement demande de déclarer ce qui est ajouté, et le jury peut lire l'historique.

- Chaque IA tient **son propre journal**, pour ne pas écrire dans le même fichier en même temps :
  - Claude : `docs/SUIVI.md` (journal principal et tableau de déclaration) ;
  - DeepSeek : `docs/journal-deepseek.md`.
- Pour chaque travail, noter ce qui est **ajouté**, **modifié** et **retiré**, et ce qui a été vérifié (ou pas).
- Un enregistrement Git par travail terminé, avec un message clair en français.

## 4. Qualité

- Une fonction n'est « finie » que testée. Dire ce qui n'a pas été vérifié (par exemple : pas essayé sur un vrai téléphone).
- Quand l'IA de lecture des copies n'est pas sûre, elle **signale** la réponse au professeur au lieu de deviner.
- Textes pour les élèves et les professeurs : français simple, avec les accents.
- Application mobile : suivre aussi `mobile/AGENTS.md` (règles Expo).
- Correcteur Python : `..\.venv\Scripts\python`. Dabord : C# 5 seulement (`dabord/build.ps1`), lancer les tests avec `-Tests`.

## 5. Le projet en bref

- `correcteur/` (Python, PC du professeur) : lecture des feuilles devant la caméra, diagnostic de la vraie cause d'une erreur, paquets élèves, fiches papier, contrôle suivant, console de crise.
- `dabord/` (C#, Windows) : l'application de l'élève, édition Relais. Elle reçoit les résultats et adapte le programme de la semaine, avec un coach.
- `mobile/` (Expo, Android et iPhone) : la même chaîne sur téléphone, sans Internet. Prochaine étape : lire les copies dans le téléphone (cases par question, lecture de texte sur l'appareil, puis petite IA de vision).
- `docs/` : suivi, rapport d'essais, idées.
