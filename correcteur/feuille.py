"""Modele de la feuille-reponse et fabrication de la feuille a imprimer.

La feuille est generique : on la photocopie pour toute la classe. L'eleve
noircit son numero (3 chiffres) et ses reponses (A a D). Quatre reperes
carres aux coins permettent de retrouver la feuille dans une image, meme
penchee ou de loin.

Toutes les coordonnees sont exprimees dans un repere de 1000 x 1414
(proportions A4). La lecture redresse chaque feuille vers ce repere.
"""
from __future__ import annotations

import cv2
import numpy as np
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

LARGEUR, HAUTEUR = 1000, 1414
DICO = cv2.aruco.DICT_4X4_50
TAILLE_REPERE = 120
# Centre de chaque repere, par identifiant : 0 haut-gauche, 1 haut-droite,
# 2 bas-gauche, 3 bas-droite.
CENTRES_REPERES = {
    0: (80.0, 80.0),
    1: (920.0, 80.0),
    2: (80.0, 1334.0),
    3: (920.0, 1334.0),
}
RAYON = 16
OPTIONS = "ABCD"
MAX_QUESTIONS = 40
CHIFFRES_NUMERO = 3

# Bloc du numero d'eleve : une colonne par chiffre, une ligne par valeur 0-9.
NUMERO_X = (130, 190, 250)
NUMERO_Y0, NUMERO_PAS = 300, 48

# Questions : quatre blocs de 10 (deux colonnes, deux etages).
COLONNES = ((420, (480, 535, 590, 645)), (700, (760, 815, 870, 925)))
ETAGES = (300, 900)
PAS_QUESTION = 52


def centre_numero(colonne: int, chiffre: int) -> tuple[int, int]:
    return NUMERO_X[colonne], NUMERO_Y0 + chiffre * NUMERO_PAS


def centre_reponse(question: int, option: int) -> tuple[int, int]:
    """question : 1 a 40, option : 0 a 3."""
    i = question - 1
    bloc, ligne = divmod(i, 10)
    etage, colonne = divmod(bloc, 2)
    _, xs = COLONNES[colonne]
    return xs[option], ETAGES[etage] + ligne * PAS_QUESTION


# Identité Relais (design/) : police libre Atkinson Hyperlegible (OFL) et logo dessiné pour le projet.
DESIGN = Path(__file__).resolve().parent.parent / "design"


def _police(taille: int, gras: bool = True) -> ImageFont.FreeTypeFont:
    libre = DESIGN / "polices" / f"AtkinsonHyperlegible-{'Bold' if gras else 'Regular'}.ttf"
    for nom in (str(libre), "arialbd.ttf", "arial.ttf", "DejaVuSans-Bold.ttf"):
        try:
            return ImageFont.truetype(nom, taille)
        except OSError:
            continue
    return ImageFont.load_default()


def fabriquer(nb_questions: int = 20, titre: str = "Evaluation", echelle: int = 2) -> Image.Image:
    """Image de la feuille a imprimer (echelle 2 : 2000 x 2828 pixels)."""
    if not 1 <= nb_questions <= MAX_QUESTIONS:
        raise ValueError("nb_questions doit etre entre 1 et 40")
    s = echelle
    img = Image.new("L", (LARGEUR * s, HAUTEUR * s), 255)
    d = ImageDraw.Draw(img)
    dico = cv2.aruco.getPredefinedDictionary(DICO)
    for ident, (cx, cy) in CENTRES_REPERES.items():
        repere = cv2.aruco.generateImageMarker(dico, ident, TAILLE_REPERE * s)
        img.paste(Image.fromarray(repere), (int((cx - TAILLE_REPERE / 2) * s), int((cy - TAILLE_REPERE / 2) * s)))

    gros, moyen, petit = _police(34 * s), _police(22 * s), _police(17 * s, gras=False)
    d.text((170 * s, 55 * s), titre, font=gros, fill=0)
    logo = DESIGN / "sorties" / "logo-noir.png"
    if logo.exists():  # en haut à droite, loin des repères et des ronds
        marque = Image.open(logo).convert("LA").resize((64 * s, 64 * s))
        fond = Image.new("L", marque.size, 255)
        fond.paste(marque.getchannel("L"), mask=marque.getchannel("A"))
        img.paste(fond, (770 * s, 48 * s))
        d.text((779 * s, 116 * s), "relais", font=petit, fill=0)
    d.text((170 * s, 105 * s), "Nom : ......................................   Classe : ...........", font=petit, fill=0)
    d.text((170 * s, 140 * s), "Noircis bien les ronds. Un seul rond par question.", font=petit, fill=0)

    # Numero d'eleve
    d.text((95 * s, 230 * s), "N° élève", font=moyen, fill=0)
    for c in range(CHIFFRES_NUMERO):
        for v in range(10):
            x, y = centre_numero(c, v)
            d.ellipse([(x - RAYON) * s, (y - RAYON) * s, (x + RAYON) * s, (y + RAYON) * s], outline=0, width=2 * s)
            if c == 0:
                d.text(((x - 50) * s, (y - 11) * s), str(v), font=petit, fill=0)

    # Questions
    for q in range(1, nb_questions + 1):
        for o in range(4):
            x, y = centre_reponse(q, o)
            d.ellipse([(x - RAYON) * s, (y - RAYON) * s, (x + RAYON) * s, (y + RAYON) * s], outline=0, width=2 * s)
        x0, y0 = centre_reponse(q, 0)
        d.text(((x0 - 75) * s, (y0 - 12) * s), f"{q:>2}", font=moyen, fill=0)
    # Lettres au-dessus de chaque bloc utilise
    for bloc in range((nb_questions + 9) // 10):
        q = bloc * 10 + 1
        for o, lettre in enumerate(OPTIONS):
            x, y = centre_reponse(q, o)
            d.text(((x - 7) * s, (y - 50) * s), lettre, font=moyen, fill=0)
    return img


if __name__ == "__main__":
    import argparse

    p = argparse.ArgumentParser(description="Fabrique la feuille-reponse a imprimer.")
    p.add_argument("--questions", type=int, default=20)
    p.add_argument("--titre", default="Evaluation")
    p.add_argument("--sortie", default="feuille.pdf")
    a = p.parse_args()
    feuille = fabriquer(a.questions, a.titre)
    if a.sortie.lower().endswith(".pdf"):
        feuille.save(a.sortie, resolution=200.0)  # 2000 px / 10 pouces : tient sur une page A4
    else:
        feuille.save(a.sortie)
    print("Feuille ecrite :", a.sortie)
