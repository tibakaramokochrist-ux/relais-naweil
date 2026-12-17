"""Coût de Relais par élève, et simulation à 1 000, 100 000 et 1 000 000 d'élèves.

C'est une ESTIMATION, pas une mesure : chaque prix vient de ressources/economie.json,
qui dit pour chaque valeur si elle est mesurée par nos essais ou supposée.
Point clé : il n'y a ni serveur ni abonnement. Le coût ne grandit qu'avec le papier
et le matériel déjà présent dans l'école, jamais avec un fournisseur.

Lancer : ..\\.venv\\Scripts\\python economie.py [--photocopie 30] [--webcam 0] [--sans-telephone 0.8] [--json]
"""
from __future__ import annotations

import argparse
import json
import math
from pathlib import Path

ICI = Path(__file__).resolve().parent
HYPOTHESES = ICI / "ressources" / "economie.json"
TAILLES = (1_000, 100_000, 1_000_000)


def charger() -> dict[str, float]:
    brut = json.loads(HYPOTHESES.read_text(encoding="utf-8"))
    return {k: v["valeur"] for k, v in brut.items() if isinstance(v, dict)}


def par_eleve(h: dict[str, float], copies_ecrites: bool = False) -> dict[str, float]:
    """Coût d'un élève pour une année, en F CFA."""
    c = h["controles_par_an"]
    papier = c * h["prix_page_photocopie_fcfa"] * (
        h["pages_feuille_reponse"] + h["part_eleves_sans_telephone"] / h["fiches_par_page"])
    eleves_par_enseignant = h["eleves_par_classe"] * h["classes_par_enseignant"]
    webcam = h["prix_webcam_fcfa"] / h["annees_amortissement_webcam"] / eleves_par_enseignant
    secondes = h["secondes_par_copie_ecrite" if copies_ecrites else "secondes_par_copie_qcm"]
    electricite = c * secondes / 3600 * h["puissance_pc_watts"] / 1000 * h["prix_kwh_fcfa"]
    logiciel = h["cout_logiciel_fcfa"] + h["cout_serveur_fcfa"]
    total = papier + webcam + electricite + logiciel
    return {"papier": papier, "webcam": webcam, "electricite": electricite,
            "logiciel_et_serveur": logiciel, "total": total}


def simulation(h: dict[str, float], eleves: int, copies_ecrites: bool = False) -> dict:
    e = par_eleve(h, copies_ecrites)
    enseignants = math.ceil(eleves / (h["eleves_par_classe"] * h["classes_par_enseignant"]))
    copies = eleves * h["controles_par_an"]
    secondes = h["secondes_par_copie_ecrite" if copies_ecrites else "secondes_par_copie_qcm"]
    heures_relais = copies * secondes / 3600
    heures_main = copies * h["minutes_correction_manuelle_par_copie"] / 60
    return {
        "eleves": eleves,
        "enseignants": enseignants,
        "copies_par_an": int(copies),
        "pages_par_an": round(eleves * h["controles_par_an"] * (
            h["pages_feuille_reponse"] + h["part_eleves_sans_telephone"] / h["fiches_par_page"])),
        "cout_total_par_an_fcfa": round(e["total"] * eleves),
        "cout_par_eleve_par_an_fcfa": round(e["total"], 1),
        "dont_serveur_et_abonnements_fcfa": 0,
        "heures_de_calcul_par_enseignant_par_an": round(heures_relais / enseignants, 1),
        "heures_de_correction_a_la_main_evitees_par_enseignant": round((heures_main - heures_relais) / enseignants, 1),
    }


def fcfa(x: float) -> str:
    return f"{x:,.0f}".replace(",", " ") + " F"


def main() -> None:
    p = argparse.ArgumentParser(description="Coût par élève et simulation (estimation).")
    p.add_argument("--photocopie", type=float, help="prix d'une page photocopiée (F CFA)")
    p.add_argument("--webcam", type=float, help="prix de la webcam (0 = téléphone du professeur)")
    p.add_argument("--sans-telephone", type=float, help="part des élèves sans téléphone (0 à 1)")
    p.add_argument("--cahier", action="store_true",
                   help="l'élève répond dans son cahier, lu par l'IA locale : aucune feuille photocopiée")
    p.add_argument("--json", action="store_true", help="écrire essais/resultats_economie.json")
    a = p.parse_args()
    h = charger()
    if a.photocopie is not None:
        h["prix_page_photocopie_fcfa"] = a.photocopie
    if a.webcam is not None:
        h["prix_webcam_fcfa"] = a.webcam
    if a.sans_telephone is not None:
        h["part_eleves_sans_telephone"] = a.sans_telephone
    if a.cahier:
        h["pages_feuille_reponse"] = 0
    reference = par_eleve(charger())["total"]

    print("ESTIMATION (hypothèses dans ressources/economie.json), pas une mesure.\n")
    for ecrites, nom in ((False, "Feuilles à ronds (QCM)"), (True, "Copies écrites lues par l'IA locale")):
        e = par_eleve(h, ecrites)
        print(f"{nom} : {e['total']:.0f} F CFA par élève et par an")
        print(f"   papier {e['papier']:.1f} F · webcam {e['webcam']:.1f} F · électricité {e['electricite']:.2f} F "
              f"· logiciel et serveur {e['logiciel_et_serveur']:.0f} F")
    print()
    print(f"{'Élèves':>10} {'Enseignants':>12} {'Coût par an':>16} {'Par élève':>10} {'Serveur':>8} {'Heures évitées / ens.':>22}")
    resultats = {"_": "Estimation à partir de ressources/economie.json, pas une mesure.", "hypotheses": h, "qcm": [], "copies_ecrites": []}
    for n in TAILLES:
        s = simulation(h, n, a.cahier)
        resultats["qcm"].append(s)
        resultats["copies_ecrites"].append(simulation(h, n, True))
        print(f"{n:>10,} {s['enseignants']:>12,} {fcfa(s['cout_total_par_an_fcfa']):>16} "
              f"{s['cout_par_eleve_par_an_fcfa']:>8.0f} F {'0 F':>8} {s['heures_de_correction_a_la_main_evitees_par_enseignant']:>20.0f} h".replace(",", " "))
    print("\nLe coût par élève est le même à 1 000 et à 1 000 000 d'élèves : sans serveur, rien ne grossit avec le nombre.")
    print("Le premier poste est le papier, pas l'informatique.")
    ici = par_eleve(h, a.cahier)["total"]
    if abs(ici - reference) > 0.05:
        print(f"Avec ces réglages : {ici:.1f} F par élève et par an, soit {100 * (ici - reference) / reference:+.0f} % "
              f"par rapport aux hypothèses de base ({reference:.0f} F).")
    if a.json:
        f = ICI / "essais" / "resultats_economie.json"
        f.write_text(json.dumps(resultats, ensure_ascii=False, indent=1), encoding="utf-8")
        print(f"\nÉcrit : {f}")


if __name__ == "__main__":
    main()
