"""Diagnostic d'un eleve : ce qu'il maitrise, et la vraie cause de ses erreurs.

Methode : comparaison d'hypotheses (raisonnement bayesien sur le graphe des notions).

Les notions sont reliees par un graphe de prerequis, du CE2 a la 6e. Si une notion
n'est pas acquise, toutes celles qui en dependent deviennent fragiles. On compare
donc des hypotheses :
- H0 : "pas de lacune" ;
- Hk : "la lacune d'origine est la notion k" (k et tout ce qui en depend sont fragiles).
Pour chaque hypothese, on calcule la probabilite d'obtenir exactement les reponses
de l'eleve :
- notion solide : reponse juste 90 % du temps (on garde 10 % d'etourderie) ;
- notion fragile : reponse juste 25 % du temps (il devine parmi 4 choix).
L'hypothese la plus probable donne la cause, avec sa probabilite comme degre de
certitude. La maitrise de chaque notion se deduit de toutes les hypotheses.

Limite connue : on suppose une seule lacune d'origine. Deux lacunes independantes
seront vues comme la plus importante des deux ; l'enseignant voit aussi la liste
des notions fragiles.
"""
from __future__ import annotations

import math

JUSTE_SI_SOLIDE = 0.90
JUSTE_SI_FRAGILE = 0.25
P_SANS_LACUNE = 0.30   # probabilite a priori qu'un eleve n'ait aucune lacune
VIDE_POIDS = 0.6       # une question laissee vide compte un peu moins qu'une erreur
SEUIL_CAUSE = 0.5      # en dessous, la cause est jugee incertaine


def _dependants(notions: dict, k: str) -> set[str]:
    """k et toutes les notions qui en dependent, directement ou non."""
    res, change = {k}, True
    while change:
        change = False
        for n, info in notions.items():
            if n not in res and any(p in res for p in info["prerequis"]):
                res.add(n)
                change = True
    return res


def _log_vraisemblance(evaluation: dict, reponses: list, fragiles: set[str]) -> float:
    total = 0.0
    # Un devoir écrit n'a pas de choix A, B, C, D : deviner juste y est plus rare (le sujet donne alors sa valeur).
    si_fragile = evaluation.get("juste_si_fragile", JUSTE_SI_FRAGILE)
    for q, rep in zip(evaluation["questions"], reponses):
        p_juste = si_fragile if q["notion"] in fragiles else JUSTE_SI_SOLIDE
        if rep == q["bonne"]:
            total += math.log(p_juste)
        else:
            total += (VIDE_POIDS if rep is None else 1.0) * math.log(1 - p_juste)
    return total


def diagnostiquer(evaluation: dict, reponses: list, a_priori: dict | None = None) -> dict:
    """reponses : la lettre choisie pour chaque question (None = vide).
    a_priori : probabilites de depart de chaque hypothese (historique), facultatif."""
    notions = evaluation["notions"]
    hypotheses = {"aucune": set()} | {k: _dependants(notions, k) for k in notions}
    nb = len(notions)
    log_post = {}
    for h, fragiles in hypotheses.items():
        prior = (a_priori or {}).get(h, P_SANS_LACUNE if h == "aucune" else (1 - P_SANS_LACUNE) / nb)
        log_post[h] = math.log(prior) + _log_vraisemblance(evaluation, reponses, fragiles)
    m = max(log_post.values())
    poids = {h: math.exp(v - m) for h, v in log_post.items()}
    s = sum(poids.values())
    post = {h: w / s for h, w in poids.items()}

    # Maitrise d'une notion = probabilite qu'elle ne soit fragile sous aucune hypothese retenue.
    maitrise = {}
    for n, info in notions.items():
        p_acquise = sum(w for h, w in post.items() if n not in hypotheses[h])
        directes = [{"n": q["n"], "juste": r == q["bonne"]} for q, r in zip(evaluation["questions"], reponses) if q["notion"] == n]
        etat = "acquise" if p_acquise >= 0.7 else "non acquise" if p_acquise <= 0.3 else "incertaine"
        maitrise[n] = {"nom": info["nom"], "classe": info["classe"], "probabilite": round(p_acquise, 2),
                       "etat": etat, "questions": directes}

    meilleure = max(post, key=post.get)
    cause = None
    if meilleure != "aucune":
        fragiles = hypotheses[meilleure]
        cause = {"notion": meilleure, "nom": notions[meilleure]["nom"], "classe": notions[meilleure]["classe"],
                 "certitude": round(post[meilleure], 2), "certaine": post[meilleure] >= SEUIL_CAUSE,
                 "explique": [notions[x]["nom"] for x in sorted(fragiles) if x != meilleure],
                 # Pourquoi cette cause plutot que l'absence de lacune : facteur de vraisemblance.
                 "fois_plus_probable_que_sans_lacune": round(post[meilleure] / max(post["aucune"], 1e-12), 1)}

    erreurs: dict[str, list[int]] = {}
    for q, rep in zip(evaluation["questions"], reponses):
        if rep is not None and rep != q["bonne"] and q["pieges"].get(rep):
            erreurs.setdefault(q["pieges"][rep], []).append(q.get("repere", q["n"]))

    # Anti-coup de chance : reussi alors que la notion est tres probablement fragile.
    chance = [{"question": q.get("repere", q["n"]), "notion": notions[q["notion"]]["nom"]}
              for q, rep in zip(evaluation["questions"], reponses)
              if rep == q["bonne"] and maitrise[q["notion"]]["etat"] == "non acquise"]

    def profondeur(n: str) -> int:
        pre = notions[n]["prerequis"]
        return 0 if not pre else 1 + max(profondeur(p) for p in pre)

    a_travailler = sorted((n for n in notions if maitrise[n]["etat"] != "acquise"), key=lambda n: (profondeur(n), n))
    hyp = sorted(post.items(), key=lambda x: -x[1])[:3]
    return {"maitrise": maitrise, "cause": cause,
            "hypotheses": [{"hypothese": h if h == "aucune" else notions[h]["nom"], "probabilite": round(p, 2)} for h, p in hyp],
            "erreurs": erreurs, "peut_etre_par_chance": chance, "a_travailler": a_travailler}
