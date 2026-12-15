"""Essai 3 : le diagnostic retrouve-t-il la vraie cause ?

On fabrique des eleves virtuels dont on CONNAIT la lacune d'origine : une notion
non acquise (par exemple "fractions egales", N5). Toutes les notions qui en
dependent sont alors fragiles elles aussi. L'eleve repond au controle :
- notion acquise (et prerequis acquis) : juste 90 % du temps ;
- sinon : juste 25 % du temps (il devine), et quand il se trompe, il choisit
  le piege qui correspond a son erreur s'il en existe un.
On compare la cause trouvee par le diagnostic avec la vraie lacune.

Comparaison avec une methode simple, sans graphe : "la notion ou l'eleve a le
plus de reponses fausses". C'est ce que ferait un enseignant qui regarde
seulement les questions ratees.
"""
from __future__ import annotations

import argparse
import json
import random
import sys
from collections import Counter
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import diagnostic as D  # noqa: E402

EV = json.loads((Path(__file__).resolve().parents[1] / "evaluations" / "fractions-6e-01.json").read_text(encoding="utf-8"))
NOTIONS = EV["notions"]


def touchees(lacune: str) -> set[str]:
    """La lacune et toutes les notions qui en dependent."""
    res = {lacune}
    change = True
    while change:
        change = False
        for n, info in NOTIONS.items():
            if n not in res and any(p in res for p in info["prerequis"]):
                res.add(n)
                change = True
    return res


def repondre(lacune, rng: random.Random, solide: float = 0.90, fragile: float = 0.25, lacune2=None) -> list[str | None]:
    fragiles = (touchees(lacune) if lacune else set()) | (touchees(lacune2) if lacune2 else set())
    reps = []
    for q in EV["questions"]:
        if q["notion"] not in fragiles:
            juste = rng.random() < solide
        else:
            juste = rng.random() < fragile
        if juste:
            reps.append(q["bonne"])
        else:
            pieges = list(q["pieges"])
            autres = [o for o in "ABCD" if o != q["bonne"]]
            reps.append(rng.choice(pieges) if pieges and rng.random() < 0.8 else rng.choice(autres))
    return reps


def methode_simple(reponses) -> str | None:
    fautes = Counter(q["notion"] for q, r in zip(EV["questions"], reponses) if r != q["bonne"])
    return fautes.most_common(1)[0][0] if fautes else None


def essai(par_lacune: int, graine: int, solide: float = 0.90, fragile: float = 0.25) -> dict:
    rng = random.Random(graine)
    lacunes = [n for n in NOTIONS if n != "N1"] + ["N1"]
    res = {}
    total = {"graphe": 0, "simple": 0, "n": 0, "fausse_alerte": 0, "eleves_sans_lacune": 0}
    for lacune in lacunes:
        ok_g = ok_s = 0
        for _ in range(par_lacune):
            reps = repondre(lacune, rng, solide, fragile)
            d = D.diagnostiquer(EV, reps)
            trouve = d["cause"]["notion"] if d["cause"] else None
            ok_g += trouve == lacune
            ok_s += methode_simple(reps) == lacune
        res[lacune] = {"notion": NOTIONS[lacune]["nom"], "graphe": round(ok_g / par_lacune, 2), "simple": round(ok_s / par_lacune, 2)}
        total["graphe"] += ok_g
        total["simple"] += ok_s
        total["n"] += par_lacune
    # Eleves sans lacune : le diagnostic ne doit pas inventer de cause.
    for _ in range(par_lacune * 3):
        d = D.diagnostiquer(EV, repondre(None, rng, solide, fragile))
        total["eleves_sans_lacune"] += 1
        total["fausse_alerte"] += d["cause"] is not None
    return {"par_lacune": res,
            "cause_juste_avec_graphe": round(total["graphe"] / total["n"], 2),
            "cause_juste_methode_simple": round(total["simple"] / total["n"], 2),
            "fausses_alertes_sans_lacune": round(total["fausse_alerte"] / total["eleves_sans_lacune"], 2)}


def deux_lacunes(n: int, graine: int) -> dict:
    """Deux lacunes sans lien (ex. N7 et N8). On compte juste si la cause trouvee est l'une des deux."""
    rng = random.Random(graine)
    paires = [("N7", "N8"), ("N7", "N3"), ("N4", "N8"), ("N10", "N7")]
    ok = simple = 0
    for a, b in paires:
        for _ in range(n):
            reps = repondre(a, rng, lacune2=b)
            d = D.diagnostiquer(EV, reps)
            ok += bool(d["cause"]) and d["cause"]["notion"] in (a, b)
            simple += methode_simple(reps) in (a, b)
    return {"cause_juste_avec_graphe": round(ok / (n * len(paires)), 2), "cause_juste_methode_simple": round(simple / (n * len(paires)), 2)}


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    p.add_argument("--eleves", type=int, default=200, help="eleves par lacune")
    p.add_argument("--sortie", default=None)
    a = p.parse_args()
    r = {"eleves conformes au modele (juste 90 % / 25 %)": essai(a.eleves, 11),
         "eleves differents du modele (juste 80 % / 40 %)": essai(a.eleves, 12, 0.80, 0.40),
         "deux lacunes independantes": deux_lacunes(a.eleves, 13)}
    for k, v in r.items():
        print(k, json.dumps({x: y for x, y in v.items() if x != "par_lacune"}, ensure_ascii=False))
    if a.sortie:
        Path(a.sortie).write_text(json.dumps(r, ensure_ascii=False, indent=2), encoding="utf-8")
