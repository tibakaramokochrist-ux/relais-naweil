"""Lit le code d'un élève (QR affiché par son Dabord, « Mon code ») avec la webcam du professeur.

Affiche ce que voit la caméra ; dès qu'un code Relais est lu, écrit « CODE:<texte> » et s'arrête.
Échap pour annuler. Tout se fait sur le PC, sans Internet.
  python code_eleve.py --camera 0
  python code_eleve.py --image photo.png      (pour les essais)
"""
import argparse
import sys
import time

import cv2


def lire(image) -> str | None:
    texte, _, _ = cv2.QRCodeDetector().detectAndDecode(image)
    return texte if texte.startswith("RELAIS|") else None


def main() -> None:
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--camera", type=int, default=0)
    p.add_argument("--image")
    p.add_argument("--delai", type=float, default=90, help="secondes avant d'abandonner")
    a = p.parse_args()
    if a.image:
        t = lire(cv2.imread(a.image))
        print(f"CODE:{t}" if t else "AUCUN")
        return
    cam = cv2.VideoCapture(a.camera, cv2.CAP_DSHOW)
    if not cam.isOpened():
        print("ERREUR:la caméra ne s'ouvre pas")
        sys.exit(1)
    fin = time.time() + a.delai
    fenetre = "Relais : montrez le code de l'eleve (Echap pour annuler)"
    try:
        while time.time() < fin:
            ok, image = cam.read()
            if not ok:
                continue
            t = lire(image)
            cv2.imshow(fenetre, image)
            if t:
                print(f"CODE:{t}", flush=True)
                return
            if cv2.waitKey(1) == 27:
                break
        print("AUCUN")
    finally:
        cam.release()
        cv2.destroyAllWindows()


if __name__ == "__main__":
    main()
