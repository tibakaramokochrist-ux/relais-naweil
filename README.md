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
 Feuille papier         Caméra ou téléphone          Diagnostic                Élève
┌──────────────┐      ┌────────────────────┐      ┌─────────────────┐      ┌──────────────────┐
│ l'élève      │ ───▶ │ lecture en < 3 s   │ ───▶ │ remonte jusqu'à │ ───▶ │ résultat par QR, │
│ noircit les  │      │ par copie, 2 ou 3  │      │ la vraie cause  │      │ programme de la  │
│ ronds        │      │ copies à la fois   │      │ de l'erreur     │      │ semaine, coach   │
└──────────────┘      └────────────────────┘      └─────────────────┘      └──────────────────┘
                                                          │
                                                          ▼
                                             Contrôle suivant fabriqué
                                             sur les lacunes de la classe
```

1. **Lire** : le professeur fait défiler les feuilles devant une webcam. Chaque copie est lue et notée, et la lecture s'adapte à l'encre de l'élève (crayon pâle ou stylo foncé).
2. **Comprendre** : un graphe des notions (CE2 → 6e) remonte de l'erreur visible jusqu'à la notion qui manque, avec un **degré de certitude**. Les erreurs de raisonnement sont nommées, par exemple « inverse le numérateur et le dénominateur ».
3. **Rendre** : chaque élève reçoit son résultat par **QR code** (aucun réseau, aucun Bluetooth), ou sur une fiche papier découpable s'il n'a pas de téléphone.
4. **Relancer** : le programme de la semaine s'adapte à ses lacunes, et le contrôle suivant est généré sur les notions fragiles de la classe.

> Quand l'IA n'est pas sûre, elle **le dit** et renvoie la question au professeur. Elle ne devine pas.

## Les trois parties

| Partie | Pour qui | Technologie | Dossier |
|---|---|---|---|
| **Correcteur** | le professeur, sur un PC | Python, OpenCV (repères ArUco), NumPy, Pillow | [`correcteur/`](correcteur/) |
| **Relais mobile** | professeur et élève, sur téléphone | Expo 58, React Native, Expo Router | [`mobile/`](mobile/) |
| **Dabord, édition Relais** | **une seule application** pour l'élève (son temps, sa concentration, ses progrès) et le professeur (page « Classe » : correction, analyse, envoi), sur un PC Windows | C# 5, WPF, sans dépendance | [`dabord/`](dabord/) |

Tout tourne **sur l'appareil**. Aucun service payant, aucune IA en ligne.

## Résultats des essais

> ⚠️ Tous ces chiffres viennent de **données synthétiques** fabriquées par nos programmes. Ce n'est **pas** un essai sur le terrain. L'essai avec de vraies feuilles est prévu. Détail : [`docs/RAPPORT-ESSAIS.md`](docs/RAPPORT-ESSAIS.md).

| Essai | Résultat |
|---|---|
| Lecture d'images (1 feuille par image) | 740/740 réponses justes, 148 ms par image |
| Vidéo, 30 feuilles | 30/30 validées, 600/600 réponses, 0,11 s en moyenne par feuille |
| Biais crayon pâle / stylo foncé | 620/620 et 660/660, **0 erreur non signalée** |
| Diagnostic (cause retrouvée) | 0,74 avec le graphe, contre 0,42 sans |
| Générateur du contrôle suivant | 0 faute sur 20 000 questions |
| Console de crise (7 scénarios) | **7/7 tiennent** : Internet coupé, coupure de courant, fichiers abîmés, 80 copies d'un coup… |

## Démarrer

**En un clic :** double-cliquer sur **`Dabord-Relais.exe`**, à la racine du projet. C'est l'application complète :

- côté élève : la journée, le programme, la concentration, le temps d'écran, et **Progrès** (la note, la vraie cause de l'erreur, le rattrapage déjà placé dans la journée) ;
- côté professeur : la page **Classe**. On y corrige à la caméra, on voit les notes, les vraies causes, ce que la classe maîtrise et les idées fausses. On envoie à chaque élève son paquet de rattrapage, on prépare le contrôle suivant et on lance la console de crise.

La classe de démonstration (6e B, élèves **inventés**) s'affiche tout de suite. Pour corriger avec la caméra, il faut une seule fois [Python 3](https://www.python.org/downloads/) et Internet : la page Classe propose « Préparer le correcteur », qui installe ses bibliothèques (environ 100 Mo). Ensuite, tout marche sans connexion.

**Récupérer le projet** (après avoir accepté l'invitation GitHub) :

```powershell
git clone https://github.com/tibakaramokochrist-ux/relais-naweil.git
cd relais-naweil
.\Dabord-Relais.exe
```

Ou lancer chaque partie à la main :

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
| [`docs/STRATEGIE-100.md`](docs/STRATEGIE-100.md) | score estimé par critère du barème, et idées classées |
| [`docs/RAPPORT-ESSAIS.md`](docs/RAPPORT-ESSAIS.md) | protocole et résultats de chaque essai |
| [`docs/SUIVI.md`](docs/SUIVI.md) | journal du projet et déclaration de ce qui est réutilisé |
| [`docs/DESIGN-ET-BUDGET.md`](docs/DESIGN-ET-BUDGET.md) | audit du défi design et budget zéro |
| [`AGENTS.md`](AGENTS.md) | règles de travail des IA du projet |

## Équipe et outils

Projet de l'équipe Relais-Dabord, étudiants MIAGE à l'UFHB (Abidjan).

Le code est écrit avec l'aide de deux IA, déclarées dans [`docs/SUIVI.md`](docs/SUIVI.md) :

- **Claude**, pour le correcteur, Dabord et la documentation ;
- **DeepSeek**, dans OpenCode, pour l'application mobile.

Chaque IA travaille sur sa branche Git, dans sa propre zone de fichiers.

---

<p align="center"><sub>Dépôt privé. Le code de Dabord appartient à Regal : ne pas le copier ni le publier.</sub></p>
