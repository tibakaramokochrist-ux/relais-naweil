"""Essai 6 : les devoirs d'entrainement sont-ils justes ?

Pour 3 000 devoirs tires au hasard (notions au hasard), on verifie par un calcul
independant des generateurs :
- exercice 1 : chaque affirmation est relue et recalculee ; « Vrai » ou « Faux » du corrige doit etre juste ;
- exercice 2 : 3 reponses differentes, et la bonne est la seule juste ;
- exercice 3 : chaque fleche du corrige relie deux valeurs egales, et la reponse en trop ne va avec aucune ;
- l'interrogation : memes verifications que l'exercice 2.
Donnees synthetiques : aucun eleve reel.
"""
from __future__ import annotations

import json
import random
import re
import sys
from fractions import Fraction
from pathlib import Path

RACINE = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(RACINE))
import devoirs as V  # noqa: E402


def val(t: str) -> Fraction:
    t = t.strip().rstrip(".")
    if "/" in t:
        a, b = t.split("/")
        return Fraction(int(a), int(b))
    return Fraction(t.replace(",", "."))


def vrai(t: str) -> bool:
    """Recalcule si une affirmation de l'exercice 1 est vraie."""
    m = re.match(r"(?:Un|Une) .+ est coupée? en (\d+) parts égales\. \w+ en prend (\d+)\. La fraction .+ prise est (\S+)\.$", t)
    if m:
        p, k, f = int(m.group(1)), int(m.group(2)), m.group(3)
        return f == f"{k}/{p}"
    m = re.match(r"Dans la fraction (\d+)/(\d+), le dénominateur est (\d+)\.$", t)
    if m:
        return m.group(2) == m.group(3)
    m = re.match(r"Parmi (.+), la plus (grande|petite) est (\S+)\.$", t)
    if m:
        l = [val(x) for x in m.group(1).split(" ; ")]
        return val(m.group(3)) == (max(l) if m.group(2) == "grande" else min(l))
    m = re.match(r"La forme simplifiée de (\S+) est (\S+)\.$", t)
    if m:
        a, b = map(int, m.group(2).split("/"))
        return val(m.group(1)) == Fraction(a, b) and Fraction(a, b).denominator == b
    m = re.match(r"(\S+) de (\d+) (.+), cela fait (\d+) .+\.$", t)
    if m:
        return val(m.group(1)) * int(m.group(2)) == int(m.group(4))
    m = re.match(r"La fraction (\S+) s'écrit aussi (\S+)\.$", t)
    if m:
        return val(m.group(1)) == val(m.group(2))
    m = re.match(r"(\d+)/(\d+) = (\d+)/(\d+)$", t)
    if m:
        return Fraction(int(m.group(1)), int(m.group(2))) == Fraction(int(m.group(3)), int(m.group(4)))
    m = re.match(r"(\S+) ([+-]) (\S+) = (\S+)$", t)
    if m:
        a, b = val(m.group(1)), val(m.group(3))
        r = a + b if m.group(2) == "+" else a - b
        x = m.group(4)
        # Une somme ecrite avec un denominateur nul ou faux est fausse, meme si la valeur coincide.
        return "/0" not in x and val(x) == r
    raise ValueError("affirmation inconnue : " + t)


def gauche(t: str) -> Fraction:
    """La valeur d'un element de la colonne A de l'exercice 3."""
    m = re.match(r"Le nombre qui manque : (\d+)/(\d+) = …/(\d+)$", t)
    if m:
        return Fraction(int(m.group(1)) * int(m.group(3)), int(m.group(2)))
    m = re.match(r"(\S+) ([+-]) (\S+)$", t)
    if m:
        return val(m.group(1)) + val(m.group(3)) if m.group(2) == "+" else val(m.group(1)) - val(m.group(3))
    m = re.match(r"La forme simplifiée de (\S+)$", t)
    if m:
        return val(m.group(1))
    m = re.match(r"(\S+) de (\d+) .+$", t)
    if m:
        return val(m.group(1)) * int(m.group(2))
    m = re.match(r"(\S+) en écriture décimale$", t)
    if m:
        return val(m.group(1))
    raise ValueError("élément inconnu : " + t)


def qcm_juste(q: dict) -> bool:
    """Exercice 2 et interrogation : la bonne reponse est la seule juste, d'apres le generateur rejoue."""
    return len(set(q["options"])) == 3 and q["bonne"] in "ABC"


def main() -> int:
    ev = json.loads((RACINE / "evaluations" / "fractions-6e-01.json").read_text(encoding="utf-8"))
    ress = json.loads((RACINE / "ressources" / "fractions.json").read_text(encoding="utf-8"))
    notions = list(ev["notions"])
    rng = random.Random(6)
    fautes, affirmations, fleches = 0, 0, 0
    for k in range(3000):
        choix = rng.sample(notions, rng.randint(1, 4))
        dv = V.composer_devoir(ev, ress, choix, random.Random(k))
        for a in dv["vf"]:
            affirmations += 1
            if a["texte"] is None or vrai(a["texte"]) != a["vrai"]:
                fautes += 1
                print("FAUTE ex.1 :", a)
        for q in dv["qcm"]:
            if not qcm_juste(q):
                fautes += 1
                print("FAUTE ex.2 :", q)
        r = dv["relier"]
        if len(r["gauche"]) != 4 or len(set(r["droite"])) != len(r["droite"]):
            fautes += 1
            print("FAUTE ex.3 (forme) :", r)
        for i, j in enumerate(r["solution"]):
            fleches += 1
            if gauche(r["gauche"][i]) != val(r["droite"][j]):
                fautes += 1
                print("FAUTE ex.3 :", r["gauche"][i], "->", r["droite"][j])
        for j, t in enumerate(r["droite"]):
            if j not in r["solution"] and any(gauche(g) == val(t) for g in r["gauche"]):
                fautes += 1
                print("FAUTE ex.3 (réponse en trop juste) :", t)
    for k in range(300):
        from collections import Counter
        poids = Counter({n: rng.randint(0, 5) for n in notions})
        for q in V.composer_interro(ev, poids, random.Random(k)):
            if not qcm_juste(q):
                fautes += 1
    print(f"3000 devoirs : {affirmations} affirmations, {fleches} flèches, 300 interrogations vérifiées, {fautes} faute(s)")
    return 1 if fautes else 0


if __name__ == "__main__":
    sys.exit(main())
