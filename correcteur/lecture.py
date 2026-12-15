"""Lecture des feuilles-reponses dans une image.

Une image peut contenir plusieurs feuilles. Pour chacune, on retrouve ses
quatre reperes, on la redresse, puis on mesure le noircissement de chaque
rond. La lecture ne devine jamais : un rond douteux est signale.
"""
from __future__ import annotations

from dataclasses import dataclass, field
from itertools import product

import cv2
import numpy as np

import feuille as F

# Un rond est "noirci" au-dessus de PLEIN, "vide" en dessous de VIDE.
# Entre les deux, ou si deux ronds sont noircis, la reponse est douteuse.
PLEIN = 0.45
VIDE = 0.22

def _parametres() -> cv2.aruco.DetectorParameters:
    p = cv2.aruco.DetectorParameters()
    p.adaptiveThreshWinSizeMax = 53      # tolere les images floues
    p.adaptiveThreshWinSizeStep = 8
    p.minMarkerPerimeterRate = 0.02      # reperes petits : feuilles de loin ou plusieurs feuilles
    p.polygonalApproxAccuracyRate = 0.06
    p.cornerRefinementMethod = cv2.aruco.CORNER_REFINE_SUBPIX
    return p


_detecteur = cv2.aruco.ArucoDetector(cv2.aruco.getPredefinedDictionary(F.DICO), _parametres())
_cible = np.array([F.CENTRES_REPERES[i] for i in range(4)], dtype=np.float32)
# Rapports attendus distance-entre-reperes / taille-du-repere, sur la feuille.
_RAPPORT_LARGEUR = (F.CENTRES_REPERES[1][0] - F.CENTRES_REPERES[0][0]) / F.TAILLE_REPERE
_RAPPORT_HAUTEUR = (F.CENTRES_REPERES[2][1] - F.CENTRES_REPERES[0][1]) / F.TAILLE_REPERE


@dataclass
class Lecture:
    numero: str | None            # "037", ou None si illisible
    reponses: list[str | None]    # "A".."D", None = vide
    douteuses: list[int]          # numeros de questions a verifier
    numero_douteux: bool
    coins: np.ndarray             # position de la feuille dans l'image (4 x 2)
    redressee: np.ndarray = field(repr=False)  # la feuille redressee, en niveaux de gris
    nettete: float = 0.0


def _detecter(gris: np.ndarray):
    coins, ids, _ = _detecteur.detectMarkers(gris)
    if ids is not None and set(range(4)) <= set(ids.flatten()):
        return coins, ids
    # Deuxieme essai sur une image agrandie et rendue plus nette (image floue ou reperes petits).
    grand = cv2.resize(gris, None, fx=1.6, fy=1.6, interpolation=cv2.INTER_CUBIC)
    net = cv2.addWeighted(grand, 1.8, cv2.GaussianBlur(grand, (0, 0), 3), -0.8, 0)
    coins2, ids2, _ = _detecteur.detectMarkers(net)
    if ids2 is None or (ids is not None and len(ids2) <= len(ids)):
        return coins, ids
    return [c / 1.6 for c in coins2], ids2


def _reperes(gris: np.ndarray) -> dict[int, list[tuple[np.ndarray, float]]]:
    coins, ids = _detecter(gris)
    trouves: dict[int, list[tuple[np.ndarray, float]]] = {i: [] for i in range(4)}
    if ids is None:
        return trouves
    for c, i in zip(coins, ids.flatten()):
        if i in trouves:
            pts = c.reshape(4, 2)
            taille = float(np.mean([np.linalg.norm(pts[k] - pts[(k + 1) % 4]) for k in range(4)]))
            trouves[int(i)].append((pts.mean(axis=0), taille))
    return trouves


def _cout(groupe) -> float | None:
    """Ecart d'un groupe de 4 reperes a la forme attendue d'une feuille ; None si impossible."""
    (c0, t0), (c1, t1), (c2, t2), (c3, t3) = groupe
    tailles = [t0, t1, t2, t3]
    if max(tailles) / min(tailles) > 2.2:
        return None
    t = float(np.mean(tailles))
    largeur = (np.linalg.norm(c1 - c0) + np.linalg.norm(c3 - c2)) / 2 / t
    hauteur = (np.linalg.norm(c2 - c0) + np.linalg.norm(c3 - c1)) / 2 / t
    e1 = abs(largeur / _RAPPORT_LARGEUR - 1)
    e2 = abs(hauteur / _RAPPORT_HAUTEUR - 1)
    if e1 > 0.45 or e2 > 0.45:
        return None
    quad = np.array([c0, c1, c3, c2], dtype=np.float32)
    if not cv2.isContourConvex(quad):
        return None
    return e1 + e2


def _grouper(trouves) -> list[np.ndarray]:
    """Associe les reperes en feuilles (plusieurs feuilles possibles dans l'image)."""
    if any(not trouves[i] for i in range(4)):
        return []
    candidats = []
    for g in product(*(range(len(trouves[i])) for i in range(4))):
        groupe = [trouves[i][g[i]] for i in range(4)]
        cout = _cout(groupe)
        if cout is not None:
            candidats.append((cout, g, groupe))
    candidats.sort(key=lambda x: x[0])
    utilises: set[tuple[int, int]] = set()
    feuilles = []
    for _, g, groupe in candidats:
        cles = {(i, g[i]) for i in range(4)}
        if cles & utilises:
            continue
        utilises |= cles
        feuilles.append(np.array([c for c, _ in groupe], dtype=np.float32))
    return feuilles


def _noirceur(redressee: np.ndarray, fond: float, x: int, y: int) -> float:
    """Noirceur moyenne du centre d'un rond : 0 = papier blanc, 1 = noir complet."""
    r = int(F.RAYON * 0.62)
    zone = redressee[y - r:y + r + 1, x - r:x + r + 1].astype(np.float32)
    yy, xx = np.ogrid[-r:r + 1, -r:r + 1]
    masque = (xx * xx + yy * yy) <= r * r
    return float(np.clip((fond - zone[masque]) / fond, 0, 1).mean())


# Encre la plus pale que l'on accepte de lire (sinon tout serait du bruit).
ENCRE_MIN = 0.18


def _choisir(valeurs: list[float]) -> tuple[int | None, bool]:
    """Indice du rond noirci (None si aucun) et indicateur de doute."""
    pleins = [i for i, v in enumerate(valeurs) if v >= PLEIN]
    moyens = [i for i, v in enumerate(valeurs) if VIDE < v < PLEIN]
    if len(pleins) == 1 and not moyens:
        return pleins[0], False
    if not pleins and not moyens:
        return None, False
    # Plusieurs ronds noircis, ou un rond a moitie : on propose le plus noir mais on le signale.
    return int(np.argmax(valeurs)), True


def lire_image(image: np.ndarray, nb_questions: int) -> list[Lecture]:
    gris = image if image.ndim == 2 else cv2.cvtColor(image, cv2.COLOR_BGR2GRAY)
    lectures = []
    for centres in _grouper(_reperes(gris)):
        h = cv2.getPerspectiveTransform(centres, _cible)
        redressee = cv2.warpPerspective(gris, h, (F.LARGEUR, F.HAUTEUR), flags=cv2.INTER_LINEAR)
        # Niveau du papier : on egalise un eclairage inegal (ombre, lampe de cote).
        fond_local = cv2.medianBlur(cv2.resize(redressee, (50, 71)), 5)
        fond_local = cv2.resize(fond_local, (F.LARGEUR, F.HAUTEUR), interpolation=cv2.INTER_LINEAR).astype(np.float32)
        egalisee = np.clip(redressee.astype(np.float32) / np.maximum(fond_local, 1) * 220, 0, 255).astype(np.uint8)
        fond = 220.0

        # Egalite crayon pale / stylo fonce : on mesure l'encre de CET eleve sur son numero
        # (chaque colonne du numero a toujours un rond noirci), puis chaque rond est compare a cette encre.
        brut_num = [[_noirceur(egalisee, fond, *F.centre_numero(c, v)) for v in range(10)] for c in range(F.CHIFFRES_NUMERO)]
        encre = max(ENCRE_MIN, float(np.median([max(col) for col in brut_num])))

        chiffres, numero_douteux = [], False
        for c in range(F.CHIFFRES_NUMERO):
            vals = [v / encre for v in brut_num[c]]
            choix, doute = _choisir(vals)
            numero_douteux |= doute or choix is None
            chiffres.append(None if choix is None else str(choix))
        numero = "".join(chiffres) if all(chiffres) else None

        reponses, douteuses = [], []
        for q in range(1, nb_questions + 1):
            vals = [_noirceur(egalisee, fond, *F.centre_reponse(q, o)) / encre for o in range(4)]
            choix, doute = _choisir(vals)
            reponses.append(None if choix is None else F.OPTIONS[choix])
            if doute:
                douteuses.append(q)
        coins_img = cv2.perspectiveTransform(
            np.array([[[0, 0]], [[F.LARGEUR, 0]], [[F.LARGEUR, F.HAUTEUR]], [[0, F.HAUTEUR]]], dtype=np.float32),
            np.linalg.inv(h),
        ).reshape(4, 2)
        nettete = float(cv2.Laplacian(redressee, cv2.CV_64F).var())
        lectures.append(Lecture(numero, reponses, douteuses, numero_douteux, coins_img, egalisee, nettete))
    return lectures
