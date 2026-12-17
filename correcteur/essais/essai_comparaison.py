"""Essai 7 : Relais contre la methode classique (hypothese principale du projet).

HYPOTHESE : a temps de rattrapage egal, cibler chaque eleve sur la VRAIE CAUSE de ses
erreurs (graphe des notions de Relais) corrige plus de lacunes qu'une remediation classique.

Trois methodes, sur les memes eleves virtuels, avec le meme budget : 2 seances de rattrapage.
- Classique collective : le professeur revoit avec toute la classe les 2 notions les plus ratees par la classe.
- Classique individuelle : chaque eleve revoit les 2 notions ou il a fait le plus de fautes.
- Relais : chaque eleve revoit la vraie cause trouvee par le diagnostic, puis la notion suivante a travailler.

Modele de rattrapage (hypotheses, a verifier sur le terrain) :
- une seance sur la notion qui manque vraiment la corrige avec la probabilite P_CIBLE ;
- une seance sur une notion qui depend de cette lacune la corrige avec la probabilite P_INDIRECT
  (on ne comprend pas l'addition de fractions sans les fractions egales) ;
- une seance sur une autre notion ne change rien a la lacune.
Puis chaque eleve repasse un controle : on compte les lacunes corrigees et la note moyenne.

Les eleves sont ceux de l'essai 3 (memes hypotheses). Donnees entierement SYNTHETIQUES.
"""
from __future__ import annotations

import argparse
import json
import random
import sys
from collections import Counter
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import diagnostic as D  # noqa: E402
from essai_diagnostic import EV, NOTIONS, repondre, touchees  # noqa: E402

TAILLE_CLASSE = 80
SANS_LACUNE = 0.2


def fautes(reps) -> Counter:
    return Counter(q["notion"] for q, r in zip(EV["questions"], reps) if r != q["bonne"])


def note(reps) -> int:
    return sum(r == q["bonne"] for q, r in zip(EV["questions"], reps))


def seances_relais(reps) -> list[str]:
    d = D.diagnostiquer(EV, reps)
    choix = [d["cause"]["notion"]] if d["cause"] else []
    # Ensuite : la notion non acquise la plus ancienne (prerequis d'abord).
    reste = [n for n, m in d["maitrise"].items() if m["etat"] != "acquise" and n not in choix]
    reste.sort(key=lambda n: (len(touchees(n)) * -1, n))
    return (choix + reste)[:2]


def rattraper(lacune: str | None, seances: list[str], rng: random.Random, p_cible: float, p_indirect: float) -> bool:
    """Vrai si la lacune est corrigee apres les seances (ou s'il n'y en avait pas)."""
    if lacune is None:
        return True
    for s in seances:
        if s == lacune and rng.random() < p_cible:
            return True
        if s != lacune and s in touchees(lacune) and rng.random() < p_indirect:
            return True
    return False


def classe(rng: random.Random, solide: float, fragile: float, p_cible: float, p_indirect: float) -> dict:
    lacunes = [None if rng.random() < SANS_LACUNE else rng.choice(list(NOTIONS)) for _ in range(TAILLE_CLASSE)]
    copies = [repondre(l, rng, solide, fragile) for l in lacunes]
    collectif = [n for n, _ in sum((fautes(c) for c in copies), Counter()).most_common(2)]
    methodes = {
        "classique collective": [collectif for _ in copies],
        "classique individuelle": [[n for n, _ in fautes(c).most_common(2)] for c in copies],
        "relais": [seances_relais(c) for c in copies],
    }
    res = {"avant": sum(map(note, copies)) / TAILLE_CLASSE}
    a_corriger = sum(l is not None for l in lacunes)
    for nom, plans in methodes.items():
        corrigees, notes = 0, 0
        for l, plan in zip(lacunes, plans):
            ok = rattraper(l, plan, rng, p_cible, p_indirect)
            corrigees += ok and l is not None
            notes += note(repondre(None if ok else l, rng, solide, fragile))
        res[nom] = {"lacunes_corrigees": corrigees / max(1, a_corriger), "note_moyenne": notes / TAILLE_CLASSE}
    return res


def campagne(nb: int, graine: int, solide=0.90, fragile=0.25, p_cible=0.6, p_indirect=0.15) -> dict:
    rng = random.Random(graine)
    classes = [classe(rng, solide, fragile, p_cible, p_indirect) for _ in range(nb)]
    out = {"note_avant": round(sum(c["avant"] for c in classes) / nb, 2)}
    for m in ("classique collective", "classique individuelle", "relais"):
        out[m] = {k: round(sum(c[m][k] for c in classes) / nb, 3 if k == "lacunes_corrigees" else 2) for k in ("lacunes_corrigees", "note_moyenne")}
    return out


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    p.add_argument("--classes", type=int, default=50, help="classes de 80 eleves")
    p.add_argument("--sortie", default=None)
    a = p.parse_args()
    r = {
        "reference (eleves conformes, P_cible 0,6, P_indirect 0,15)": campagne(a.classes, 71),
        "eleves differents du modele (80 % / 40 %)": campagne(a.classes, 72, 0.80, 0.40),
        "rattrapage indirect efficace (P_indirect 0,4)": campagne(a.classes, 73, p_indirect=0.4),
        "rattrapage moins efficace (P_cible 0,4)": campagne(a.classes, 74, p_cible=0.4),
    }
    for k, v in r.items():
        print(k)
        print("   ", json.dumps(v, ensure_ascii=False))
    if a.sortie:
        Path(a.sortie).write_text(json.dumps(r, ensure_ascii=False, indent=2), encoding="utf-8")
