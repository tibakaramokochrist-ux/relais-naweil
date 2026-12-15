"""Fabrique les images de l'identité Relais à partir du même dessin que le logo.

Usage (n'importe quel Python 3 avec Pillow, gratuit) :
    C:\\Data\\MIAGE HACKTLON\\.venv\\Scripts\\python.exe tools\\logo.py
    # ou : python tools\\logo.py

Le dessin : une piste (cercle ouvert) et un témoin (le bâton du relais) qui
traverse l'ouverture, en haut à droite. Indigo, crème et soleil.
"""
from __future__ import annotations

import math
from pathlib import Path

from PIL import Image, ImageDraw

RACINE = Path(__file__).resolve().parent.parent
ASSETS = RACINE / "assets"

INDIGO = (22, 34, 74, 255)       # #16224A
CREME = (247, 241, 227, 255)     # #F7F1E3
SOLEIL = (242, 169, 59, 255)     # #F2A93B
BLANC = (255, 255, 255, 255)
TRANSPARENT = (0, 0, 0, 0)

S = 4096  # on dessine en grand, puis on réduit : bords lisses


def marque(taille: int, trait, temoin, echelle: float = 1.0) -> Image.Image:
    """La piste + le témoin, sur fond transparent, centrés dans un carré."""
    img = Image.new("RGBA", (taille, taille), TRANSPARENT)
    d = ImageDraw.Draw(img)
    k = taille / 1024 * echelle
    cx = cy = taille / 2
    r = 300 * k
    w = max(1, int(round(92 * k)))

    # Le cercle est ouvert de 36°, centré en haut à droite (-45°).
    # On dessine l'arc plein de -27° à 297°, puis deux extrémités rondes.
    boite = [cx - r, cy - r, cx + r, cy + r]
    d.arc(boite, start=-27, end=297, fill=trait, width=w)
    for angle in (-27, 297):
        a = math.radians(angle)
        x, y = cx + r * math.cos(a), cy + r * math.sin(a)
        d.ellipse([x - w / 2, y - w / 2, x + w / 2, y + w / 2], fill=trait)

    # Le témoin : une capsule posée dans l'ouverture, dans l'axe du rayon.
    bx = cx + r * math.cos(math.radians(-45))
    by = cy + r * math.sin(math.radians(-45))
    long, larg = 300 * k, 112 * k
    cote = int(math.ceil(long * 1.6))
    capsule = Image.new("RGBA", (cote, cote), TRANSPARENT)
    dc = ImageDraw.Draw(capsule)
    x0 = cote / 2 - larg / 2
    y0 = cote / 2 - long / 2
    dc.rounded_rectangle([x0, y0, x0 + larg, y0 + long], radius=larg / 2, fill=temoin)
    capsule = capsule.rotate(45, resample=Image.Resampling.BICUBIC, center=(cote / 2, cote / 2))
    img.alpha_composite(capsule, (int(bx - cote / 2), int(by - cote / 2)))
    return img


def badge(taille: int, echelle: float = 0.72, coins: bool = False) -> Image.Image:
    """L'indigo + la marque. Les coins sont droits pour l'icône iOS."""
    fond = Image.new("RGBA", (taille, taille), INDIGO)
    if coins:
        masque = Image.new("L", (taille, taille), 0)
        ImageDraw.Draw(masque).rounded_rectangle(
            [0, 0, taille - 1, taille - 1], radius=int(taille * 0.21), fill=255
        )
        fond.putalpha(masque)
    m = marque(taille, CREME, SOLEIL, echelle)
    fond.alpha_composite(m)
    return fond


def enregistrer(img: Image.Image, nom: str) -> None:
    ASSETS.mkdir(parents=True, exist_ok=True)
    img.save(ASSETS / nom, "PNG", optimize=True)
    print(f"  {nom} ({img.width}x{img.height})")


def principal() -> None:
    print("Identité Relais :")
    enregistrer(badge(S).resize((1024, 1024), Image.Resampling.LANCZOS), "icon.png")
    enregistrer(badge(S, coins=True).resize((512, 512), Image.Resampling.LANCZOS), "logo-relais.png")

    # Splash : la marque seule, sur fond transparent ; le fond indigo vient de app.json.
    splash = marque(S, CREME, SOLEIL, 0.8).resize((1024, 1024), Image.Resampling.LANCZOS)
    enregistrer(splash, "splash-icon.png")

    # Icône adaptative Android : fond indigo uni + avant-plan dans la zone sûre.
    enregistrer(Image.new("RGBA", (1024, 1024), INDIGO), "android-icon-background.png")
    enregistrer(
        marque(S, CREME, SOLEIL, 0.66).resize((1024, 1024), Image.Resampling.LANCZOS),
        "android-icon-foreground.png",
    )
    enregistrer(
        marque(S, BLANC, BLANC, 0.66).resize((1024, 1024), Image.Resampling.LANCZOS),
        "android-icon-monochrome.png",
    )

    # Favicon : petite taille, coins droits pour rester net.
    enregistrer(badge(S, 0.72).resize((48, 48), Image.Resampling.LANCZOS), "favicon.png")


if __name__ == "__main__":
    principal()
