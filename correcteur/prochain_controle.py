"""Compose automatiquement le prochain controle, centre sur les lacunes de la classe.

Les questions ne sont PAS ecrites par une IA generative : elles sont fabriquees par
des generateurs mathematiques. La bonne reponse est calculee (donc juste par
construction), et chaque mauvaise reponse correspond a une erreur de raisonnement
connue. C'est ce qui permet de reconnaitre l'erreur de chaque eleve a la correction.

Le controle obtenu utilise la meme feuille-reponse : rien a changer a la correction.

Utilisation :
  python prochain_controle.py --evaluation evaluations/fractions-6e-01.json \
      --resultats resultats/fractions-6e-01/resultats.json --sortie evaluations/fractions-6e-02.json
"""
from __future__ import annotations

import argparse
import json
import sys
import math
import random
import re
from collections import Counter
from fractions import Fraction
from pathlib import Path

import diagnostic as D
import formules as FO

# (objet, prenom, feminin) : « une pizza est coupée », « de la pizza ».
OBJETS = [("gâteau", "Awa", False), ("pagne", "Mariam", False), ("champ de manioc", "Koffi", False), ("tablette de chocolat", "Yao", True), ("pizza", "Fatou", True), ("terrain", "Ibrahim", False)]


def fr(f: Fraction) -> str:
    return f"{f.numerator}/{f.denominator}"


def dec(x: Fraction) -> str:
    s = f"{float(x):.4f}".rstrip("0").rstrip(".")
    return s.replace(".", ",")


def _assembler(rng, n, notion, texte, bonne: str, pieges: dict[str, str | None], autres: list[str]):
    """bonne : texte de la bonne reponse ; pieges : texte -> code d'erreur ; autres : reponses de remplissage."""
    # Un piege qui tombe sur la bonne reponse (ex. prendre 3 parts sur 6 : la part prise = le reste) est ecarte.
    pieges = {t: c for t, c in pieges.items() if t != bonne}
    options = [bonne]
    for t in list(pieges) + autres:
        if t not in options and len(options) < 4:
            options.append(t)
    k = 2
    while len(options) < 4:  # completer si des reponses se confondent
        cand = f"{k}"
        if cand not in options:
            options.append(cand)
        k += 1
    rng.shuffle(options)
    lettres = "ABCD"
    return {"n": n, "notion": notion, "texte": texte, "options": options, "bonne": lettres[options.index(bonne)],
            "pieges": {lettres[i]: pieges[o] for i, o in enumerate(options) if o in pieges and pieges[o]}}


def q_N1(rng, n):
    objet, nom, feminin = rng.choice(OBJETS)
    parts = rng.randint(3, 8)
    k = rng.randint(1, parts - 1)
    un, coupe, du = ("Une", "coupée", "de la") if feminin else ("Un", "coupé", "du")
    return _assembler(rng, n, "N1", f"{un} {objet} est {coupe} en {parts} parts égales. {nom} en prend {k}. Quelle fraction {du} {objet} a été prise ?",
                      f"{k}/{parts}", {f"{parts}/{k}": "M4", f"{parts - k}/{parts}": "M7", f"{k}/{parts - k}": "M3"}, [f"{k}/{parts + 1}"])


def q_N2(rng, n):
    a, b = rng.randint(1, 8), rng.randint(9, 12)
    return _assembler(rng, n, "N2", f"Dans la fraction {a}/{b}, quel est le dénominateur ?", str(b), {str(a): "M4"}, [str(a + b), str(b - a)])


def q_N3(rng, n):
    d = rng.randint(5, 12)
    nums = rng.sample(range(1, d), 4)
    plus = max(nums)
    return _assembler(rng, n, "N3", "Quelle est la plus grande fraction ?", f"{plus}/{d}", {}, [f"{x}/{d}" for x in nums if x != plus])


def q_N4(rng, n):
    dens = rng.sample(range(2, 11), 4)
    if rng.random() < 0.5:
        bonne = min(dens)
        texte = "Quelle est la plus grande fraction ?"
    else:
        bonne = max(dens)
        texte = "Quelle est la plus petite fraction ?"
    return _assembler(rng, n, "N4", texte, f"1/{bonne}", {f"1/{x}": "M1" for x in dens if x != bonne}, [])


def q_N5(rng, n):
    b = rng.randint(2, 6)
    a = rng.randint(1, b - 1)
    while math.gcd(a, b) != 1:
        a = rng.randint(1, b - 1)
    k = rng.randint(2, 4)
    bonne = a * k
    additif = a + (b * k - b)  # meme ecart en haut qu'en bas : erreur M5
    return _assembler(rng, n, "N5", f"Complète : {a}/{b} = ?/{b * k}", str(bonne), {str(additif): "M5"}, [str(a), str(b * k - a)])


def q_N6(rng, n):
    b = rng.randint(3, 7)
    a = rng.randint(1, b - 1)
    while math.gcd(a, b) != 1:
        a = rng.randint(1, b - 1)
    g = rng.randint(2, 4)
    return _assembler(rng, n, "N6", f"Quelle est la forme simplifiée de {a * g}/{b * g} ?", f"{a}/{b}", {f"{b}/{a}": "M4"},
                      [f"{a * g}/{b}", f"{a}/{b * g}"])


def q_N7(rng, n):
    d = rng.randint(2, 5)
    k = rng.randint(1, d - 1)
    q = d * rng.randint(2, 6)
    objet = rng.choice(["mangues", "billes", "élèves", "oranges", "cahiers"])
    bonne = q // d * k
    return _assembler(rng, n, "N7", f"Combien font {k}/{d} de {q} {objet} ?", str(bonne),
                      {str(q * d): "M8", str(q - bonne): "M7" if q - bonne != bonne else None}, [str(q // d), str(q + k)])


def q_N8(rng, n):
    d = rng.randint(5, 11)
    a = rng.randint(1, d // 2)
    b = rng.randint(1, d - a - 1)
    return _assembler(rng, n, "N8", f"{a}/{d} + {b}/{d} = ?", f"{a + b}/{d}", {f"{a + b}/{d * 2}": "M2"}, [f"{a * b}/{d}", f"{a + b}/{d * d}"])


def q_N9(rng, n):
    b = rng.choice([2, 3, 4, 5])
    k = rng.choice([2, 3])
    d = b * k
    a, c = 1, rng.randint(1, d - k - 1)
    juste = Fraction(a, b) + Fraction(c, d)
    if juste >= 1:
        return q_N9(rng, n)
    return _assembler(rng, n, "N9", f"{a}/{b} + {c}/{d} = ?", fr(juste), {f"{a + c}/{b + d}": "M2"}, [f"{a + c}/{d}", f"{a * c}/{b * d}"])


def q_N10(rng, n):
    f = rng.choice([Fraction(1, 2), Fraction(1, 4), Fraction(3, 4), Fraction(1, 5), Fraction(2, 5), Fraction(3, 10), Fraction(7, 10), Fraction(3, 5)])
    colle = f"{f.numerator},{f.denominator}"
    return _assembler(rng, n, "N10", f"{fr(f)} s'écrit aussi :", dec(f), {colle: "M6", f"{f.denominator},{f.numerator}": "M4"}, [dec(f / 10)])


GENERATEURS = {f"N{i}": globals()[f"q_N{i}"] for i in range(1, 11)}



def composer(ev: dict, bilan: dict, nb_questions: int = 20, graine: int = 1) -> tuple[dict, dict]:
    """Repartit les questions selon les lacunes de la classe. Renvoie l'evaluation et l'explication du choix."""
    import banque as B
    rng = random.Random(graine)
    notions = ev["notions"]
    gen = B.generateurs(ev)
    fragiles, causes = Counter(), Counter()
    for e in bilan["eleves"]:
        d = D.diagnostiquer(ev, [x["reponse"] for x in e["details"]])
        for n, m in d["maitrise"].items():
            if m["etat"] != "acquise":
                fragiles[n] += 1
        if d["cause"]:
            causes[d["cause"]["notion"]] += 1
    nb_eleves = max(1, len(bilan["eleves"]))
    # Poids : eleves pour qui la notion est la cause (compte double) + eleves pour qui elle est fragile.
    poids = {n: 2 * causes[n] + fragiles[n] for n in notions}
    if sum(poids.values()) == 0:
        poids = {n: 1 for n in notions}
    # Au moins une question par notion travaillee, le reste au prorata.
    retenues = [n for n in notions if poids[n] > 0 and n in gen] or list(gen)
    repartition = {n: 1 for n in retenues}
    reste = nb_questions - len(retenues)
    total = sum(poids[n] for n in retenues)
    parts = {n: reste * poids[n] / total for n in retenues}
    for n in retenues:
        repartition[n] += int(parts[n])
    manque = nb_questions - sum(repartition.values())
    for n in sorted(retenues, key=lambda x: -(parts[x] - int(parts[x])))[:manque]:
        repartition[n] += 1
    questions = []
    # Ordre du controle : des notions de base vers les plus avancees.
    def profondeur(x):
        p = notions[x]["prerequis"]
        return 0 if not p else 1 + max(profondeur(y) for y in p)
    for n in sorted(repartition, key=lambda x: (profondeur(x), x)):
        textes = set()
        for _ in range(repartition[n]):
            for _essai in range(20):
                q = gen[n](rng, len(questions) + 1)
                # Meme texte ET memes reponses = meme question : on en tire une autre.
                cle = (q["texte"], tuple(sorted(q["options"])))
                if cle not in textes:
                    break
            textes.add(cle)
            questions.append(q)
    nouveau = {"id": ev["id"].rsplit("-", 1)[0] + "-" + f"{int(ev['id'].rsplit('-', 1)[1]) + 1:02d}" if ev["id"][-2:].isdigit() else ev["id"] + "-suite",
               "titre": ev["titre"] + " (suite)", "niveau": ev["niveau"], "notions": notions, "erreurs": ev["erreurs"], "questions": questions,
               "genere_depuis": ev["id"]}
    if ev.get("type") == "manuscrit":  # son devoir s'écrit sur une copie : le suivant aussi
        nouveau["type"], nouveau["base"] = "manuscrit", ev.get("base", "")
    pourquoi = {"eleves": nb_eleves,
                "notions": [{"notion": notions[n]["nom"], "questions": repartition[n],
                             "eleves_pour_qui_c_est_la_cause": causes[n], "eleves_fragiles": fragiles[n]}
                            for n in sorted(repartition, key=lambda x: -repartition[x])]}
    return nouveau, pourquoi


def reponse_libre(texte: str) -> bool:
    """Vrai si l'énoncé se suffit à lui-même (« Complète », « Combien font… », un calcul), sans liste de choix."""
    if re.search(r"[Qq]uelle fraction|quel est le (dénominateur|numérateur)", texte):
        return True
    return bool(re.search(r"Complète|Combien|implifi|décima|\d/\d+ [+−-] \d|[Dd]évelopper|[Dd]ériv|[Rr]ésoudre|[Ff]actoriser", texte)) and "uel" not in texte[:6]


def imprimer_sujet(ev: dict, chemin: Path) -> None:
    """Le sujet a distribuer (les reponses se noircissent sur la feuille-reponse habituelle)."""
    from PIL import Image, ImageDraw
    import feuille as F
    s = 2
    pages, y = [], None
    gros, moyen, petit = F._police(30 * s), F._police(20 * s), F._police(17 * s)

    def nouvelle():
        img = Image.new("L", (1000 * s, 1414 * s), 255)
        return img, ImageDraw.Draw(img)
    img, d = nouvelle()
    d.text((70 * s, 60 * s), ev["titre"], font=gros, fill=0)
    libre = ev.get("type") == "manuscrit"
    d.text((70 * s, 110 * s), "Réponds sur ta copie. Écris le numéro de chaque question, puis ta réponse." if libre
           else "Réponds sur la feuille-réponse en noircissant A, B, C ou D.", font=petit, fill=0)
    y = 160
    for q in ev["questions"]:
        hauteur = 30 + 26 * 2 + 20
        if y + hauteur > 1360:
            pages.append(img)
            img, d = nouvelle()
            y = 60
        # Énoncés et choix avec leurs formules (FORMULES.md) : exposants, fractions, racines dessinés, pas « e^u ».
        y = FO.dessiner(d, 70 * s, y * s, f"{q['n']}. {q['texte']}", F._police, 20 * s, 860 * s, 0) / s + 4
        ligne = "     ".join(f"{l})  {o}" for l, o in zip("ABCD", q["options"]))
        if libre:
            if reponse_libre(q["texte"]):
                y += 18
                continue
            ligne = "Choisis parmi :  " + "  ;  ".join(q["options"])
        y = FO.dessiner(d, 100 * s, y * s, ligne, F._police, 17 * s, 830 * s, 0) / s + 18
    pages.append(img)
    if libre:  # le corrigé, pour le professeur
        img, d = nouvelle()
        d.text((70 * s, 60 * s), "Corrigé (pour le professeur)", font=gros, fill=0)
        y = 120
        for q in ev["questions"]:
            if y > 1340:
                pages.append(img)
                img, d = nouvelle()
                y = 60
            y = FO.dessiner(d, 70 * s, y * s, f"{q['n']}. {q['options']['ABCD'.index(q['bonne'])]}", F._police, 18 * s, 860 * s, 0) / s + 6
        pages.append(img)
    pages[0].save(chemin, save_all=True, append_images=pages[1:], resolution=200.0)


def main() -> None:
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--evaluation")
    p.add_argument("--resultats")
    p.add_argument("--sortie", required=True)
    p.add_argument("--rendre", action="store_true", help="refaire seulement le sujet PDF depuis --sortie (modifié par le professeur)")
    p.add_argument("--questions", type=int, default=20)
    p.add_argument("--graine", type=int, default=1)
    a = p.parse_args()
    if a.rendre:
        sortie = Path(a.sortie)
        imprimer_sujet(json.loads(sortie.read_text(encoding="utf-8")), sortie.with_suffix(".sujet.pdf"))
        print(f"Sujet refait -> {sortie.with_suffix('.sujet.pdf')}")
        return
    if not a.evaluation or not a.resultats:
        p.error("--evaluation et --resultats sont demandés (ou --rendre)")
    ev = json.loads(Path(a.evaluation).read_text(encoding="utf-8"))
    bilan = json.loads(Path(a.resultats).read_text(encoding="utf-8"))
    nouveau, pourquoi = composer(ev, bilan, a.questions, a.graine)
    sortie = Path(a.sortie)
    sortie.write_text(json.dumps(nouveau, ensure_ascii=False, indent=2), encoding="utf-8")
    imprimer_sujet(nouveau, sortie.with_suffix(".sujet.pdf"))
    sortie.with_suffix(".pourquoi.json").write_text(json.dumps(pourquoi, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"Controle {nouveau['id']} : {len(nouveau['questions'])} questions -> {sortie}")
    for x in pourquoi["notions"]:
        print(f"  {x['questions']} question(s) : {x['notion']} (cause pour {x['eleves_pour_qui_c_est_la_cause']} eleve(s), fragile pour {x['eleves_fragiles']})")


if __name__ == "__main__":
    main()
