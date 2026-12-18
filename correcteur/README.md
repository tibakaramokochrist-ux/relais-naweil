# Correcteur

## Copies écrites à la main (`copies.py`)
```powershell
cd correcteur
..\.venv\Scripts\python copies.py creer --devoir devoir.json          # ou depuis l'application : « Nouveau devoir »
..\.venv\Scripts\python copies.py lire --evaluation evaluations\demo-devoir-6e.json --photos essais\copies-demo
..\.venv\Scripts\python essais\essai_copies.py --ia essais\copies-demo  # refaire l'essai 8
```
L'IA (`lecteur_ia.py`) recopie ; `copies.py` retrouve la réponse finale et la compare au corrigé ; le professeur valide dans l'application. Le résultat a le même format que la feuille à cocher, donc tout ce qui suit est identique.

# Feuilles à cocher, par caméra

L'enseignant pose une caméra, fait défiler les feuilles devant, et chaque copie est corrigée en moins de 3 secondes.

## Installer (une fois)
```powershell
cd "C:\Data\MIAGE HACKTLON"
python -m venv .venv
.\.venv\Scripts\python -m pip install opencv-contrib-python numpy pillow
```

## Imprimer la feuille
```powershell
cd correcteur
..\.venv\Scripts\python feuille.py --questions 20 --titre "Fractions - 6e" --sortie feuille.pdf
```
La feuille est la même pour tous les élèves : on la photocopie. Chaque élève noircit son numéro sur 3 chiffres.

## Corriger
```powershell
..\.venv\Scripts\python scanner.py --evaluation evaluations\fractions-6e-01.json --camera 0
```
- Contour **orange** : lecture en cours. **Vert** : copie validée, avec la note. **Rouge** : numéro illisible.
- Échap pour terminer. Les résultats sont dans `resultats\<évaluation>\resultats.json`, avec l'image de chaque copie dans `copies\`.

## Refaire les essais
```powershell
..\.venv\Scripts\python essais\essai_images.py
..\.venv\Scripts\python essais\essai_video.py
```
Méthode et résultats : `docs\RAPPORT-ESSAIS.md`.

## Après la correction

Les paquets élèves et les fiches papier (pour les élèves sans PC) :
```powershell
..\.venv\Scripts\python paquet.py --evaluation evaluations\fractions-6e-01.json --resultats resultats\fractions-6e-01\resultats.json --classe "6e B"
```
Chaque élève glisse son `<numéro>.relais.json` sur la fenêtre de `dabord\Dabord-Relais.exe` : note, vrai blocage, conseils du coach, et séances de rattrapage placées dans son programme.

Le contrôle suivant, composé selon les lacunes de la classe (sujet PDF + explication du choix) :
```powershell
..\.venv\Scripts\python prochain_controle.py --evaluation evaluations\fractions-6e-01.json --resultats resultats\fractions-6e-01\resultats.json --sortie evaluations\fractions-6e-02.json
```

Si le PC s'éteint pendant la correction, relancer la même commande `scanner.py` : les copies déjà lues sont reprises (`journal.jsonl`).

## Console de crise (pour le jury)

```powershell
..\.venv\Scripts\python crise.py --liste
..\.venv\Scripts\python crise.py 2 4
```

## La langue de l'élève : texte et voix

Le paquet de chaque élève contient aussi son vrai blocage dans sa langue (`--langue dioula` par défaut ; `ressources/langues/<langue>.json`). Dabord l'affiche sur la page Progrès, avec l'étiquette « Brouillon, pas encore relu » tant que le `statut` du fichier contient « BROUILLON » ou « NON RELU ». Après la relecture par un locuteur, remplacer le `statut` par « Relu par … ».

Pour que l'élève **entende** l'explication, une vraie personne l'enregistre (jamais une voix de synthèse) :

1. enregistrer l'explication d'une notion en WAV, au plus 40 secondes (700 Ko), par exemple avec l'enregistreur de Windows ou d'un téléphone, puis convertir en WAV ;
2. la ranger sous `ressources/langues/voix/<langue>/<notion>.wav`, par exemple `voix/dioula/N5.wav` pour « Fractions égales » ;
3. écrire qui a enregistré dans `ressources/langues/<langue>.json` : `"voix_par": "M. Koné, professeur de mathématiques"` ;
4. refaire les paquets : l'élève dont la vraie cause est cette notion reçoit la voix, et Dabord montre un bouton « Écouter l'explication ».

## Une classe de démonstration pour un autre sujet (élèves inventés)

`demo_classe.py` fabrique une classe d'élèves **inventés** pour n'importe quel sujet, sans caméra : chaque élève a une vraie lacune tirée au hasard, répond en conséquence, puis tout passe par le vrai programme (correction, diagnostic, paquets en dioula, fiches papier). `verite.json` garde la vraie lacune de chaque élève pour mesurer le diagnostic.

```powershell
..\.venv\Scripts\python demo_classe.py --evaluation evaluations\analyse-tle-01.json --ressources ressources\terminale-analyse.json --classe "Tle D" --dossier resultats\demo-TleD --jour 2026-12-16
```

Sujet de Terminale (dérivation et exponentielle, 10 notions de la 2de à la Tle) : `evaluations/analyse-tle-01.json` ; rattrapages : `ressources/terminale-analyse.json`. Les deux sont des **brouillons à faire relire par un professeur de Terminale**. Le contrôle suivant, les devoirs et l'interrogation marchent aussi pour ce sujet : leurs questions viennent de la **banque du sujet** (`banque.py`), réponses mélangées.
