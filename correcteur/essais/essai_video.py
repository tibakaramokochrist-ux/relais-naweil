"""Essai 2 : des feuilles qui defilent devant la camera, en temps reel.

On fabrique une sequence de camera (30 images/s) ou les feuilles entrent,
restent un moment devant l'objectif, puis sortent. Le correcteur ne traite
que les images qu'il a le temps de traiter, comme avec une vraie camera :
s'il met 300 ms sur une image, les 9 suivantes sont perdues.

On mesure, pour chaque feuille : si elle est validee, en combien de temps,
avec le bon numero et les bonnes reponses.
"""
from __future__ import annotations

import argparse
import json
import math
import random
import sys
import time
from pathlib import Path

import cv2
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import feuille as F  # noqa: E402
import scanner as SC  # noqa: E402
import simuler as S  # noqa: E402

IPS = 30
W, H = 1280, 720


def scenario(nb_feuilles: int, rng: random.Random, duree_vue=(0.9, 1.6), groupe=1):
    """Liste de passages : (debut, fin, [feuilles], [verites], poses)."""
    passages, t = [], 0.5
    k = 0
    while k < nb_feuilles:
        n = min(groupe, nb_feuilles - k)
        images, verites, poses = [], [], []
        for j in range(n):
            numero = f"{k + j + 1:03d}"
            _, reps = S.eleve_au_hasard(20, rng)
            img = S.remplir(20, numero, reps, rng)
            images.append(cv2.resize(img, (F.LARGEUR, F.HAUTEUR), interpolation=cv2.INTER_AREA))
            verites.append((numero, reps))
            hauteur = H * (0.9 if n == 1 else 0.82) * rng.uniform(0.8, 1.0)
            largeur = hauteur * F.LARGEUR / F.HAUTEUR
            cx = W / n * (j + 0.5)
            jit = [[rng.uniform(-0.05, 0.05) * largeur, rng.uniform(-0.05, 0.05) * hauteur] for _ in range(4)]
            poses.append((cx, H / 2, largeur, hauteur, np.array(jit, np.float32)))
        vue = rng.uniform(*duree_vue)
        passages.append((t, t + 0.3 + vue + 0.3, images, verites, poses, vue))
        t += 0.3 + vue + 0.3 + rng.uniform(0.1, 0.3)
        k += n
    return passages, t + 0.5


def image_a(t: float, passages, rng: random.Random) -> np.ndarray:
    cadre = np.full((H, W), 110, np.uint8)
    vitesse_max = 0.0
    for debut, fin, images, _, poses, vue in passages:
        if not debut <= t <= fin:
            continue
        u = t - debut
        # Entree par la droite (0,3 s), arret, sortie par la gauche (0,3 s).
        if u < 0.3:
            dx, v = (1 - u / 0.3) * W, W / 0.3
        elif u > 0.3 + vue:
            dx, v = -((u - 0.3 - vue) / 0.3) * W, W / 0.3
        else:
            dx, v = 6 * math.sin(u * 7), 40.0  # la main tremble un peu
        vitesse_max = max(vitesse_max, v)
        for img, (cx, cy, lw, lh, jit) in zip(images, poses):
            coins = np.array([[cx - lw / 2, cy - lh / 2], [cx + lw / 2, cy - lh / 2],
                              [cx + lw / 2, cy + lh / 2], [cx - lw / 2, cy + lh / 2]], np.float32) + jit
            coins[:, 0] += dx
            src = np.array([[0, 0], [F.LARGEUR, 0], [F.LARGEUR, F.HAUTEUR], [0, F.HAUTEUR]], np.float32)
            m = cv2.getPerspectiveTransform(src, coins)
            papier = cv2.warpPerspective(img, m, (W, H))
            masque = cv2.warpPerspective(np.full_like(img, 255), m, (W, H)) > 128
            cadre[masque] = papier[masque]
    # Flou de mouvement proportionnel a la vitesse (pose de 1/60 s)
    k = int(min(31, max(1, vitesse_max / 60)))
    if k > 1:
        noyau = np.zeros((k, k), np.float32)
        noyau[k // 2, :] = 1.0 / k
        cadre = cv2.filter2D(cadre, -1, noyau)
    bruit = np.random.default_rng(int(t * 1000)).normal(0, 4, cadre.shape)
    cadre = (cadre + bruit).clip(0, 255).astype(np.uint8)
    ok, jpg = cv2.imencode(".jpg", cadre, [cv2.IMWRITE_JPEG_QUALITY, 75])
    return cv2.imdecode(jpg, cv2.IMREAD_GRAYSCALE)


def essai(nb_feuilles: int, groupe: int, graine: int, dossier: Path, duree_vue=(0.9, 1.6),
          ralentissement: float = 1.0) -> dict:
    rng = random.Random(graine)
    ev = json.loads((Path(__file__).resolve().parents[1] / "evaluations" / "fractions-6e-01.json").read_text(encoding="utf-8"))
    passages, total = scenario(nb_feuilles, rng, duree_vue, groupe)
    # Chaque essai part de zero : sinon le journal de reprise du scanner reprendrait l'essai precedent.
    (dossier / "journal.jsonl").unlink(missing_ok=True)
    sc = SC.Scanner(ev, dossier)
    t = 0.0
    traitees = 0
    while t < total:
        cadre = image_a(t, passages, rng)
        debut = time.perf_counter()
        sc.traiter(cadre, t)
        # Temps de calcul reel, eventuellement multiplie pour imiter un ordinateur plus lent.
        calcul = (time.perf_counter() - debut) * ralentissement
        traitees += 1
        t += max(calcul, 1 / IPS)
    bilan = sc.terminer(t)
    lus = {e["numero"]: e for e in bilan["eleves"]}
    res = dict(feuilles=nb_feuilles, validees=0, numeros_inconnus=0, reponses=0, justes=0,
               fausses_non_signalees=0, signalees=0, durees=[], images_traitees_par_s=round(traitees / total, 1))
    vrais = {}
    for _, _, _, verites, _, _ in passages:
        for numero, reps in verites:
            vrais[numero] = reps
    for numero in lus:
        if numero not in vrais:
            res["numeros_inconnus"] += 1
    for numero, reps in vrais.items():
        e = lus.get(numero)
        if not e:
            continue
        res["validees"] += 1
        res["durees"].append(bilan["durees_validation_s"][numero])
        for d, vrai in zip(e["details"], reps):
            res["reponses"] += 1
            if d["a_verifier"]:
                res["signalees"] += 1
            elif d["reponse"] == vrai:
                res["justes"] += 1
            else:
                res["fausses_non_signalees"] += 1
    durees = res.pop("durees")
    res["duree_validation_moyenne_s"] = round(sum(durees) / len(durees), 2) if durees else None
    res["duree_validation_max_s"] = round(max(durees), 2) if durees else None
    res["duree_totale_s"] = round(total, 1)
    return res


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    p.add_argument("--feuilles", type=int, default=30)
    p.add_argument("--sortie", default=None)
    a = p.parse_args()
    racine = Path(__file__).resolve().parent / "sorties"
    resultats = {}
    for nom, groupe, vue, lent in [("1 feuille a la fois", 1, (0.9, 1.6), 1.0),
                                   ("1 feuille a la fois, montree vite (0,6 a 1 s)", 1, (0.6, 1.0), 1.0),
                                   ("1 feuille a la fois, ordinateur 2x plus lent", 1, (0.9, 1.6), 2.0),
                                   ("3 feuilles dans le meme cadre", 3, (1.2, 2.0), 1.0)]:
        r = essai(a.feuilles, groupe, 7, racine / nom.replace(" ", "_").replace(",", ""), vue, lent)
        resultats[nom] = r
        print(nom, json.dumps(r, ensure_ascii=False), flush=True)
    if a.sortie:
        Path(a.sortie).write_text(json.dumps(resultats, ensure_ascii=False, indent=2), encoding="utf-8")
