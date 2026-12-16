"""Essai de la chaîne complète de lecture, sur des copies SYNTHÉTIQUES.

Les images de essais/lecteur/ sont fabriquées par fabriquer_lecteur.py (polices
manuscrites, aucun vrai élève, aucune vraie copie). Le corrigé du sujet est celui
de verite.json : il joue le rôle du professeur qui a relu et validé le fichier.

Cet essai mesure, pour chaque copie :
- les réponses lues par le modèle (Gemma 4 E2B, Vulkan, hors connexion) ;
- la note calculée par lecteur_chaine.py, comparée à la note attendue ;
- les cas « à vérifier » (le programme ne devine jamais) ;
- le temps de lecture.

Usage :
    ..\\.venv\\Scripts\\python essais\\essai_chaine.py
    ..\\.venv\\Scripts\\python essais\\essai_chaine.py --images copie-caveat-a-scan.png ...
"""
from __future__ import annotations

import argparse
import json
import sys
import time
from pathlib import Path
from statistics import median

ICI = Path(__file__).resolve().parent
sys.path.insert(0, str(ICI.parent))

import lecteur_chaine as L  # noqa: E402
from lecteur_ia import Moteur  # noqa: E402

LECTEUR = ICI / "lecteur"
VERITE = LECTEUR / "verite.json"
SORTIE = ICI / "resultats_chaine_essai.json"

IMAGES_DEFAUT = [
    "copie-caveat-a-scan.png",
    "copie-caveat-b-scan.png",
    "copie-caveat-a-photo.jpg",
    "copie-caveat-b-photo.jpg",
    "copie-shadows-a-photo.jpg",
    "copie-shadows-b-photo.jpg",
]


def sujet_professeur(verite: dict) -> dict:
    """Le sujet tel qu'il sort de la validation du professeur (corrigé de verite.json)."""
    source = verite["images"]["sujet-ouvert-scan"]
    questions = [
        {"n": str(rang), "n_sujet": q["n"], "texte": q["texte"], "reponse": q["attendu"]}
        for rang, q in enumerate(source["questions"], 1)
    ]
    return {
        "titre": "Contrôle de mathématiques - 6e - Les fractions",
        "source": source["fichier"],
        "modele": "corrigé de référence (verite.json)",
        "valide": True,
        "valide_le": "essai",
        "numerotation": "Les questions sont numérotées 1, 2, 3... dans l'ordre.",
        "questions": questions,
    }


def main() -> None:
    p = argparse.ArgumentParser(description="Essai de la chaîne sur copies synthétiques.")
    p.add_argument("--images", nargs="+", default=IMAGES_DEFAUT)
    p.add_argument("--sujet", help="sujet JSON validé (sinon : corrigé de référence de verite.json)")
    p.add_argument("--modele", default=L.MODELE)
    p.add_argument("--materiel", default=L.MATERIEL)
    p.add_argument("--cote", type=int, default=1280)
    args = p.parse_args()

    verite = json.loads(VERITE.read_text(encoding="utf-8"))
    source_sujet = verite["images"]["sujet-ouvert-scan"]
    if args.sujet:
        sujet = json.loads(Path(args.sujet).read_text(encoding="utf-8"))
        if not sujet.get("valide"):
            raise SystemExit(f"Le sujet {args.sujet} n'est pas validé.")
    else:
        sujet = sujet_professeur(verite)
    if len(sujet["questions"]) != len(source_sujet["questions"]):
        raise SystemExit("Le sujet n'a pas le même nombre de questions que la vérité ("
                         f"{len(sujet['questions'])} contre {len(source_sujet['questions'])}).")
    dossier = L.RESULTATS / "essai-chaine"
    dossier.mkdir(parents=True, exist_ok=True)
    L.ecrire_json(dossier / "sujet-utilise.json", sujet)

    resultats = []
    debut_total = time.perf_counter()
    with Moteur(args.modele, args.materiel, cote_max=args.cote,
                args_serveur=L.OPTIONS_SERVEUR) as moteur:
        print(f"Moteur {args.modele} ({args.materiel}) chargé en {moteur.duree_chargement:.0f} s")
        for nom in args.images:
            image = LECTEUR / nom
            cle = image.stem
            if cle not in verite["images"]:
                print(f"Ignoré (pas dans verite.json) : {nom}")
                continue
            attendu = verite["images"][cle]
            finales = [attendu["finales"][q["n"]] for q in source_sujet["questions"]]
            etats_voulus = [L.etat(f, q["reponse"]) for f, q in zip(finales, sujet["questions"])]

            debut = time.perf_counter()
            try:
                lecture = L.lire_copie(image, sujet, moteur)
            except Exception as e:  # noqa: BLE001 - une image ratée ne doit pas arrêter l'essai
                print(f"{nom:34s} ÉCHEC : {e!r}")
                resultats.append({"fichier": nom, "erreur": repr(e)})
                continue
            copie = L.corriger(sujet, lecture["reponses"])
            secondes = time.perf_counter() - debut

            lignes = []
            lectures_justes = 0
            for q, finale, voulu in zip(sujet["questions"], finales, etats_voulus):
                lue = copie["details"][q["n"]]
                lu_juste = L.etat(lue["lu"], finale) == "juste"
                lectures_justes += lu_juste
                lignes.append({
                    "n": q["n"], "n_sujet": q["n_sujet"],
                    "lu": lue["lu"], "attendu_eleve": finale,
                    "corrige": q["reponse"],
                    "etat": lue["etat"], "etat_attendu": voulu,
                    "lecture_juste": lu_juste,
                })
            justes_attendus = sum(e == "juste" for e in etats_voulus)
            a_verifier_attendus = sum(e == "a_verifier" for e in etats_voulus)
            resultat = {
                "fichier": nom,
                "eleve": lecture.get("eleve", ""),
                "secondes": round(lecture["secondes"], 1),
                "secondes_totales": round(secondes, 1),
                "passages": lecture.get("passages", 1),
                "methode": lecture.get("methode", ""),
                "transcription": lecture.get("transcription", ""),
                "lectures_justes": lectures_justes,
                "sur": len(lignes),
                "note": copie["note"],
                "note_attendue": f"{justes_attendus}/{len(etats_voulus)}",
                "a_verifier": copie["a_verifier"],
                "a_verifier_attendus": a_verifier_attendus,
                "lignes": lignes,
                "lu_brut": lecture["lu_brut"],
            }
            resultats.append(resultat)
            ecrire = {k: v for k, v in resultat.items() if k != "lu_brut"}
            L.ecrire_json(dossier / f"{image.stem}.json", ecrire)
            print(f"{nom:34s} note {copie['note']} (attendu {resultat['note_attendue']}) · "
                  f"lectures {lectures_justes}/{len(lignes)} · {secondes:.1f} s")
            if copie["a_verifier"]:
                print(f"    à vérifier : {', '.join(copie['a_verifier'])}")

    lues = [r for r in resultats if "erreur" not in r]
    duree = time.perf_counter() - debut_total
    notes_justes = sum(r["note"] == r["note_attendue"] for r in lues)
    lignes = [l for r in lues for l in r["lignes"]]
    accords = sum(l["etat"] == l["etat_attendu"] for l in lignes)
    # Le pire cas : une réponse juste comptée fausse, ou une réponse fausse comptée juste.
    justes_comptes_faux = sum(l["etat_attendu"] == "juste" and l["etat"] == "faux" for l in lignes)
    faux_comptes_justes = sum(l["etat_attendu"] == "faux" and l["etat"] == "juste" for l in lignes)

    resume = {
        "_": ("Images SYNTHÉTIQUES (polices manuscrites), aucun vrai élève. "
              "Ne pas présenter ces chiffres comme une mesure sur de vraies copies."),
        "methode": ("Un passage (transcription de l'image), puis alignement des réponses "
                    "par leur étiquette en code ; le modèle relit le texte seul seulement "
                    "si la copie n'a aucune étiquette."),
        "date": time.strftime("%d/%m/%Y %H:%M"),
        "modele": f"{args.modele} ({moteur.materiel})",
        "images_demandees": len(args.images),
        "copies_lues": len(lues),
        "copies_par_etiquettes": sum(r.get("methode") == "etiquettes" for r in lues),
        "copies_par_modele": sum(r.get("methode") == "modele" for r in lues),
        "secondes_chargement": round(moteur.duree_chargement, 1),
        "secondes_mediane_copie": round(median(r["secondes"] for r in lues), 1) if lues else None,
        "secondes_totales": round(duree, 1),
        "notes_justes": f"{notes_justes}/{len(lues)}",
        "questions_accord": f"{accords}/{len(lignes)}",
        "justes_comptes_faux": justes_comptes_faux,
        "faux_comptes_justes": faux_comptes_justes,
        "a_verifier": sum(len(r["a_verifier"]) for r in lues),
        "a_verifier_attendus": sum(r["a_verifier_attendus"] for r in lues),
        "incidents": moteur.incidents,
        "copies": resultats,
    }
    L.ecrire_json(SORTIE, resume)
    print(f"\n{len(lues)}/{len(args.images)} copies lues · "
          f"notes justes {notes_justes}/{len(lues)} · "
          f"questions d'accord {accords}/{len(lignes)} · "
          f"médiane {resume['secondes_mediane_copie']} s/copie")
    print(f"Jamais deviné : {resume['a_verifier']} à vérifier "
          f"({resume['a_verifier_attendus']} attendus)")
    print(f"Erreurs de note : {justes_comptes_faux} juste(s) comptée(s) fausse(s), "
          f"{faux_comptes_justes} fausse(s) comptée(s) juste(s)")
    print(f"Résultats : {SORTIE}")
    if resume["incidents"]:
        print("Pannes rattrapées : " + " ; ".join(resume["incidents"]))


if __name__ == "__main__":
    main()
