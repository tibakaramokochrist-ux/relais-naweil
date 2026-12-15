"""Fabrique des images et des videos de feuilles remplies, pour tester la lecture.

Ce sont des donnees SYNTHETIQUES : des feuilles remplies par le programme,
puis abimees (perspective, flou, bruit, ombre, compression) pour imiter une
camera. Elles ne remplacent pas un essai avec de vraies feuilles.
"""
from __future__ import annotations

import random
import sys
from pathlib import Path

import cv2
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import feuille as F  # noqa: E402

ECHELLE = 2


def feuille_vierge(nb_questions: int) -> np.ndarray:
    return np.array(F.fabriquer(nb_questions, "Fractions - 6e", ECHELLE))


def noircir(img: np.ndarray, x: int, y: int, rng: random.Random, force: float = 1.0) -> None:
    """Imite un rond noirci au crayon : forme un peu irreguliere, pas tout a fait noir."""
    s = ECHELLE
    r = F.RAYON * s * rng.uniform(0.75, 1.05) * force
    ton = rng.randint(20, 90)
    dx, dy = rng.uniform(-3, 3) * s, rng.uniform(-3, 3) * s
    axes = (int(r * rng.uniform(0.85, 1.1)), int(r * rng.uniform(0.85, 1.1)))
    cv2.ellipse(img, (int(x * s + dx), int(y * s + dy)), axes, rng.uniform(0, 180), 0, 360, ton, -1)


def remplir(nb_questions: int, numero: str, reponses: list[str | None], rng: random.Random,
            hesitations: int = 0) -> np.ndarray:
    img = feuille_vierge(nb_questions).copy()
    for c, ch in enumerate(numero):
        noircir(img, *F.centre_numero(c, int(ch)), rng)
    for q, rep in enumerate(reponses, start=1):
        if rep is not None:
            noircir(img, *F.centre_reponse(q, F.OPTIONS.index(rep)), rng)
    # Petits traits de crayon parasites (un eleve qui a hesite puis efface mal)
    for _ in range(hesitations):
        q = rng.randint(1, nb_questions)
        o = rng.randint(0, 3)
        x, y = F.centre_reponse(q, o)
        cv2.line(img, (x * ECHELLE - 10, y * ECHELLE), (x * ECHELLE + 10, y * ECHELLE + 4), 150, 3)
    return img


def placer(feuilles: list[np.ndarray], rng: random.Random, taille=(1280, 720),
           difficulte: float = 1.0) -> np.ndarray:
    """Pose une ou plusieurs feuilles dans une image de camera, avec perspective et defauts."""
    w, h = taille
    fond = np.full((h, w), rng.randint(60, 140), np.uint8)
    fond = cv2.add(fond, (np.random.default_rng(rng.randint(0, 10**6)).normal(0, 8, (h, w))).astype(np.int16).clip(-40, 40).astype(np.uint8))
    n = len(feuilles)
    for k, img in enumerate(feuilles):
        fh, fw = img.shape
        # Taille de la feuille dans l'image : elle occupe une part de la hauteur.
        hauteur = h * (0.92 if n == 1 else 0.85) * rng.uniform(0.75, 1.0)
        largeur = hauteur * fw / fh
        zone_w = w / n
        cx = zone_w * (k + 0.5) + rng.uniform(-0.05, 0.05) * zone_w
        cy = h / 2 + rng.uniform(-0.04, 0.04) * h
        j = 0.07 * difficulte  # deformation de perspective
        coins = np.array([
            [cx - largeur / 2 + rng.uniform(-j, j) * largeur, cy - hauteur / 2 + rng.uniform(-j, j) * hauteur],
            [cx + largeur / 2 + rng.uniform(-j, j) * largeur, cy - hauteur / 2 + rng.uniform(-j, j) * hauteur],
            [cx + largeur / 2 + rng.uniform(-j, j) * largeur, cy + hauteur / 2 + rng.uniform(-j, j) * hauteur],
            [cx - largeur / 2 + rng.uniform(-j, j) * largeur, cy + hauteur / 2 + rng.uniform(-j, j) * hauteur],
        ], dtype=np.float32)
        src = np.array([[0, 0], [fw, 0], [fw, fh], [0, fh]], dtype=np.float32)
        m = cv2.getPerspectiveTransform(src, coins)
        papier = cv2.warpPerspective(img, m, (w, h), flags=cv2.INTER_AREA)
        masque = cv2.warpPerspective(np.full_like(img, 255), m, (w, h)) > 128
        fond[masque] = papier[masque]
    # Eclairage inegal : une ombre douce sur un cote
    gx = np.linspace(rng.uniform(0.55, 0.9) if rng.random() < 0.5 else 1.0, 1.0, w)[None, :]
    gy = np.linspace(1.0, rng.uniform(0.7, 1.0), h)[:, None]
    image = (fond.astype(np.float32) * gx * gy * rng.uniform(0.8, 1.05)).clip(0, 255).astype(np.uint8)
    # Flou de mise au point ou de mouvement
    if rng.random() < 0.5:
        k = rng.choice([3, 5]) if difficulte <= 1 else rng.choice([3, 5, 7])
        image = cv2.GaussianBlur(image, (k, k), 0)
    else:
        k = rng.choice([3, 5, 7])
        noyau = np.zeros((k, k), np.float32)
        noyau[k // 2, :] = 1.0 / k
        image = cv2.filter2D(image, -1, noyau)
    # Bruit du capteur et compression de la camera
    bruit = np.random.default_rng(rng.randint(0, 10**6)).normal(0, 4 * difficulte, image.shape)
    image = (image + bruit).clip(0, 255).astype(np.uint8)
    ok, jpg = cv2.imencode(".jpg", image, [cv2.IMWRITE_JPEG_QUALITY, rng.randint(55, 85)])
    return cv2.imdecode(jpg, cv2.IMREAD_GRAYSCALE)


def eleve_au_hasard(nb_questions: int, rng: random.Random, taux_vide: float = 0.05):
    numero = f"{rng.randint(1, 120):03d}"
    reponses = [None if rng.random() < taux_vide else rng.choice(F.OPTIONS) for _ in range(nb_questions)]
    return numero, reponses
