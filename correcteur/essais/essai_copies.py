"""Essai 8 : la correction des copies écrites à la main (copies.py). DONNÉES SYNTHÉTIQUES.

Partie A, sans IA (quelques secondes) : on reprend les textes que trois IA ont VRAIMENT lus à l'essai 5
(72 copies x modèle, scan et photo) et on regarde si copies.py retrouve la réponse que l'élève a écrite,
et si ce qu'il se trompe à lire est signalé. Plus des écritures difficiles, tapées à la main.

Partie C, avec l'IA (environ une minute par copie) : les images de fabriquer_copies.py, lues par le vrai programme.

Lancer : ..\\.venv\\Scripts\\python essais\\essai_copies.py [--ia <dossier des copies>]
"""
import json
import sys
from pathlib import Path

ICI = Path(__file__).resolve().parent
sys.path.insert(0, str(ICI.parent))
import copies as C  # noqa: E402
from essais_commun import DEVOIR  # noqa: E402


def devoir() -> dict:
    ev = {"id": "essai", "type": "manuscrit", "questions": []}
    for i, q in enumerate(DEVOIR, 1):
        ev["questions"].append({"n": i, **q})
        ev["questions"][-1]["pieges"] = C.pieges_connus(q, "fractions-6e-01")
    return ev


def partie_a() -> None:
    ev = devoir()
    essai5 = json.loads((ICI / "resultats_essai5_lecteur.json").read_text(encoding="utf-8"))
    for modele, v in essai5.items():
        nb = bon = muet = signale = 0
        for d in v["details"]:
            if d["type"] != "copie" or "erreur" in d:
                continue
            for r in C.analyser(ev, d["lu"]):
                vrai = d["reponses_lues"][r["repere"]]["vrai"]
                nb += 1
                signale += bool(r["doute"])
                if C.cle(r["lu"]) == C.cle(vrai):
                    bon += 1
                elif not r["doute"]:
                    muet += 1
                    print("   non signalée :", d["image"], r["repere"], "vrai", vrai, "lu", r["lu"], "|", r["passage"])
        print(f"{modele:24s} {bon}/{nb} réponses retrouvées, {signale} signalées, {muet} fausses non signalées")


def partie_b() -> None:
    ev = devoir()
    cas = [  # (texte lu, repère, réponse attendue ou None, doit être signalée ?)
        ("N° 12\nExercice 1\na) $\\frac{3}{4} + \\frac{1}{8} = \\frac{7}{8}$\nb) = 1/2", "1a", "7/8", False),
        ("Exercice 1\na) 3/4 + 1/8\n= 6/8 + 1/8\n= 7/8\nb) 2/3 - 1/6 = 1/2", "1b", "1/2", False),
        ("1) a) 3/4+1/8 = 4/12\nb) 1/3\n2) 12/18 = 6/9", "1a", "4/12", False),
        ("1) a) 3/4+1/8 = 4/12\nb) 1/3\n2) 12/18 = 6/9", "2", "6/9", True),
        ("Ex4 : 24 : 8 = 3\n3 x 3 = 9\nElle donne 9 mangues.", "4", "9", False),
        ("Exercice n°4\n24 : 8 = 3 et 3 × 3 = 9 elle en donne 9 et il reste 15", "4", "15", True),
        ("Exercice 3 : 3/10 < 2/5 < 1/2", "3", "3/10 ; 2/5 ; 1/2", False),
        ("Exercice 5\n3/4 = 0.75", "5", "0.75", False),
        ("Ex 2 : 12/18 = 2/3\nEx 2 : 6/9", "2", "6/9", True),
        ("Ex 1 a) 7/8", "2", None, True),
        ("5) ½", "5", "1/2", True),
        ("Q2. ~~6/9~~ 2/3", "2", "2/3", True),
    ]
    fautes = 0
    for texte, rep, attendu, doute in cas:
        r = next(x for x in C.analyser(ev, texte) if x["repere"] == rep)
        ok = (C.cle(r["lu"]) == C.cle(attendu or "")) and bool(r["doute"]) == doute
        fautes += not ok
        if not ok:
            print("   FAUTE", repr(texte), rep, "->", r)
    for rep, bonne, exacte, juste in [("6/9", "2/3", False, True), ("6/9", "2/3", True, False), ("0,75", "3/4", False, True), ("0,7", "3/4", False, False),
                                      ("x² + 6x + 9", "x^2+6x+9", False, True), ("Abidjan.", "abidjan", False, True), ("1.960", "1960|en 1960", False, False)]:
        _, j, certain = C.juger({"bonne": bonne, "exacte": exacte, "pieges": {}}, rep)
        if j != juste:
            fautes += 1
            print("   FAUTE jugement", rep, bonne, j)
    for t, n in [("N° 12\nEx 1", "012"), ("Élève n°007 6e B", "007"), ("Nom : Awa\nNuméro : 3", "003"), ("Exercice n° 4", None), ("Koné Awa 6e B", None)]:
        if C.numero_lu(t) != n:
            fautes += 1
            print("   FAUTE numéro", t, C.numero_lu(t))
    print(f"Écritures difficiles : {fautes} faute(s)")


def partie_c(dossier: Path) -> None:
    """Lecture réelle par l'IA, puis comparaison avec ce qui est écrit. Résultats : resultats_essai8_copies.json."""
    import tempfile
    ev = devoir()
    ev.update(titre="Essai", notions={q["notion"]: {} for q in DEVOIR}, erreurs={})
    verite = json.loads((dossier / "verite.json").read_text(encoding="utf-8"))
    nb = bon = signale = muet = numeros = 0
    details = []
    with tempfile.TemporaryDirectory() as t:
        C.lire(ev, C.lister(dossier), Path(t))
        copies = json.loads((Path(t) / "copies.json").read_text(encoding="utf-8"))["copies"]
    for c in copies:
        numeros += c["numero_lu"] and c["numero"] in verite
        vrai = verite.get(c["numero"], {})
        for r in c["reponses"]:
            ok = C.cle(r["lu"]) == C.cle(vrai.get(r["repere"], ""))
            nb, bon, signale = nb + 1, bon + ok, signale + bool(r["doute"])
            muet += not ok and not r["doute"]
            if not ok:
                print("   mal lue :", c["numero"], r["repere"], "vrai", vrai.get(r["repere"]), "lu", r["lu"], "| signalée :", bool(r["doute"]))
        details.append({"numero": c["numero"], "secondes": c["secondes"], "texte": c["texte"], "reponses": c["reponses"]})
    s = sorted(c["secondes"] for c in copies)
    res = {"donnees": "SYNTHÉTIQUES : polices manuscrites, pas de vraies copies", "modele": C.MODELE, "copies": len(copies), "numeros_lus": numeros, "reponses": nb,
           "bien_lues": bon, "signalees_au_professeur": signale, "mal_lues_sans_signal": muet, "secondes_mediane": s[len(s) // 2], "secondes_min_max": [s[0], s[-1]]}
    print(json.dumps(res, ensure_ascii=False))
    (ICI / "resultats_essai8_copies.json").write_text(json.dumps(res | {"details": details}, ensure_ascii=False, indent=1), encoding="utf-8")


if __name__ == "__main__":
    partie_a()
    partie_b()
    if "--ia" in sys.argv:
        partie_c(Path(sys.argv[sys.argv.index("--ia") + 1]))
