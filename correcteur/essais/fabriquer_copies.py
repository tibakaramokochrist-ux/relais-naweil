"""Copies d'essai plus proches de la réalité (essai 8) : DONNÉES SYNTHÉTIQUES, polices manuscrites.

En plus de l'essai 5 : fractions posées à la verticale, calculs sur plusieurs lignes, numéro d'élève
en haut de la copie, questions dans le désordre ou sautées, photo penchée avec une ombre.
Lancer : ..\\.venv\\Scripts\\python essais\\fabriquer_copies.py <dossier>
"""
from __future__ import annotations

import json
import random
import re
import sys
from pathlib import Path

from PIL import Image, ImageDraw

import fabriquer_lecteur as F

# (police, numéro, lignes écrites, réponses finales)
COPIES = [
    ("patrick", "004", ["Exercice 1", "a) 3/4 + 1/8 = 6/8 + 1/8 = 7/8", "b) 2/3 - 1/6 = 4/6 - 1/6 = 3/6 = 1/2", "Exercice 2", "12/18 = 2/3", "Exercice 3",
                     "3/10 ; 2/5 ; 1/2", "Exercice 4", "24 : 8 = 3", "3 x 3 = 9", "Elle donne 9 mangues.", "Exercice 5", "3/4 = 0,75"],
     {"1a": "7/8", "1b": "1/2", "2": "2/3", "3": "3/10 ; 2/5 ; 1/2", "4": "9", "5": "0,75"}),
    ("kalam", "017", ["Ex 1 : a) 3/4 + 1/8 = 4/12", "b) 2/3 - 1/6 = 1/3", "Ex 2 : 12/18 = 6/9", "Ex 3 : 1/2 ; 2/5 ; 3/10", "Ex 4 : 24 - 3 = 21", "Ex 5 : 3/4 = 3,4"],
     {"1a": "4/12", "1b": "1/3", "2": "6/9", "3": "1/2 ; 2/5 ; 3/10", "4": "21", "5": "3,4"}),
    ("caveat", "023", ["Exercice 5", "3/4 = 0,75", "Exercice 2", "12/18 = 6/9 = 2/3", "Exercice 4", "Elle donne 9 mangues.", "Exercice 1", "a) 3/4 + 1/8 = 4/12"],
     {"1a": "4/12", "1b": "", "2": "2/3", "3": "", "4": "9", "5": "0,75"}),
]
# Les mêmes réponses avec trois autres écritures, dont une très penchée (Homemade Apple).
COPIES += [(p, n, COPIES[i][2], COPIES[i][3]) for p, n, i in (("indie", "031", 0), ("shadows", "032", 1), ("homemade", "033", 0),
                                                              ("indie", "034", 1), ("shadows", "035", 2), ("homemade", "036", 1))]


def ecrire(d, x: int, y: int, ligne: str, police, petite, encre, rng) -> None:
    """Comme F.ecrire_main, mais les fractions sont posées : numérateur, trait, dénominateur."""
    for mot in ligne.split(" "):
        m = re.fullmatch(r"(\d+)/(\d+)", mot)
        if m:
            w = int(max(petite.getlength(m[1]), petite.getlength(m[2]))) + 8
            F.ecrire_main(d, x + (w - int(petite.getlength(m[1]))) // 2, y - 20, m[1], petite, encre, rng)
            d.line([(x, y + 24 + rng.randint(-1, 1)), (x + w, y + 24 + rng.randint(-2, 2))], fill=encre, width=3)
            F.ecrire_main(d, x + (w - int(petite.getlength(m[2]))) // 2, y + 24, m[2], petite, encre, rng)
            x += w + 16
        else:
            F.ecrire_main(d, x, y, mot, police, encre, rng)
            x += int(police.getlength(mot)) + 16


def copie(fichier: Path, numero: str, lignes: list[str], rng) -> Image.Image:
    img = Image.new("RGB", (F.L, F.H), (250, 249, 244))
    d = ImageDraw.Draw(img)
    for y in range(160, F.H - 60, 50):
        d.line([(0, y), (F.L, y)], fill=(170, 200, 225), width=2)
    d.line([(130, 0), (130, F.H)], fill=(225, 120, 120), width=2)
    police, petite = F._police(fichier, 46), F._police(fichier, 38)
    encre = rng.choice([(25, 45, 140), (30, 30, 35)])
    y = 110
    for l in [f"N° {numero}   6e B", "Devoir de mathématiques", *lignes]:
        ecrire(d, 150 + rng.randint(0, 12), y, l, police, petite, encre, rng)
        y += 100
    return img


def main() -> None:
    sortie = Path(sys.argv[1])
    sortie.mkdir(parents=True, exist_ok=True)
    rng, verite = random.Random(8), {}
    polices = sorted(Path("C:/Data/relais-ia/polices").glob("*.ttf"))
    for nom, numero, lignes, finales in COPIES:
        f = next(p for p in polices if p.stem == nom)
        F.photo(copie(f, numero, lignes, rng), rng).save(sortie / f"copie-{numero}.jpg", quality=85)
        verite[numero] = finales
    (sortie / "verite.json").write_text(json.dumps(verite, ensure_ascii=False, indent=1), encoding="utf-8")
    print(len(verite), "copies")


if __name__ == "__main__":
    main()
