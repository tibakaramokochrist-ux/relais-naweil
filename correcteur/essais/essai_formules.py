"""Essai des formules : le jeu d'essai commun (formules-corpus.json), et le contrôle de tout le contenu réel."""
from __future__ import annotations

import json
import sys
from pathlib import Path

ICI = Path(__file__).resolve().parent
sys.path.insert(0, str(ICI.parent))
import formules as FO  # noqa: E402


def main() -> int:
    c = json.loads((ICI / "formules-corpus.json").read_text(encoding="utf-8"))
    rates = 0
    for v in c["valides"]:
        s, l = FO.structure(v["texte"]), FO.lineaire(v["texte"])
        if s != v["structure"] or l != v["lineaire"]:
            rates += 1
            print(f"ECHEC {v['matiere']} : {v['texte']!r}\n   structure {s!r} (attendu {v['structure']!r})\n   lineaire  {l!r} (attendu {v['lineaire']!r})")
    for r in c["refuses"]:
        e = FO.erreur(r["texte"])
        if not e or r["erreur"] not in e:
            rates += 1
            print(f"ECHEC refus : {r['texte']!r} -> {e!r} (attendu « {r['erreur']} »)")
    # Tout le contenu réel du projet doit passer le contrôle.
    racine = ICI.parent
    fichiers = sorted(racine.glob("evaluations/*.json")) + sorted(racine.glob("ressources/*.json")) + sorted(racine.glob("ressources/langues/*.json"))
    for f in fichiers:
        if f.name.endswith(".pourquoi.json"):
            continue
        fautes = FO.verifier(json.loads(f.read_text(encoding="utf-8")), f.name)
        for x in fautes:
            rates += 1
            print("ECHEC contenu " + x)
    n = len(c["valides"]) + len(c["refuses"]) + len(fichiers)
    print(f"{n} essais (dont {len(fichiers)} fichiers de contenu), {rates} échec(s)")
    return 1 if rates else 0


if __name__ == "__main__":
    sys.exit(main())
