"""Essai 9 : la prise automatique des copies manuscrites à la caméra, sur une vidéo SYNTHÉTIQUE.

La vidéo : table, copie qui arrive, tenue avec un léger tremblement, qui repart ; une copie montrée deux fois ;
deux copies échangées sans laisser la table vide ; une main vide ; du grain et un peu de flou.
Lancer : ..\\.venv\\Scripts\\python essais\\essai_camera_copies.py <dossier de travail> [hauteur de l'image, 1080 par défaut]
Puis, avec l'IA (environ une minute par copie) : ... essai_camera_copies.py <dossier de travail> <hauteur> --ia
"""
from __future__ import annotations

import shutil
import subprocess
import sys
from pathlib import Path

import cv2
import numpy as np

ICI = Path(__file__).parent


def film(sortie: Path, H: int) -> list[str]:
    L, rng = H * 16 // 9, np.random.default_rng(9)
    copies = sorted((ICI / "copies-demo").glob("copie-*.jpg"))
    ordre = [0, 1, 1, 2, 3, 4, 5, 6, 7, 8]           # la deuxième est montrée deux fois de suite
    attendu = [copies[i].stem[6:] for i in (0, 1, 2, 3, 4, 5, 6, 7, 8)]
    v = cv2.VideoWriter(str(sortie), cv2.VideoWriter_fourcc(*"MJPG"), 15, (L, H))
    table = cv2.GaussianBlur(rng.normal(70, 25, (H // 8, L // 8, 3)).clip(0, 255).astype(np.uint8), (0, 0), 2)
    table = cv2.resize(table, (L, H))

    def image(page, x, y):
        f = table.copy()
        if page is not None:
            h, w = page.shape[:2]
            a, b, c, d = max(0, x), max(0, y), min(L, x + w), min(H, y + h)
            if a < c and b < d:
                f[b:d, a:c] = page[b - y:d - y, a - x:c - x]
        f = cv2.GaussianBlur(f, (3, 3), 0)
        v.write((f + rng.normal(0, 4, f.shape)).clip(0, 255).astype(np.uint8))
    pages = []
    for c in copies:
        im = cv2.imdecode(np.fromfile(str(c), np.uint8), cv2.IMREAD_COLOR)
        k = H * 0.98 / im.shape[0]
        pages.append(cv2.resize(im, None, fx=k, fy=k, interpolation=cv2.INTER_AREA))
    for _ in range(15):
        image(None, 0, 0)
    for rang, i in enumerate(ordre):
        p = pages[i]
        x0 = (L - p.shape[1]) // 2
        for x in np.linspace(L, x0, 8).astype(int):
            image(p, x, H // 100)
        for _ in range(26):                            # 1,7 s tenue à la main
            image(p, x0 + rng.integers(-1, 2), H // 100 + rng.integers(-1, 2))
        if rang != 4:                                  # une fois, la suivante arrive sans table vide
            for x in np.linspace(x0, -p.shape[1], 8).astype(int):
                image(p, x, H // 100)
            for _ in range(8):
                image(None, 0, 0)
    v.release()
    return attendu


def lecture(t: Path, H: int) -> None:
    """Le vrai programme lit les pages prises à la caméra ; on compare avec ce qui est écrit."""
    import json
    sys.path[:0] = [str(ICI), str(ICI.parent)]
    import copies as C
    from essai_copies import DEVOIR, devoir
    ev = devoir()
    ev.update(titre="Essai", notions={q["notion"]: {} for q in DEVOIR}, erreurs={})
    verite = json.loads((ICI / "copies-demo/verite.json").read_text(encoding="utf-8"))
    shutil.rmtree(t / "lu", ignore_errors=True)
    C.lire(ev, C.lister(t / "pages"), t / "lu")
    copies = json.loads((t / "lu/copies.json").read_text(encoding="utf-8"))["copies"]
    nb = bon = muet = signale = 0
    for c in copies:
        for r in c["reponses"]:
            vrai = verite.get(c["numero"], {}).get(r["repere"], "")
            ok = C.cle(r["lu"]) == C.cle(vrai)
            nb, bon, muet, signale = nb + 1, bon + ok, muet + (not ok and not r["doute"]), signale + bool(r["doute"])
            if not ok:
                print("   mal lue :", c["numero"], r["repere"], "vrai", vrai, "lu", r["lu"], "| signalée :", bool(r["doute"]))
    s = sorted(c["secondes"] for c in copies)
    res = {"donnees": "SYNTHÉTIQUES : vidéo fabriquée, polices manuscrites", "hauteur_camera": H, "copies": len(copies), "numeros_lus": sum(c["numero_lu"] and c["numero"] in verite for c in copies),
           "reponses": nb, "bien_lues": bon, "signalees_au_professeur": signale, "mal_lues_sans_signal": muet, "secondes_mediane": s[len(s) // 2]}
    print(json.dumps(res, ensure_ascii=False))
    (ICI / f"resultats_essai9_camera_{H}.json").write_text(json.dumps(res, ensure_ascii=False, indent=1), encoding="utf-8")


def main() -> None:
    t, H = Path(sys.argv[1]), int(sys.argv[2]) if len(sys.argv) > 2 else 1080
    if "--ia" in sys.argv:
        lecture(t, H)
        return
    shutil.rmtree(t / "pages", ignore_errors=True)
    t.mkdir(parents=True, exist_ok=True)
    attendu = film(t / "film.avi", H)
    r = subprocess.run([sys.executable, "-X", "utf8", str(ICI.parent / "camera_copies.py"), "--video", str(t / "film.avi"), "--sortie", str(t / "pages"), "--sans-fenetre"],
                       capture_output=True, text=True, encoding="utf-8")
    print(r.stdout.strip(), r.stderr.strip()[-600:])
    print("attendu :", len(attendu), "pages, dans l'ordre", attendu)


if __name__ == "__main__":
    main()
