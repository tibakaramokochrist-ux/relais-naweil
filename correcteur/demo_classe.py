"""Fabrique une classe de démonstration d'élèves INVENTÉS, pour n'importe quel sujet.

Sans caméra : chaque élève virtuel reçoit une vraie lacune tirée au hasard (ou aucune),
puis répond au sujet comme dans l'essai 3 :
- notion solide : juste 90 % du temps ;
- notion fragile (la lacune et tout ce qui en dépend) : juste 25 % du temps, et quand il se
  trompe, il tombe le plus souvent dans le piège qui correspond à son idée fausse.
Ensuite tout passe par le vrai programme : correction (scanner.corriger), diagnostic,
paquets pour Dabord (avec la langue de l'élève) et fiches papier.

Ce sont des données SYNTHÉTIQUES : le fichier verite.json garde la vraie lacune de chaque
élève, pour mesurer si le diagnostic la retrouve. Ce n'est pas un essai avec de vrais élèves.

Utilisation :
  python demo_classe.py --evaluation evaluations/analyse-tle-01.json \\
      --ressources ressources/terminale-analyse.json --classe "Tle D" --dossier resultats/demo-TleD
"""
from __future__ import annotations

import argparse
import datetime as dt
import json
import random
from pathlib import Path

import diagnostic as D
import paquet as P
from scanner import corriger, ecrire_sur

RACINE = Path(__file__).resolve().parent


def repondre(ev: dict, lacune: str | None, rng: random.Random, solide: float = 0.90, fragile: float = 0.25) -> list[str | None]:
    fragiles = D._dependants(ev["notions"], lacune) if lacune else set()
    reps = []
    for q in ev["questions"]:
        if rng.random() < 0.03:
            reps.append(None)  # une question laissée vide de temps en temps
            continue
        if rng.random() < (fragile if q["notion"] in fragiles else solide):
            reps.append(q["bonne"])
        else:
            pieges = list(q["pieges"])
            autres = [o for o in "ABCD" if o != q["bonne"]]
            reps.append(rng.choice(pieges) if pieges and rng.random() < 0.8 else rng.choice(autres))
    return reps


def fabriquer(ev: dict, ress: dict, classe: str, dossier: Path, nb: int, graine: int, jour: dt.date, langue: str) -> dict:
    rng = random.Random(graine)
    dossier.mkdir(parents=True, exist_ok=True)
    (dossier / "paquets").mkdir(exist_ok=True)
    notions = list(ev["notions"])
    verite, eleves = {}, []
    for i in range(1, nb + 1):
        numero = f"{i:03d}"
        lacune = None if rng.random() < 0.25 else rng.choice(notions)
        reps = repondre(ev, lacune, rng)
        # Quelques réponses « peu lisibles », comme le signalerait la caméra : le professeur les vérifie.
        douteuses = [q["n"] for q in ev["questions"] if rng.random() < 0.01]
        eleves.append(corriger(ev, numero, reps, douteuses))
        verite[numero] = lacune
    bilan = {"evaluation": ev["id"], "nb_copies": nb, "durees_validation_s": {}, "eleves": eleves,
             "source": "SYNTHÉTIQUE : élèves inventés par demo_classe.py, sans caméra"}
    ecrire_sur(dossier / "resultats.json", json.dumps(bilan, ensure_ascii=False, indent=2))
    ecrire_sur(dossier / "verite.json", json.dumps({"_": "Vraie lacune de chaque élève inventé (null : aucune).", "lacunes": verite}, ensure_ascii=False, indent=2))

    lg = P.charger_langue("" if langue == "aucune" else langue)
    paquets = [P.fabriquer(ev, e, classe, jour, ress, langue=lg) for e in eleves]
    for p in paquets:
        ecrire_sur(dossier / "paquets" / f"{p['eleve']}.relais.json", json.dumps(p, ensure_ascii=False, separators=(",", ":")))
    P.imprimer_fiches(paquets, dossier / "fiches-papier.pdf")

    # Le diagnostic retrouve-t-il la vraie lacune ? (seulement possible parce que les élèves sont inventés)
    avec = [p for p in paquets if verite[p["eleve"]]]
    trouvees = sum(1 for p in avec if p["cause"] and p["cause"]["notion"] == verite[p["eleve"]])
    return {"eleves": nb, "avec_lacune": len(avec), "cause_retrouvee": trouvees,
            "note_moyenne": round(sum(e["note"] for e in eleves) / nb, 1), "sur": len(ev["questions"])}


def main() -> None:
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--evaluation", required=True)
    p.add_argument("--ressources", required=True)
    p.add_argument("--classe", required=True)
    p.add_argument("--dossier", required=True)
    p.add_argument("--eleves", type=int, default=40)
    p.add_argument("--graine", type=int, default=1)
    p.add_argument("--jour", default=dt.date.today().isoformat(), help="date du contrôle (aaaa-mm-jj)")
    p.add_argument("--langue", default="dioula", help="langue de l'élève, ou « aucune »")
    a = p.parse_args()
    ev = json.loads(Path(a.evaluation).read_text(encoding="utf-8"))
    ress = json.loads(Path(a.ressources).read_text(encoding="utf-8"))
    r = fabriquer(ev, ress, a.classe, Path(a.dossier), a.eleves, a.graine, dt.date.fromisoformat(a.jour), a.langue)
    print(f"{r['eleves']} élèves inventés, note moyenne {r['note_moyenne']}/{r['sur']}.")
    print(f"Vraie lacune retrouvée par le diagnostic : {r['cause_retrouvee']} sur {r['avec_lacune']} (données synthétiques).")


if __name__ == "__main__":
    main()
