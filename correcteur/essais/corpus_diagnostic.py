"""Jeu d'essai commun du diagnostic : des copies, et ce que le diagnostic du PC (diagnostic.py) en conclut.

Sert à vérifier qu'une autre version du diagnostic (l'application mobile, en TypeScript) donne
exactement la même chose : même cause, même certitude, même état de chaque notion.
Données synthétiques : élèves fabriqués par programme (graine fixe), pas de vrais élèves.

Utilisation :
  ..\\.venv\\Scripts\\python essais\\corpus_diagnostic.py            # fabrique essais/diagnostic-corpus.json
  ..\\.venv\\Scripts\\python essais\\corpus_diagnostic.py --verifier # relit le fichier avec diagnostic.py
"""
from __future__ import annotations

import argparse
import json
import math
import random
import sys
from pathlib import Path

ICI = Path(__file__).resolve().parent
RACINE = ICI.parent
sys.path.insert(0, str(RACINE))
import diagnostic as D  # noqa: E402

SORTIE = ICI / "diagnostic-corpus.json"
SUJETS = ["fractions-6e-01", "analyse-tle-01"]
PAR_SUJET = 120
TOLERANCE = 1e-6


def posterieurs(ev: dict, reponses: list) -> dict[str, float]:
    """Probabilité de chaque hypothèse, sans arrondi (même calcul que diagnostic.diagnostiquer)."""
    notions = ev["notions"]
    hyp = {"aucune": set()} | {k: D._dependants(notions, k) for k in notions}
    nb = len(notions)
    lp = {h: math.log(D.P_SANS_LACUNE if h == "aucune" else (1 - D.P_SANS_LACUNE) / nb) + D._log_vraisemblance(ev, reponses, f)
          for h, f in hyp.items()}
    m = max(lp.values())
    w = {h: math.exp(v - m) for h, v in lp.items()}
    s = sum(w.values())
    return {h: v / s for h, v in w.items()}


def copies(ev: dict, rng: random.Random) -> list[tuple[str, list]]:
    """Cas limites d'abord, puis des élèves simulés avec une lacune (ou aucune)."""
    qs = ev["questions"]
    lettres = lambda q: "ABCD"[:len(q["options"])]
    faux = lambda q: next(l for l in lettres(q) if l != q["bonne"])
    l = [("tout juste", [q["bonne"] for q in qs]),
         ("tout vide", [None for _ in qs]),
         ("tout faux", [faux(q) for q in qs]),
         ("piège choisi partout où il existe", [next(iter(q["pieges"]), faux(q)) if q["pieges"] else q["bonne"] for q in qs])]
    notions = ev["notions"]
    for k in notions:  # pour chaque notion : tout faux sur elle et ce qui en dépend, juste ailleurs
        fr = D._dependants(notions, k)
        l.append((f"lacune nette {k}", [faux(q) if q["notion"] in fr else q["bonne"] for q in qs]))
    hyp = ["aucune"] + list(notions)
    while len(l) < PAR_SUJET:
        h = rng.choice(hyp)
        fr = set() if h == "aucune" else D._dependants(notions, h)
        rep = []
        for q in qs:
            if rng.random() < 0.06:
                rep.append(None)
            elif rng.random() < (D.JUSTE_SI_FRAGILE if q["notion"] in fr else D.JUSTE_SI_SOLIDE):
                rep.append(q["bonne"])
            else:
                rep.append(rng.choice([x for x in lettres(q) if x != q["bonne"]]))
        l.append((f"simulé, lacune tirée : {h}", rep))
    return l


def attendu(ev: dict, rep: list) -> dict:
    d = D.diagnostiquer(ev, rep)
    c = d["cause"]
    return {"cause": c["notion"] if c else None,
            "certitude": c["certitude"] if c else None,
            "certaine": c["certaine"] if c else None,
            "posterieurs": {h: round(p, 9) for h, p in posterieurs(ev, rep).items()},
            "maitrise": {n: {"probabilite": m["probabilite"], "etat": m["etat"]} for n, m in d["maitrise"].items()},
            "erreurs": d["erreurs"],
            "a_travailler": d["a_travailler"]}


def fabriquer() -> dict:
    rng = random.Random(2026)
    cas = []
    for s in SUJETS:
        ev = json.loads((RACINE / "evaluations" / f"{s}.json").read_text(encoding="utf-8"))
        for i, (quoi, rep) in enumerate(copies(ev, rng), 1):
            cas.append({"id": f"{s}/{i:03d}", "evaluation": s, "quoi": quoi,
                        "reponses": "".join(r or "-" for r in rep), "attendu": attendu(ev, rep)})
    return {
        "_lisez_moi": ("Jeu d'essai commun du diagnostic (données synthétiques). Pour chaque copie : les réponses "
                       "(une lettre par question, « - » = vide) et ce que diagnostic.py en conclut. Une autre version du "
                       "diagnostic doit redonner la même cause, la même certitude (arrondie à 2 chiffres), le même état "
                       "de chaque notion, et les mêmes probabilités d'hypothèses à 1e-6 près. Refaire : "
                       "python essais/corpus_diagnostic.py ; vérifier : --verifier."),
        "constantes": {"JUSTE_SI_SOLIDE": D.JUSTE_SI_SOLIDE, "JUSTE_SI_FRAGILE": D.JUSTE_SI_FRAGILE,
                       "P_SANS_LACUNE": D.P_SANS_LACUNE, "VIDE_POIDS": D.VIDE_POIDS, "SEUIL_CAUSE": D.SEUIL_CAUSE,
                       "SEUIL_ACQUISE": 0.7, "SEUIL_NON_ACQUISE": 0.3},
        "regles": ["Hypothèses : « aucune » (a priori P_SANS_LACUNE) et une par notion k (a priori (1 − P_SANS_LACUNE) / nombre de notions) ; "
                   "sous l'hypothèse k, k et toutes les notions qui en dépendent (directement ou non) sont fragiles.",
                   "Question sur une notion fragile : juste avec la probabilité JUSTE_SI_FRAGILE, sinon JUSTE_SI_SOLIDE. "
                   "Réponse juste : log(p) ; fausse : log(1 − p) ; vide : VIDE_POIDS × log(1 − p).",
                   "Cause = hypothèse la plus probable (aucune cause si c'est « aucune ») ; certaine si sa probabilité ≥ SEUIL_CAUSE.",
                   "Maîtrise d'une notion = somme des probabilités des hypothèses où elle n'est pas fragile ; "
                   "acquise si ≥ 0,7, non acquise si ≤ 0,3, sinon incertaine.",
                   "Erreurs : pour chaque réponse fausse non vide dont la lettre est un piège, le code de l'idée fausse et le numéro de la question.",
                   "À travailler : les notions non acquises, triées par profondeur dans le graphe puis par identifiant.",
                   "Arrondis à 2 chiffres : round() de Python. Comparer d'abord « posterieurs » (non arrondis, 1e-6 près) ; "
                   "un écart de 0,01 sur une valeur arrondie, quand « posterieurs » concorde, vient seulement de l'arrondi."],
        "sujets": {s: f"correcteur/evaluations/{s}.json" for s in SUJETS},
        "cas": cas}


def verifier() -> int:
    corpus = json.loads(SORTIE.read_text(encoding="utf-8"))
    sujets = {s: json.loads((RACINE / "evaluations" / f"{s}.json").read_text(encoding="utf-8")) for s in corpus["sujets"]}
    fautes = 0
    for c in corpus["cas"]:
        ev = sujets[c["evaluation"]]
        rep = [None if x == "-" else x for x in c["reponses"]]
        a, b = c["attendu"], attendu(ev, rep)
        ok = (a["cause"] == b["cause"] and a["certitude"] == b["certitude"] and a["certaine"] == b["certaine"]
              and a["maitrise"] == b["maitrise"] and a["erreurs"] == b["erreurs"] and a["a_travailler"] == b["a_travailler"]
              and all(abs(a["posterieurs"][h] - b["posterieurs"][h]) <= TOLERANCE for h in a["posterieurs"]))
        if not ok:
            fautes += 1
            print("DIFFÉRENT :", c["id"], c["quoi"])
    causes = sum(1 for c in corpus["cas"] if c["attendu"]["cause"])
    incertaines = sum(1 for c in corpus["cas"] if c["attendu"]["cause"] and not c["attendu"]["certaine"])
    print(f"{len(corpus['cas'])} copies relues, {fautes} différence(s) ; {causes} avec une cause, dont {incertaines} « piste à vérifier ».")
    return fautes


def main() -> None:
    p = argparse.ArgumentParser()
    p.add_argument("--verifier", action="store_true")
    a = p.parse_args()
    if a.verifier:
        sys.exit(1 if verifier() else 0)
    SORTIE.write_text(json.dumps(fabriquer(), ensure_ascii=False, indent=1), encoding="utf-8", newline="\n")
    print("Jeu d'essai ->", SORTIE)


if __name__ == "__main__":
    main()
