"""Fabriquer des questions pour n'importe quel sujet, sans code écrit pour une matière.

Deux sources, dans cet ordre :
1. un fabricant dédié, quand le sujet en a un (fractions de 6e : prochain_controle.GENERATEURS,
   qui invente des nombres nouveaux et calcule la réponse) ;
2. sinon, la **banque du sujet** : les questions du sujet lui-même (evaluations/<id>.json), qui ont été
   écrites et vérifiées avec le sujet. Chaque tirage en fait une variante : les réponses sont mélangées,
   la bonne lettre et les pièges (idées fausses) suivent. La justesse est donc celle du sujet.

Limite honnête : avec la banque, les énoncés ne changent pas (seulement l'ordre des réponses et la forme
de l'exercice : vrai ou faux, A/B/C, relier). Le professeur les modifie dans l'éditeur de Dabord.

Le fichier de rattrapages (ressources/*.json) qui va avec un sujet est aussi trouvé ici : par le champ
« ressources » du sujet s'il existe, sinon par les noms des notions.
"""
from __future__ import annotations

import json
import random
from pathlib import Path

RACINE = Path(__file__).resolve().parent
LETTRES = "ABCD"


def fabricant_dedie(ev: dict) -> bool:
    return str(ev.get("base") or ev.get("id", "")).startswith("fractions-")


def variante(q: dict, rng: random.Random, n: int) -> dict:
    """La même question, réponses mélangées ; la bonne lettre et les pièges suivent leur réponse."""
    ordre = list(range(len(q["options"])))
    rng.shuffle(ordre)
    options = [q["options"][i] for i in ordre]
    ancienne = {LETTRES[i]: LETTRES[k] for k, i in enumerate(ordre)}  # lettre d'avant -> lettre d'après
    return {"n": n, "notion": q["notion"], "texte": q["texte"], "options": options,
            "bonne": ancienne[q["bonne"]],
            "pieges": {ancienne[l]: code for l, code in q.get("pieges", {}).items() if l in ancienne}}


def depuis_banque(ev: dict) -> dict:
    """notion -> fabricant(rng, n), pour chaque notion qui a au moins une question dans le sujet."""
    banque: dict[str, list[dict]] = {}
    for q in ev.get("questions", []):
        if q.get("options") and q.get("bonne") in LETTRES[:len(q["options"])]:
            banque.setdefault(q["notion"], []).append(q)

    def fabricant(questions: list[dict]):
        return lambda rng, n: variante(rng.choice(questions), rng, n)
    return {n: fabricant(qs) for n, qs in banque.items()}


def generateurs(ev: dict) -> dict:
    """Voir _generateurs. Un devoir du professeur (copies.py) prend les questions du sujet dont il suit les notions."""
    if ev.get("type") == "manuscrit":
        if not ev.get("base"):
            raise SystemExit("Pas encore de questions toutes prêtes pour cette matière : les notes, les causes et les conseils marchent, pas la fabrication d'exercices.")
        ev = json.loads((RACINE / "evaluations" / f"{ev['base']}.json").read_text(encoding="utf-8"))
    return _generateurs(ev)


def _generateurs(ev: dict) -> dict:
    """Les fabricants de questions de ce sujet : le fabricant dédié s'il existe, sinon la banque du sujet."""
    if fabricant_dedie(ev):
        import prochain_controle as P
        return P.GENERATEURS
    return depuis_banque(ev)


def ressources_pour(ev: dict) -> Path:
    """Le fichier de rattrapages du sujet : champ « ressources », sinon celui dont les titres citent le plus de notions."""
    dossier = RACINE / "ressources"
    if ev.get("ressources"):
        return dossier / ev["ressources"]
    meilleur, score = dossier / "fractions.json", -1
    noms = [v["nom"].lower() for v in ev.get("notions", {}).values()]
    for f in sorted(dossier.glob("*.json")):
        try:
            r = json.loads(f.read_text(encoding="utf-8"))
        except (OSError, ValueError):
            continue
        if not isinstance(r, dict) or not isinstance(r.get("notions"), dict):
            continue
        titres = " ".join(str(v.get("titre", "")).lower() for v in r["notions"].values() if isinstance(v, dict))
        s = sum(1 for nom in noms if nom in titres)
        if s > score:
            meilleur, score = f, s
    return meilleur
