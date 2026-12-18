<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="design/sorties/logo-nom-sombre.png">
    <img src="design/sorties/logo-nom-clair.png" alt="Relais" width="420">
  </picture>
</p>

<h3 align="center">Chaque erreur a une cause. Relais la retrouve.</h3>

<p align="center">
  Corriger une classe de 80 copies en quelques minutes, comprendre <b>pourquoi</b> chaque élève se trompe,<br>
  et lui remettre un programme de rattrapage. <b>Sans Internet, sans abonnement, sur le matériel de l'école.</b>
</p>

<p align="center">
  <img alt="Hors connexion" src="https://img.shields.io/badge/hors%20connexion-100%25-2E3A8C">
  <img alt="Budget" src="https://img.shields.io/badge/co%C3%BBt-0%20F%20CFA-EC7A4E">
  <img alt="Plateformes" src="https://img.shields.io/badge/PC%20%C2%B7%20Android%20%C2%B7%20iPhone-%E2%9C%93-1D7347">
  <img alt="Dépôt privé" src="https://img.shields.io/badge/d%C3%A9p%C3%B4t-priv%C3%A9-5B5E6E">
</p>

---

> **Projet pour le NAWEIL Hackathon** (IA et systèmes éducatifs africains), soutenance le 19/12/2026.
> Dépôt **privé** : il contient Dabord, une application de Regal écrite avant le hackathon, qui ne doit pas être publiée.

## Le problème

En Afrique de l'Ouest, un professeur de collège a souvent **80 élèves par classe** et plusieurs classes. Corriger prend des soirées entières. Quand les notes arrivent, on sait **qui** a raté, mais pas **pourquoi**.

Un élève qui rate l'addition de fractions n'a souvent pas compris une notion plus ancienne, par exemple les fractions égales, vues des années avant. Sans ce diagnostic, le rattrapage tombe à côté.

## Ce que fait Relais

```text
 Copie normale          Caméra et IA                 Diagnostic                Élève
┌──────────────┐      ┌────────────────────┐      ┌─────────────────┐      ┌──────────────────┐
│ l'élève      │ ───▶ │ une IA sur le PC   │ ───▶ │ remonte jusqu'à │ ───▶ │ rattrapage reçu, │
│ écrit comme  │      │ lit son écriture,  │      │ la vraie cause  │      │ programme de la  │
│ d'habitude   │      │ le prof. valide    │      │ de l'erreur     │      │ semaine, coach   │
└──────────────┘      └────────────────────┘      └─────────────────┘      └──────────────────┘
                                                          │
                                                          ▼
                                             Contrôle suivant fabriqué
                                             sur les lacunes de la classe
```

1. **Lire** : le professeur garde son devoir. Il montre les copies **écrites à la main** à la webcam : chaque page est prise toute seule. Une IA les lit sur son PC (environ 38 s par copie, sans Internet), et il valide avec la photo à côté. Pour un QCM, une feuille à cocher se corrige aussi en direct devant une webcam.
2. **Comprendre** : un graphe des notions (CE2 → 6e pour les fractions, 2de → Terminale pour l'exponentielle) remonte de l'erreur visible jusqu'à la notion qui manque, avec un **degré de certitude**. Les erreurs de raisonnement sont nommées, par exemple « inverse le numérateur et le dénominateur ».
3. **Rendre** : chaque élève reçoit son rattrapage par le réseau local (sans Internet), code QR, Bluetooth ou clé USB, ou sur une fiche papier découpable s'il n'a pas d'appareil. Le professeur peut changer la cause trouvée par l'IA.
4. **Relancer** : le programme de la semaine s'adapte à ses lacunes. Des devoirs corrigés, une interrogation et le contrôle suivant sont fabriqués sur les notions fragiles, et le professeur peut tout modifier.

> Quand l'IA n'est pas sûre, elle **le dit** et renvoie la question au professeur. Elle ne devine pas.

## Les trois parties

| Partie | Pour qui | Technologie | Dossier |
|---|---|---|---|
| **Correcteur** | le professeur, sur un PC | Python, OpenCV (repères ArUco), NumPy, Pillow | [`correcteur/`](correcteur/) |
| **Relais mobile** | professeur et élève, sur téléphone Android | Expo 58, React Native, Expo Router | [`mobile/`](mobile/) (première version ; la version complète est sur la branche `deepseek`, et n'a pas encore été essayée sur un vrai téléphone) |
| **Dabord, édition Relais** | **une seule application** pour l'élève (son temps, sa concentration, ses progrès) et le professeur (page « Classe » : correction, analyse, envoi), sur un PC Windows | C# 5, WPF, sans dépendance | [`dabord/`](dabord/) |

Tout tourne **sur l'appareil**. Aucun service payant, aucune IA en ligne.

## Résultats des essais

> ⚠️ Tous ces chiffres viennent de **données synthétiques** fabriquées par nos programmes. Ce n'est **pas** un essai sur le terrain. L'essai avec de vraies feuilles est prévu. Détail : [`docs/RAPPORT-ESSAIS.md`](docs/RAPPORT-ESSAIS.md).

| Essai | Résultat |
|---|---|
| **Copies écrites à la main** (9 copies, 6 écritures imitées, fractions posées) | **54/54** réponses bien lues, aucune erreur cachée, 26 à 54 s par copie |
| **Copies montrées à la caméra** (vidéo fabriquée, 9 copies) | 9/9 pages prises seules ; **53/54** réponses bien lues en 1080p, 47/54 en 720p ; toutes les mauvaises lectures signalées |
| Feuille à cocher, images (1 feuille par image) | 740/740 réponses justes, 148 ms par image |
| Vidéo, 30 feuilles | 30/30 validées, 600/600 réponses, 0,11 s en moyenne par feuille |
| Biais crayon pâle / stylo foncé | 620/620 et 660/660, **0 erreur non signalée** |
| Diagnostic (cause retrouvée) | 0,74 avec le graphe, contre 0,42 sans |
| Générateur du contrôle suivant (fractions) | 0 faute sur 20 000 questions |
| Relais contre la révision classique de toute la classe | 55 % des lacunes corrigées contre 26 % (simulation, 50 classes de 80) |
| Console de crise (7 scénarios) | **7/7 tiennent** : Internet coupé, coupure de courant, fichiers abîmés, 80 copies d'un coup… |

## Démarrer

### 1. Récupérer le projet

Copier le **dossier complet** du projet sur le PC (clé USB), ou, après avoir accepté l'invitation GitHub :

```powershell
git clone https://github.com/tibakaramokochrist-ux/dabord-relais.git
cd dabord-relais
```

> **`Dabord-Relais.exe` ne suffit pas tout seul** pour corriger : il a besoin du dossier `correcteur/` à côté de lui. Sur une clé USB, ne pas copier le dossier `.venv` : il ne marche que sur le PC où il a été fabriqué, et l'application le refait.

### 2. Ouvrir l'application

Double-cliquer sur **`Dabord-Relais.exe`** (Windows 10 ou 11). Choisir son profil : **élève**, **professeur** ou **administrateur**. Les deux derniers sont protégés par un code, choisi à la première ouverture. La classe de démonstration (6e B, élèves **inventés**) s'affiche tout de suite, sans rien installer.

### 3. Préparer la correction (une seule fois)

Pour lire des copies et fabriquer des exercices, il faut [Python 3.10 ou plus récent](https://www.python.org/downloads/) et Internet, **une seule fois** : page **Classe**, onglet **Corriger**, bouton « Préparer le correcteur » (environ 100 Mo de bibliothèques). Ensuite, tout marche sans connexion.

### 4. Le travail du professeur : la page Classe

| Onglet | Ce qu'on y fait |
|---|---|
| **En bref** | la moyenne, la répartition des notes, les trois gestes à faire ensuite |
| **Notions** | ce que la classe doit reprendre, ce qui est fragile, ce qui est acquis |
| **Idées fausses** | les erreurs de raisonnement les plus fréquentes, et combien d'élèves les font |
| **Élèves** | une carte par élève : sa note, sa vraie cause. « Changer la cause » remplace ou annule l'avis de l'IA |
| **Corriger** | décrire son devoir, choisir les photos des copies, vérifier ce que l'IA a lu. En dessous : le QCM sur feuille à cocher, à la caméra |
| **Devoirs et interro** | un devoir par élève avec son corrigé, et une interrogation. Tout se relit et se modifie dans l'application |
| **Contrôle suivant** | un sujet fabriqué sur les lacunes de la classe, modifiable aussi |
| **Envoyer** | donner à chaque élève son paquet, et voir qui l'a reçu |

**Corriger des copies écrites à la main :**

1. **Votre devoir** : « Nouveau devoir », puis pour chaque question son numéro (1, 2a…), la bonne réponse, la notion et les points. « Remplir les questions depuis la photo du sujet » évite de recopier les énoncés. « Forme exacte demandée » refuse 6/9 quand le corrigé dit 2/3.
2. **Les pages** : choisir le nombre de pages par copie. L'élève écrit son numéro en haut (N° 12).
3. **Montrer les copies à la caméra** : tenir chaque copie face à la webcam, bien éclairée. Contour orange : je regarde. Cadre vert et bip : page prise, montrer la suivante. Espace : prendre tout de suite. Retour arrière : retirer la dernière. Échap : terminer, l'IA lit. Une webcam 1080p lit mieux qu'une 720p ; sinon, « Choisir des photos » prend celles d'un téléphone. Le PC travaille seul ; on peut arrêter et reprendre, une photo déjà lue n'est pas relue.
4. **Vérifier** : la photo est à gauche, la lecture à droite. Corriger un texte mal lu, ou choisir « Juste » ou « Faux », puis « Valider cette copie ».
5. **Préparer les rattrapages de la classe** : les notes, les vraies causes et les rattrapages sont prêts.

Ce que l'IA sait lire : un nombre, une fraction, une liste, un mot, une expression courte. Une rédaction ou une démonstration reste à juger par le professeur, avec « Juste » ou « Faux ».

**Installer l'IA de lecture (une fois par PC)** : copier le dossier `relais-ia` de l'équipe dans `C:\Data\relais-ia` (ou donner son chemin dans la variable `RELAIS_IA`). Il contient `llama-cpu\llama-server.exe` (llama.cpp, licence MIT) et, dans `modeles\`, `GLM-OCR-Q8_0.gguf` et `mmproj-GLM-OCR-Q8_0.gguf` (licence MIT, 1,5 Go). Pour remplir un devoir depuis la photo du sujet, il faut aussi `llama-vulkan` et les deux fichiers Gemma 4 E2B (3,4 Go). Prévoir 8 Go de mémoire et fermer les autres logiciels pendant la lecture.

**Envoyer, au choix :**

- **envoi rapide** sur le même Wi-Fi (ou le partage de connexion d'un téléphone, sans utiliser de forfait), avec accusé de réception ;
- **code de l'élève** : l'élève affiche son code QR, la webcam du professeur le lit, le paquet part ;
- **Bluetooth** (assistant de Windows), **clé USB**, ou **WhatsApp** si on a Internet ;
- **fiches papier** à découper, pour l'élève sans appareil.

L'envoi rapide n'est pas chiffré : à utiliser sur le réseau de l'école ou sur son propre partage de connexion.

### 5. Le travail de l'élève

L'élève reçoit son paquet (page **Progrès**), ou glisse son fichier `.relais.json` sur la fenêtre. Il voit sa note, la vraie cause de ses erreurs et son rattrapage, déjà placé dans sa semaine. Les réseaux et les jeux restent bloqués tant que le travail du jour n'est pas fait.

### 6. La console de crise

Profil **administrateur**, page **Crise** : les 7 pannes du cahier des charges sont rejouées en direct. Le scénario 3 lance aussi les tests de Dabord. Sur un projet tout juste récupéré, il faut les fabriquer une fois :

```powershell
powershell -ExecutionPolicy Bypass -File .\dabord\build.ps1 -Tests "$PWD\dabord\essais.exe" -SansApp
```

### Si ça ne marche pas

| Problème | Solution |
|---|---|
| « Python 3 n'est pas installé » | installer Python depuis python.org, puis cliquer à nouveau sur « Préparer le correcteur » |
| L'application ne trouve pas le correcteur | remettre `Dabord-Relais.exe` à la racine du projet, à côté de `correcteur/` |
| « L'IA de lecture n'est pas installée » | copier le dossier `relais-ia` (étape 4), puis rouvrir la page Classe |
| La lecture des copies est très lente | fermer les autres logiciels (navigateur, jeux) : l'IA a besoin de mémoire |
| Contour **rouge** autour d'une feuille | numéro d'élève illisible : bien noircir un rond par colonne, montrer la feuille à plat, avec de la lumière |
| Le PC s'est éteint pendant la correction | relancer la correction : les copies déjà validées sont reprises |
| L'envoi rapide ne passe pas | vérifier que les deux appareils sont sur le même réseau, et autoriser l'application dans le pare-feu de Windows |

### Lancer chaque partie à la main

<details>
<summary><b>Correcteur (PC du professeur)</b></summary>

```powershell
python -m venv .venv
.\.venv\Scripts\python -m pip install opencv-contrib-python numpy pillow
cd correcteur
..\.venv\Scripts\python feuille.py --questions 20 --titre "Fractions - 6e" --sortie feuille.pdf
..\.venv\Scripts\python scanner.py --evaluation evaluations\fractions-6e-01.json --camera 0
..\.venv\Scripts\python crise.py          # la console de crise
```
Guide complet : [`correcteur/README.md`](correcteur/README.md).
</details>

<details>
<summary><b>Application mobile</b> (il faut <a href="https://nodejs.org/">Node.js</a> LTS)</summary>

```powershell
cd mobile
npm ci
npx expo start --go     # scanner le QR avec l'appli Expo Go du téléphone
npm test
```
Guide : [`mobile/README.md`](mobile/README.md).
</details>

<details>
<summary><b>Dabord, édition Relais (Windows)</b></summary>

```powershell
cd dabord
.\build.ps1 -Sortie ..\Dabord-Relais.exe   # refabrique l'application après un changement
.\build.ps1 -Tests      # lance les tests
```
</details>

<details>
<summary><b>Identité visuelle (logo, icônes, couleurs)</b></summary>

```powershell
cd design
npm install
node fabriquer.mjs      # fabrique les icônes et vérifie les contrastes
```
Règles : [`docs/IDENTITE.md`](docs/IDENTITE.md).
</details>

## Nos principes

- **Hors connexion d'abord** : tout marche sans Internet. Une IA en ligne ne peut être qu'une option.
- **Budget zéro** : uniquement des outils libres et gratuits. Rien à payer pour l'école.
- **Honnêteté** : une simulation n'est jamais présentée comme un résultat réel.
- **Le professeur décide** : le diagnostic est une piste à confirmer, pas un verdict.
- **Inclusion** : une fiche papier pour l'élève sans téléphone, une police très lisible, des contrastes vérifiés, et une information qui ne passe jamais par la couleur seule.

## Documents

| Document | Contenu |
|---|---|
| [`docs/DOSSIER-TECHNIQUE.pdf`](docs/DOSSIER-TECHNIQUE.pdf) | dossier technique synthétique |
| [`docs/PRESENTATION-COMPLETE.pptx`](docs/PRESENTATION-COMPLETE.pptx) | support de présentation (l'ancien, `PRESENTATION-RELAIS.pptx`, n'est plus à jour) |
| [`docs/CODE-SOURCE-EXPLIQUE.pdf`](docs/CODE-SOURCE-EXPLIQUE.pdf) | le code source expliqué, fichier par fichier |
| [`docs/ALGORITHMES.pdf`](docs/ALGORITHMES.pdf) | les algorithmes, avec exemples chiffrés |
| [`docs/STRATEGIE-100.md`](docs/STRATEGIE-100.md) | score estimé par critère du barème, et idées classées |
| [`docs/RAPPORT-ESSAIS.md`](docs/RAPPORT-ESSAIS.md) | protocole et résultats de chaque essai |
| [`docs/SUIVI.md`](docs/SUIVI.md) | journal du projet et déclaration de ce qui est réutilisé |
| [`docs/DESIGN-ET-BUDGET.md`](docs/DESIGN-ET-BUDGET.md) | audit du défi design et budget zéro |
| [`AGENTS.md`](AGENTS.md) | règles de travail des IA du projet |

## Équipe et outils

Projet de l'équipe **Kernel Overflow** (Nyopa Morel et Tiba Karamoko Christ), étudiants MIAGE à l'UFHB (Abidjan).

Le code est écrit avec l'aide de deux IA, déclarées dans [`docs/SUIVI.md`](docs/SUIVI.md) :

- **Claude**, pour le correcteur, Dabord et la documentation ;
- **DeepSeek**, dans OpenCode, pour l'application mobile.

Chaque IA travaille sur sa branche Git, dans sa propre zone de fichiers.

---

<p align="center"><sub>Dépôt privé. Le code de Dabord appartient à Regal : ne pas le copier ni le publier.</sub></p>
