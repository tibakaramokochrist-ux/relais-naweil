"""Prend en photo les copies écrites à la main, à la webcam, sans feuille spéciale.

Le professeur montre ses copies une par une. Dès que l'écriture est visible, assez grosse et immobile, la page
est prise toute seule (la plus nette des images), puis le programme attend la page suivante. L'IA lit après (copies.py).
Touches : Espace = prendre maintenant, Retour arrière = retirer la dernière page, Échap = terminer.

  python camera_copies.py --sortie <dossier> [--camera 0 | --video film.mp4 --sans-fenetre] [--pages 2]
"""
from __future__ import annotations

import argparse
import sys
import threading
import time
from pathlib import Path

import cv2
import numpy as np

IMMOBILE = 0.7        # secondes sans bouger avant de prendre la page
PAUSE = 0.12          # secondes entre deux analyses
BOUGE = 4.0           # différence moyenne entre deux images (sur 255) au-dessus de laquelle la feuille bouge
PETIT = 9             # hauteur d'une lettre, en points de la caméra, sous laquelle l'IA lirait mal
MEME = 0.55           # ressemblance avec la dernière page prise au-dessus de laquelle c'est la même
FENETRE = "Relais - copies a la camera"


def ecriture(image: np.ndarray):
    """Cherche de l'écriture sur du papier clair. Renvoie (cadre, hauteur d'une lettre, encre) ou None."""
    k = min(1.0, 1280 / max(image.shape[:2]))
    gris = cv2.cvtColor(image, cv2.COLOR_BGR2GRAY)
    if k < 1:
        gris = cv2.resize(gris, None, fx=k, fy=k, interpolation=cv2.INTER_AREA)
    h, w = gris.shape
    fond = cv2.resize(cv2.medianBlur(cv2.resize(gris, (w // 4, h // 4)), 21), (w, h))
    encre = ((cv2.subtract(fond, gris) > 28) & (fond > 90)).astype(np.uint8)
    _, _, st, ce = cv2.connectedComponentsWithStats(encre, connectivity=8)
    ok = (st[:, 3] >= 5) & (st[:, 3] <= h // 8) & (st[:, 2] >= 2) & (st[:, 2] <= w // 4) & (st[:, 4] >= 10)
    ok &= (st[:, 0] > 2) & (st[:, 1] > 2) & (st[:, 0] + st[:, 2] < w - 2) & (st[:, 1] + st[:, 3] < h - 2)
    ok[0] = False
    if not 15 <= ok.sum() <= 3000:
        return None
    st, ce = st[ok], ce[ok]
    voisins = (np.abs(ce[:, None] - ce[None]).max(axis=2) < max(w, h) / 12).sum(axis=1) >= 5
    st = st[voisins]
    if len(st) < 15:
        return None
    x0, y0 = st[:, 0].min(), st[:, 1].min()
    x1, y1 = (st[:, 0] + st[:, 2]).max(), (st[:, 1] + st[:, 3]).max()
    papier = fond[y0:y1, x0:x1]
    # Du papier : un fond clair et à peu près uni. Un visage ou une salle ne l'est pas.
    if (np.abs(papier.astype(int) - int(np.median(papier))) < 45).mean() < 0.8:
        return None
    return tuple(int(v / k) for v in (x0, y0, x1, y1)), float(np.median(st[:, 3])) / k, encre[y0:y1, x0:x1]


def signature(encre: np.ndarray) -> np.ndarray:
    """La forme générale de l'écriture, sans sa place ni sa taille dans l'image."""
    s = cv2.resize(encre.astype(np.float32), (48, 64), interpolation=cv2.INTER_AREA)
    s = cv2.GaussianBlur(s, (3, 3), 0)
    return (s - s.mean()) / (s.std() + 1e-6)


class Preneur:
    """Décide quand prendre une page. Ne dépend ni de la caméra ni de l'écran : se teste sur une vidéo."""

    def __init__(self):
        self.avant = None
        self.debut = None          # depuis quand la feuille ne bouge plus
        self.meilleure = None      # (netteté, image)
        self.derniere = None       # signature de la dernière page prise
        self.attendre = False      # après une prise : attendre que la feuille parte ou change
        self.cadre = None
        self.etat = "Montrez une copie"

    def traiter(self, image: np.ndarray, t: float):
        """Renvoie l'image à garder quand une nouvelle page vient d'être prise, sinon None."""
        petit = cv2.GaussianBlur(cv2.cvtColor(cv2.resize(image, (320, 240)), cv2.COLOR_BGR2GRAY), (5, 5), 0)
        bouge = self.avant is None or cv2.absdiff(petit, self.avant).mean() > BOUGE
        self.avant = petit
        if bouge:
            self.debut, self.meilleure, self.attendre, self.cadre = None, None, False, None
            self.etat = "Ne bougez plus"
            return None
        if self.attendre:
            self.etat = "Page prise. La suivante"
            return None
        vu = ecriture(image)
        if vu is None:
            self.debut, self.meilleure, self.cadre = None, None, None
            self.etat = "Montrez une copie"
            return None
        self.cadre, lettre, encre = vu
        if lettre < PETIT:
            self.debut, self.meilleure = None, None
            self.etat = "Approchez la feuille : écriture trop petite"
            return None
        x0, y0, x1, y1 = self.cadre
        nettete = cv2.Laplacian(cv2.cvtColor(image[y0:y1, x0:x1], cv2.COLOR_BGR2GRAY), cv2.CV_64F).var()
        if self.meilleure is None or nettete > self.meilleure[0]:
            self.meilleure = (nettete, image.copy(), signature(encre))
        self.debut = t if self.debut is None else self.debut
        self.etat = "Je prends la page"
        if t - self.debut < IMMOBILE:
            return None
        _, belle, sig = self.meilleure
        self.debut, self.meilleure, self.attendre = None, None, True
        if self.derniere is not None and float((sig * self.derniere).mean()) > MEME:
            self.etat = "Page déjà prise. La suivante"
            return None
        self.derniere = sig
        self.etat = "Page prise. La suivante"
        return belle


def garder(image: np.ndarray, sortie: Path, n: int) -> Path:
    k = 1800 / max(image.shape[:2])  # une webcam donne une petite image : l'agrandir aide l'IA à lire
    if k > 1:
        image = cv2.resize(image, None, fx=k, fy=k, interpolation=cv2.INTER_CUBIC)
    f = sortie / f"page-{n:03d}.jpg"
    cv2.imencode(".jpg", image, [cv2.IMWRITE_JPEG_QUALITY, 93])[1].tofile(str(f))
    return f


def bip() -> None:
    try:
        import winsound
        threading.Thread(target=winsound.Beep, args=(1200, 130), daemon=True).start()
    except ImportError:
        pass


def dessiner(image: np.ndarray, p: Preneur, n: int, pages: int, eclair: bool) -> np.ndarray:
    from PIL import Image, ImageDraw, ImageFont
    k = 1100 / image.shape[1]
    vue = cv2.resize(image, None, fx=k, fy=k)
    vert, orange = (90, 200, 60), (30, 160, 255)
    if p.cadre:
        x0, y0, x1, y1 = (int(v * k) for v in p.cadre)
        cv2.rectangle(vue, (x0 - 12, y0 - 12), (x1 + 12, y1 + 12), vert if p.attendre else orange, 4)
    if eclair:
        cv2.rectangle(vue, (0, 0), (vue.shape[1] - 1, vue.shape[0] - 1), vert, 26)
    compte = f"{n} page{'s' if n > 1 else ''}" if pages == 1 else f"Copie {n // pages + 1}, page {n % pages + 1} sur {pages}"
    img = Image.fromarray(cv2.cvtColor(cv2.copyMakeBorder(vue, 0, 84, 0, 0, cv2.BORDER_CONSTANT, value=(54, 20, 10)), cv2.COLOR_BGR2RGB))
    d, y = ImageDraw.Draw(img), vue.shape[0]
    d.text((20, y + 8), p.etat, font=ImageFont.truetype("segoeuib.ttf", 30), fill=(255, 255, 255))
    d.text((20, y + 50), "Espace : prendre maintenant     Retour arrière : retirer la dernière     Échap : terminer et lire", font=ImageFont.truetype("segoeui.ttf", 18), fill=(190, 200, 225))
    f = ImageFont.truetype("segoeuib.ttf", 28)
    d.text((img.width - 20 - d.textlength(compte, font=f), y + 8), compte, font=f, fill=(255, 238, 50))
    return cv2.cvtColor(np.array(img), cv2.COLOR_RGB2BGR)


def main() -> None:
    a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    a.add_argument("--sortie", required=True)
    a.add_argument("--camera", type=int, default=0)
    a.add_argument("--video")
    a.add_argument("--pages", type=int, default=1)
    a.add_argument("--sans-fenetre", action="store_true")
    a = a.parse_args()
    sortie = Path(a.sortie)
    sortie.mkdir(parents=True, exist_ok=True)
    faites = sorted(sortie.glob("page-*.jpg"))  # on continue une série interrompue
    if a.video:
        source = cv2.VideoCapture(a.video)
    else:
        source = cv2.VideoCapture(a.camera, cv2.CAP_DSHOW)
        # L'écriture est fine : demander la plus grande image que la webcam sait donner.
        source.set(cv2.CAP_PROP_FOURCC, cv2.VideoWriter_fourcc(*"MJPG"))
        source.set(cv2.CAP_PROP_FRAME_WIDTH, 1920)
        source.set(cv2.CAP_PROP_FRAME_HEIGHT, 1080)
    ok, image = source.read() if source.isOpened() else (False, None)
    for _ in range(0 if a.video else 20):  # une webcam met parfois un instant à donner sa première image
        if ok:
            break
        time.sleep(0.1)
        ok, image = source.read()
    if not ok:
        print("La caméra ne s'ouvre pas. Branchez-la, et fermez les autres logiciels qui l'utilisent (Teams, Zoom, navigateur).")
        sys.exit(1)
    fps, i, debut, vu, eclair = source.get(cv2.CAP_PROP_FPS) or 30, 0, time.perf_counter(), -1.0, -1.0
    p = Preneur()
    if not a.sans_fenetre:
        cv2.namedWindow(FENETRE)
        cv2.setWindowProperty(FENETRE, cv2.WND_PROP_TOPMOST, 1)
    ratees = 0
    while True:
        t = i / fps if a.video else time.perf_counter() - debut
        i += 1
        nouvelle = None
        if t - vu >= PAUSE:
            vu = t
            nouvelle = p.traiter(image, t)
        touche = -1
        if not a.sans_fenetre:
            cv2.imshow(FENETRE, dessiner(image, p, len(faites), a.pages, t < eclair))
            touche = cv2.waitKey(1)
            if touche == 27 or cv2.getWindowProperty(FENETRE, cv2.WND_PROP_VISIBLE) < 1:
                break
        if touche == 32:
            nouvelle, p.attendre = image, True
            e = ecriture(image)
            p.derniere = signature(e[2]) if e else None
        if touche == 8 and faites:
            faites.pop().unlink(missing_ok=True)
            p.derniere, p.attendre, p.debut, p.meilleure = None, True, None, None
        if nouvelle is not None:
            n = int(faites[-1].stem.split("-")[1]) + 1 if faites else 1
            faites.append(garder(nouvelle, sortie, n))
            eclair = t + 0.5
            if not a.sans_fenetre:
                bip()
        ok, image = source.read()
        ratees = 0 if ok else ratees + 1
        if not ok:
            if a.video or ratees > 50:
                break
            time.sleep(0.05)
            ok, image = source.read()
            if not ok:
                image = np.zeros((720, 1280, 3), np.uint8)
    source.release()
    if not a.sans_fenetre:
        cv2.destroyAllWindows()
    print(f"{len(faites)} page{'s' if len(faites) > 1 else ''} prise{'s' if len(faites) > 1 else ''}.")


if __name__ == "__main__":
    main()
