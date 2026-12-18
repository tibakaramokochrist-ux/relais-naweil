"""Le professeur modifie ou invalide la cause trouvée par l'IA pour un élève.

La décision est gardée dans avis-professeur.json (à côté de resultats.json), avec la
cause que l'IA proposait : on peut toujours voir qui a décidé quoi. Le paquet de
l'élève est refait aussitôt, et son programme de la semaine suit le choix du professeur.

  avis.py --dossier resultats/demo-6eB --liste                 # les causes possibles
  avis.py --dossier resultats/demo-6eB --eleve 07 --cause N3   # autre cause
  avis.py --dossier resultats/demo-6eB --eleve 07 --cause aucune --remarque "a juste mal lu"
  avis.py --dossier resultats/demo-6eB --eleve 07 --annuler    # revenir à l'IA
"""
from __future__ import annotations

import argparse
import datetime as dt
import json
import sys
from pathlib import Path

import banque as B
import paquet as P
from scanner import ecrire_sur

ICI = Path(__file__).resolve().parent


def charger(dossier: Path) -> tuple[dict, dict, dict]:
    bilan = json.loads((dossier / "resultats.json").read_text(encoding="utf-8"))
    ev_id = bilan.get("evaluation") or bilan.get("evaluation_id")
    if isinstance(ev_id, dict):
        ev_id = ev_id.get("id")
    if not ev_id:  # sinon, le nom de l'évaluation est dans un paquet déjà fait
        un = next(iter(sorted((dossier / "paquets").glob("*.relais.json"))), None)
        ev_id = json.loads(un.read_text(encoding="utf-8"))["evaluation"]["id"] if un else None
    if not ev_id:
        sys.exit("Évaluation introuvable : préparez d'abord les paquets.")
    ev = json.loads((ICI / "evaluations" / f"{ev_id}.json").read_text(encoding="utf-8"))
    f = dossier / P.AVIS
    avis = json.loads(f.read_text(encoding="utf-8")) if f.exists() else {}
    return bilan, ev, avis


def refaire_paquet(dossier: Path, bilan: dict, ev: dict, avis: dict, eleve: str) -> dict:
    res = next((r for r in bilan["eleves"] if str(r["numero"]) == eleve), None)
    if res is None:
        sys.exit(f"Élève {eleve} absent de resultats.json.")
    ancien = dossier / "paquets" / f"{eleve}.relais.json"
    classe, jour, a = "", dt.date.today(), {}
    if ancien.exists():  # garder la classe et la date du paquet d'origine
        a = json.loads(ancien.read_text(encoding="utf-8"))
        classe, jour = a.get("classe", ""), dt.date.fromisoformat(a["evaluation"]["date"])
    ress = json.loads(B.ressources_pour(ev).read_text(encoding="utf-8"))
    langue = None
    if ancien.exists() and a.get("langue_eleve"):  # garder la langue du paquet d'origine
        langue = next((l for f in (ICI / "ressources" / "langues").glob("*.json")
                       if (l := json.loads(f.read_text(encoding="utf-8")))["langue"] == a["langue_eleve"]["langue"]), None)
    paq = P.fabriquer(ev, res, classe, jour, ress, avis.get(eleve), langue)
    (dossier / "paquets").mkdir(exist_ok=True)
    ecrire_sur(ancien, json.dumps(paq, ensure_ascii=False, separators=(",", ":")))
    return paq


def main() -> None:
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--dossier", required=True)
    p.add_argument("--liste", action="store_true")
    p.add_argument("--eleve")
    p.add_argument("--cause", help="identifiant de notion, ou « aucune »")
    p.add_argument("--remarque", default="")
    p.add_argument("--annuler", action="store_true")
    a = p.parse_args()
    dossier = Path(a.dossier)
    bilan, ev, avis = charger(dossier)
    if a.liste:
        for n, info in ev["notions"].items():
            print(f"{n}\t{info['nom']} ({info['classe']})")
        return
    if not a.eleve or (a.cause is None and not a.annuler):
        sys.exit("Il faut --eleve, et --cause ou --annuler.")
    eleve = a.eleve
    if a.annuler:
        avis.pop(eleve, None)
    else:
        cause = None if a.cause.lower() == "aucune" else a.cause
        if cause is not None and cause not in ev["notions"]:
            sys.exit(f"Notion inconnue : {cause}. Voir --liste.")
        avis[eleve] = {"cause": cause, "remarque": a.remarque, "date": dt.datetime.now().isoformat(timespec="minutes")}
    ecrire_sur(dossier / P.AVIS, json.dumps(avis, ensure_ascii=False, indent=1))
    paq = refaire_paquet(dossier, bilan, ev, avis, eleve)
    c = paq["cause"]
    print(f"Élève {eleve} : " + ("aucune lacune retenue" if c is None else f"cause « {c['nom']} »")
          + (" (choix du professeur)" if eleve in avis else " (proposée par l'IA)"))


if __name__ == "__main__":
    main()
