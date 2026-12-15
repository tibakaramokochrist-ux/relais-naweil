"""Essai 1 : lecture d'images fixes (une ou plusieurs feuilles par image).

Mesure, sur des feuilles synthetiques dont on connait les vraies reponses :
- la part des feuilles trouvees dans l'image ;
- la justesse du numero d'eleve ;
- la justesse des reponses lues avec certitude ;
- la part des reponses signalees comme douteuses (a verifier par l'enseignant).
"""
from __future__ import annotations

import argparse
import json
import random
import sys
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import lecture  # noqa: E402
import simuler as S  # noqa: E402


def essai(nb_images: int, par_image: int, difficulte: float, graine: int, nb_questions: int = 20,
          hesitations: int = 0) -> dict:
    rng = random.Random(graine)
    stats = dict(feuilles=0, trouvees=0, numero_juste=0, numero_faux=0, numero_signale=0,
                 reponses=0, justes=0, fausses_non_signalees=0, signalees=0, temps_ms=[])
    for _ in range(nb_images):
        verites, images = [], []
        for _ in range(par_image):
            numero, reps = S.eleve_au_hasard(nb_questions, rng)
            verites.append((numero, reps))
            images.append(S.remplir(nb_questions, numero, reps, rng, hesitations))
        cadre = S.placer(images, rng, difficulte=difficulte)
        t = time.perf_counter()
        lus = lecture.lire_image(cadre, nb_questions)
        stats["temps_ms"].append((time.perf_counter() - t) * 1000)
        stats["feuilles"] += par_image
        # On associe chaque lecture a la feuille la plus proche (ordre gauche-droite).
        lus.sort(key=lambda l: l.coins[:, 0].mean())
        if len(lus) != par_image:
            stats["trouvees"] += 0
            continue
        stats["trouvees"] += par_image
        for (numero, reps), lu in zip(verites, lus):
            if lu.numero_douteux:
                stats["numero_signale"] += 1
            elif lu.numero == numero:
                stats["numero_juste"] += 1
            else:
                stats["numero_faux"] += 1
            for q, (vrai, vu) in enumerate(zip(reps, lu.reponses), start=1):
                stats["reponses"] += 1
                if q in lu.douteuses:
                    stats["signalees"] += 1
                elif vrai == vu:
                    stats["justes"] += 1
                else:
                    stats["fausses_non_signalees"] += 1
    t = stats.pop("temps_ms")
    stats["temps_moyen_ms"] = round(sum(t) / len(t), 1)
    stats["temps_max_ms"] = round(max(t), 1)
    return stats


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    p.add_argument("--images", type=int, default=60)
    p.add_argument("--sortie", default=None)
    a = p.parse_args()
    resultats = {}
    for nom, par_image, diff, hes in [("1 feuille, conditions normales", 1, 1.0, 0),
                                      ("1 feuille, conditions difficiles", 1, 1.6, 3),
                                      ("2 feuilles dans le meme cadre", 2, 1.0, 0),
                                      ("3 feuilles dans le meme cadre", 3, 1.0, 0)]:
        r = essai(a.images, par_image, diff, graine=42, hesitations=hes)
        resultats[nom] = r
        print(nom, json.dumps(r, ensure_ascii=False))
    if a.sortie:
        Path(a.sortie).write_text(json.dumps(resultats, ensure_ascii=False, indent=2), encoding="utf-8")
