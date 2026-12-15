"""Correction des feuilles qui passent devant la camera.

L'enseignant pose son telephone ou sa webcam, puis fait passer les feuilles
devant, une par une ou plusieurs a la fois. Chaque feuille doit etre
validee en 3 secondes au plus :
- des que 2 lectures concordent, la feuille est validee ;
- au bout de 3 s sans accord, on garde le vote majoritaire, et les
  questions qui changent d'une lecture a l'autre sont signalees.
La meilleure image de chaque feuille est gardee comme preuve.

Coupure de courant : chaque copie validee est ecrite tout de suite dans
journal.jsonl. En relancant, les copies deja lues sont reprises et le
professeur continue la ou il s'etait arrete.

Utilisation :
  python scanner.py --evaluation evaluations/fractions-6e-01.json --camera 0
  python scanner.py --evaluation ... --video essai.mp4 --sans-fenetre
"""
from __future__ import annotations

import argparse
import json
import os
import time
from collections import Counter
from dataclasses import dataclass, field
from pathlib import Path

import cv2
import numpy as np

import lecture as L

DELAI_MAX = 3.0        # secondes pour valider une feuille
ACCORDS = 2            # lectures identiques necessaires


@dataclass
class Suivi:
    numero: str
    debut: float
    lectures: list = field(default_factory=list)
    validee: bool = False
    resultat: dict | None = None
    duree: float | None = None


def corriger(evaluation: dict, numero: str, reponses: list, douteuses: list[int]) -> dict:
    erreurs = Counter()
    details = []
    note = 0
    for q, rep in zip(evaluation["questions"], reponses):
        juste = rep == q["bonne"]
        note += juste
        erreur = None if juste or rep is None else q["pieges"].get(rep)
        if erreur:
            erreurs[erreur] += 1
        details.append({"n": q["n"], "notion": q["notion"], "reponse": rep, "juste": juste,
                        "erreur": erreur, "a_verifier": q["n"] in douteuses})
    return {"numero": numero, "note": note, "sur": len(evaluation["questions"]),
            "a_verifier": douteuses, "erreurs": dict(erreurs), "details": details}


def ecrire_sur(chemin: Path, texte: str) -> None:
    """Ecrit d'abord a cote, puis remplace : une coupure laisse l'ancien fichier entier, jamais un fichier a moitie ecrit."""
    tmp = chemin.with_suffix(chemin.suffix + ".tmp")
    with open(tmp, "w", encoding="utf-8") as f:
        f.write(texte)
        f.flush()
        os.fsync(f.fileno())
    os.replace(tmp, chemin)


class Scanner:
    def __init__(self, evaluation: dict, dossier: Path):
        self.ev = evaluation
        self.nb = len(evaluation["questions"])
        self.dossier = dossier
        (dossier / "copies").mkdir(parents=True, exist_ok=True)
        self.suivis: dict[str, Suivi] = {}
        self.sans_numero = 0
        self.journal = dossier / "journal.jsonl"
        self.reprises = 0
        if self.journal.exists():
            # Une ligne coupee en plein milieu (coupure pendant l'ecriture) est ignoree : la copie sera relue.
            for ligne in self.journal.read_text(encoding="utf-8").splitlines():
                try:
                    r = json.loads(ligne)
                except json.JSONDecodeError:
                    continue
                if r.get("evaluation") != evaluation["id"]:
                    continue
                s = Suivi(r["resultat"]["numero"], 0.0)
                s.resultat, s.validee, s.duree = r["resultat"], True, r["duree"]
                self.suivis[s.numero] = s
                self.reprises += 1

    def _valider(self, s: Suivi, maintenant: float, accord: bool) -> None:
        lus = s.lectures
        if accord:
            reponses = list(lus[-1].reponses)
            douteuses = sorted(set(lus[-1].douteuses))
        else:
            # Vote par question ; une question qui varie entre lectures est a verifier.
            reponses, douteuses = [], set()
            for q in range(self.nb):
                votes = Counter(l.reponses[q] for l in lus)
                rep, nb = votes.most_common(1)[0]
                reponses.append(rep)
                if nb < len(lus) or any(q + 1 in l.douteuses for l in lus):
                    douteuses.add(q + 1)
            douteuses = sorted(douteuses)
        meilleure = max(lus, key=lambda l: l.nettete)
        cv2.imwrite(str(self.dossier / "copies" / f"{s.numero}.jpg"), meilleure.redressee,
                    [cv2.IMWRITE_JPEG_QUALITY, 80])
        s.resultat = corriger(self.ev, s.numero, reponses, douteuses)
        s.validee, s.duree = True, maintenant - s.debut
        with open(self.journal, "a", encoding="utf-8") as f:
            f.write(json.dumps({"evaluation": self.ev["id"], "duree": s.duree, "resultat": s.resultat}, ensure_ascii=False) + "\n")
            f.flush()
            os.fsync(f.fileno())

    def traiter(self, image: np.ndarray, maintenant: float) -> list[tuple[L.Lecture, Suivi | None]]:
        vues = []
        for lu in L.lire_image(image, self.nb):
            if lu.numero is None or lu.numero_douteux:
                self.sans_numero += 1
                vues.append((lu, None))
                continue
            s = self.suivis.get(lu.numero)
            if s is None:
                s = self.suivis[lu.numero] = Suivi(lu.numero, maintenant)
            if not s.validee:
                s.lectures.append(lu)
                identiques = [l for l in s.lectures if l.reponses == lu.reponses and not l.douteuses]
                if len(identiques) >= ACCORDS:
                    self._valider(s, maintenant, accord=True)
            vues.append((lu, s))
        # Les feuilles commencees depuis plus de 3 s sont validees avec ce qu'on a.
        for s in self.suivis.values():
            if not s.validee and s.lectures and maintenant - s.debut >= DELAI_MAX:
                self._valider(s, maintenant, accord=False)
        return vues

    def terminer(self, maintenant: float) -> dict:
        for s in self.suivis.values():
            if not s.validee and s.lectures:
                self._valider(s, maintenant, accord=False)
        eleves = sorted((s.resultat for s in self.suivis.values() if s.resultat), key=lambda r: r["numero"])
        bilan = {"evaluation": self.ev["id"], "nb_copies": len(eleves),
                 "durees_validation_s": {s.numero: round(s.duree, 2) for s in self.suivis.values() if s.duree is not None},
                 "eleves": eleves}
        ecrire_sur(self.dossier / "resultats.json", json.dumps(bilan, ensure_ascii=False, indent=2))
        return bilan


def dessiner(image: np.ndarray, vues) -> np.ndarray:
    sortie = image if image.ndim == 3 else cv2.cvtColor(image, cv2.COLOR_GRAY2BGR)
    for lu, s in vues:
        if s is None:
            couleur, texte = (0, 0, 255), "Numero illisible"
        elif s.validee:
            r = s.resultat
            couleur = (60, 200, 60)
            texte = f"{s.numero}  {r['note']}/{r['sur']}  OK" + (f"  ({len(r['a_verifier'])} a verifier)" if r["a_verifier"] else "")
        else:
            couleur, texte = (0, 165, 255), f"{s.numero}  lecture..."
        pts = lu.coins.astype(np.int32)
        cv2.polylines(sortie, [pts], True, couleur, 4)
        x, y = pts[:, 0].min(), max(30, pts[:, 1].min() - 10)
        cv2.putText(sortie, texte, (int(x), int(y)), cv2.FONT_HERSHEY_SIMPLEX, 0.8, couleur, 2)
    return sortie


def main() -> None:
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--evaluation", required=True)
    p.add_argument("--camera", type=int, default=None)
    p.add_argument("--video", default=None)
    p.add_argument("--sortie", default="resultats")
    p.add_argument("--sans-fenetre", action="store_true")
    a = p.parse_args()

    ev = json.loads(Path(a.evaluation).read_text(encoding="utf-8"))
    dossier = Path(a.sortie) / ev["id"]
    sc = Scanner(ev, dossier)
    if sc.reprises:
        print(f"Reprise : {sc.reprises} copies deja corrigees avant l'interruption.")
    source = cv2.VideoCapture(a.video if a.video else (a.camera or 0))
    if a.camera is not None:
        source.set(cv2.CAP_PROP_FRAME_WIDTH, 1280)
        source.set(cv2.CAP_PROP_FRAME_HEIGHT, 720)
    images_par_s = source.get(cv2.CAP_PROP_FPS) or 30
    i = 0
    debut = time.perf_counter()
    while True:
        ok, image = source.read()
        if not ok:
            break
        # Pour une video, le temps est celui de la video ; pour une camera, le temps reel.
        maintenant = i / images_par_s if a.video else time.perf_counter() - debut
        i += 1
        vues = sc.traiter(image, maintenant)
        if not a.sans_fenetre:
            cv2.imshow("Correcteur - Echap pour terminer", dessiner(image, vues))
            if cv2.waitKey(1) == 27:
                break
    bilan = sc.terminer(maintenant if i else 0.0)
    print(f"{bilan['nb_copies']} copies corrigees -> {dossier / 'resultats.json'}")


if __name__ == "__main__":
    main()
