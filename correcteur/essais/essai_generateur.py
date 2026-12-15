"""Essai 4 : les questions fabriquees automatiquement sont-elles justes ?

Pour 2 000 questions par notion, on recalcule la bonne reponse a partir du texte
de la question, par une methode independante du generateur, et on verifie :
- que la reponse marquee comme bonne est bien juste ;
- qu'aucune autre reponse proposee n'est juste elle aussi ;
- qu'il y a 4 reponses differentes ;
- que chaque piege renvoie a une erreur connue.
"""
from __future__ import annotations

import json
import random
import re
import sys
from fractions import Fraction
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import prochain_controle as P  # noqa: E402


def valeur(t: str) -> Fraction:
    t = t.strip()
    if "/" in t:
        a, b = t.split("/")
        return Fraction(int(a), int(b))
    return Fraction(t.replace(",", "."))


def juste(q: dict, option: str) -> bool:
    t, n = q["texte"], q["notion"]
    nums = [int(x) for x in re.findall(r"\d+", t)]
    fracs = [Fraction(int(a), int(b)) for a, b in re.findall(r"(\d+)/(\d+)", t)]
    if n == "N1":
        parts, k = nums[0], nums[1]
        return valeur(option) == Fraction(k, parts) and option == f"{k}/{parts}"
    if n == "N2":
        return option == str(nums[1])
    if n in ("N3", "N4"):
        valeurs = [valeur(o) for o in q["options"]]
        cible = max(valeurs) if "grande" in t else min(valeurs)
        return valeur(option) == cible
    if n == "N5":
        a, b, d = nums
        return Fraction(int(option), d) == Fraction(a, b)
    if n == "N6":
        f = valeur(option)
        return f == fracs[0] and option == f"{f.numerator}/{f.denominator}"
    if n == "N7":
        k, d, total = nums[0], nums[1], nums[2]
        return Fraction(int(option)) == Fraction(k, d) * total
    if n in ("N8", "N9"):
        return valeur(option) == fracs[0] + fracs[1]
    if n == "N10":
        return valeur(option) == fracs[0]
    raise ValueError(n)


def essai(par_notion: int = 2000) -> dict:
    ev = json.loads((Path(__file__).resolve().parents[1] / "evaluations" / "fractions-6e-01.json").read_text(encoding="utf-8"))
    rng = random.Random(3)
    res = {}
    for n, gen in P.GENERATEURS.items():
        fautes = []
        for i in range(par_notion):
            q = gen(rng, 1)
            bonnes = [o for o in q["options"] if juste(q, o)]
            lettre = "ABCD"[q["options"].index(bonnes[0])] if len(bonnes) == 1 else None
            if len(set(q["options"])) != 4:
                fautes.append(("doublon", q))
            elif len(bonnes) != 1:
                fautes.append(("bonnes_reponses=%d" % len(bonnes), q))
            elif lettre != q["bonne"]:
                fautes.append(("mauvaise lettre", q))
            elif any(code not in ev["erreurs"] for code in q["pieges"].values()):
                fautes.append(("piege inconnu", q))
            elif q["bonne"] in q["pieges"]:
                fautes.append(("la bonne reponse est marquee comme piege", q))
        res[n] = {"questions": par_notion, "fautes": len(fautes), "exemple_faute": fautes[0] if fautes else None}
    return res


if __name__ == "__main__":
    r = essai()
    for n, v in r.items():
        print(n, v["questions"], "questions,", v["fautes"], "faute(s)", "" if not v["exemple_faute"] else v["exemple_faute"])
    if len(sys.argv) > 1:
        Path(sys.argv[1]).write_text(json.dumps(r, ensure_ascii=False, indent=2), encoding="utf-8")
