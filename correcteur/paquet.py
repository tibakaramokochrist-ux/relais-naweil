"""Fabrique le paquet de chaque eleve pour son Dabord, apres la correction.

Un paquet contient : la note, la maitrise de chaque notion, la vraie cause des
erreurs, les taches de rattrapage a placer dans la semaine, des revisions
espacees, et les conseils du coach. Il fait quelques kilo-octets : il peut
voyager par fichier, par QR code ou par Bluetooth.

Utilisation :
  python paquet.py --evaluation evaluations/fractions-6e-01.json \
                   --resultats resultats/fractions-6e-01/resultats.json --classe "6e B"
"""
from __future__ import annotations

import argparse
import datetime as dt
import json
from pathlib import Path

import diagnostic as D
import formules as FO
from scanner import ecrire_sur

FORMAT = "relais-paquet/1"
RACINE = Path(__file__).resolve().parent
AVIS = "avis-professeur.json"  # les décisions du professeur, à côté de resultats.json


def conseils(ev: dict, res: dict, diag: dict, ress: dict) -> list[dict]:
    """Conseils courts et concrets, chacun avec la raison qui le justifie."""
    l = []
    note, sur = res["note"], res["sur"]
    c = diag["cause"]
    if c and c.get("par") == "professeur":
        l.append({"type": "cause", "texte": f"Ton professeur a repéré que ton vrai blocage vient de « {c['nom']} » ({c['classe']}). Commence par là.",
                  "pourquoi": "Ton professeur a regardé ta copie et a choisi cette cause." + (f" {c['remarque']}" if c.get("remarque") else "")})
    elif c:
        if c["certaine"]:
            texte = (f"Ton vrai blocage vient de « {c['nom']} » ({c['classe']}). "
                     "Commence par là. Le reste ira beaucoup plus vite après.")
        else:
            texte = (f"Piste à vérifier : « {c['nom']} » ({c['classe']}) pourrait être à l'origine de tes erreurs. "
                     "Fais le rattrapage : s'il te paraît facile, dis-le à ton professeur.")
        l.append({"type": "cause", "texte": texte,
                  "pourquoi": f"Cette explication rend compte de tes réponses mieux que les autres (certitude {round(c['certitude'] * 100)} %)."})
    # Les deux erreurs les plus frequentes suffisent : trop de conseils noient l'essentiel.
    for code, questions in sorted(diag["erreurs"].items(), key=lambda x: -len(x[1]))[:2]:
        info = ress["erreurs"].get(code)
        if info:
            l.append({"type": "erreur", "texte": info["conseil"],
                      "pourquoi": f"Tu as fait cette erreur aux questions {', '.join(map(str, questions))}."})
    for ch in diag["peut_etre_par_chance"][:2]:
        l.append({"type": "chance", "texte": f"Question {ch['question']} juste, bravo. Refais-en une du même type pour être sûr que ce n'était pas de la chance.",
                  "pourquoi": f"La notion « {ch['notion']} » semble encore fragile d'après tes autres réponses."})
    acquises = [m["nom"] for m in diag["maitrise"].values() if m["etat"] == "acquise"]
    if acquises:
        l.append({"type": "force", "texte": f"Points forts : {', '.join(acquises[:3])}. Tu peux aider un camarade sur ces notions.",
                  "pourquoi": "Ces notions sont acquises d'après tes réponses."})
    if note >= sur * 0.8 and not c:
        l.append({"type": "force", "texte": "Excellent contrôle. Garde le rythme avec une courte révision dans la semaine.", "pourquoi": f"{note}/{sur}."})
    return l


def taches(diag: dict, ress: dict, aujourdhui: dt.date, max_rattrapages: int = 3) -> list[dict]:
    """Rattrapages dans l'ordre (la cause d'abord), puis revisions espacees a J+2 et J+6."""
    l = []
    ordre = diag["a_travailler"]
    if diag["cause"]:
        ordre = [diag["cause"]["notion"]] + [n for n in ordre if n != diag["cause"]["notion"]]
    for i, n in enumerate(ordre[:max_rattrapages]):
        r = ress["notions"][n]
        jour = aujourdhui + dt.timedelta(days=1 + 2 * i)
        l.append({"id": f"{n}-rattrapage", "titre": r["titre"], "notion": n, "pour": jour.isoformat(),
                  "minutes": r["minutes"], "explication": r["explication"], "exercice": r["exercice"], "type": "rattrapage"})
        for decalage in (2, 6):
            # Revoir juste avant d'oublier : courbe de l'oubli.
            l.append({"id": f"{n}-revision-{decalage}", "titre": "Revoir : " + ress["notions"][n]["titre"].split(": ", 1)[-1],
                      "notion": n, "pour": (jour + dt.timedelta(days=decalage)).isoformat(), "minutes": 10,
                      "explication": r["explication"], "exercice": "Refais un exercice du rattrapage sans regarder la solution.",
                      "type": "revision"})
    return l


def appliquer_avis(ev: dict, diag: dict, avis: dict | None) -> dict | None:
    """Le professeur a le dernier mot : il remplace la cause trouvée, ou l'annule.

    avis = {"cause": "N3"} (autre cause), {"cause": None} (aucune lacune), plus "remarque" facultative.
    Renvoie la trace de la décision (avec la cause proposée par l'IA), ou None sans avis.
    """
    if not avis or "cause" not in avis:
        return None
    trace = {"cause_proposee_par_ia": diag["cause"], "cause_choisie": avis["cause"],
             "remarque": avis.get("remarque", ""), "date": avis.get("date", "")}
    n = avis["cause"]
    if n is None:
        diag["cause"] = None
    else:
        info = ev["notions"][n]
        diag["cause"] = {"notion": n, "nom": info["nom"], "classe": info["classe"], "certitude": 1.0, "certaine": True,
                         "par": "professeur", "remarque": avis.get("remarque", ""), "explique": [],
                         "fois_plus_probable_que_sans_lacune": None}
        if n not in diag["a_travailler"]:
            diag["a_travailler"] = [n] + diag["a_travailler"]
    return trace


def charger_langue(code: str) -> dict | None:
    """Les phrases dans une langue de l'élève (ressources/langues/<code>.json), ou None."""
    if not code:
        return None
    f = RACINE / "ressources" / "langues" / f"{code}.json"
    if not f.exists():
        return None
    langue = json.loads(f.read_text(encoding="utf-8"))
    langue["code"] = code
    return langue


VOIX_MAX = 700_000  # octets : environ 40 s de voix en WAV 8 kHz, pour garder des paquets légers


def voix(langue: dict, notion: str) -> dict:
    """L'explication enregistrée par une vraie personne : ressources/langues/voix/<langue>/<notion>.wav, si elle existe.
    Jamais de voix de synthèse : aucune n'existe hors connexion pour ces langues, et elle casserait le sens."""
    f = RACINE / "ressources" / "langues" / "voix" / langue.get("code", "") / f"{notion}.wav"
    if not langue.get("code") or not f.exists() or f.stat().st_size > VOIX_MAX:
        return {}
    import base64
    return {"audio": base64.b64encode(f.read_bytes()).decode("ascii"), "voix_par": langue.get("voix_par", "")}


def en_langue(langue: dict | None, cause: dict | None) -> dict | None:
    """Le message principal, aussi dans la langue de l'élève. Les mots de maths restent en français."""
    if not langue:
        return None
    ph = langue["phrases"]
    if cause is None:
        titre = ph["aucune"]
    else:
        nom = langue.get("notions", {}).get(cause["notion"]) or cause["nom"]
        titre = (ph["blocage"] if cause.get("certaine") else ph["piste"]) + f" {nom}. " + ph["commencer"]
    return {"langue": langue["langue"], "statut": langue.get("statut", ""), "titre": titre, "plan": ph["plan"],
            **(voix(langue, cause["notion"]) if cause else {})}


def fabriquer(ev: dict, res: dict, classe: str, aujourdhui: dt.date, ress: dict, avis: dict | None = None,
              langue: dict | None = None) -> dict:
    # Un contenu mal écrit (formule hors des $, commande inconnue…) arrête tout ici : rien ne part vers les élèves. Voir FORMULES.md.
    # Un devoir du professeur : ses énoncés restent sur le PC, seuls les noms des notions partent vers les élèves.
    FO.exiger(ev["notions"] if ev.get("type") == "manuscrit" else ev, ress, langue)
    reponses = [d["reponse"] for d in res["details"]]
    diag = D.diagnostiquer(ev, reponses)
    decision = appliquer_avis(ev, diag, avis)
    return {
        "avis_professeur": decision,
        "langue_eleve": en_langue(langue, diag["cause"]),
        "format": FORMAT, "eleve": res["numero"], "classe": classe,
        "evaluation": {"id": ev["id"], "titre": ev["titre"], "date": aujourdhui.isoformat()},
        "note": res["note"], "sur": res["sur"], "a_verifier": res["a_verifier"],
        "notions": [{"id": n, "nom": m["nom"], "classe": m["classe"], "probabilite": m["probabilite"], "etat": m["etat"],
                     "prerequis": ev["notions"].get(n, {}).get("prerequis", [])}  # pour le chemin des notions dans Dabord
                    for n, m in diag["maitrise"].items()],
        "cause": diag["cause"], "hypotheses": diag["hypotheses"],
        "conseils": conseils(ev, res, diag, ress),
        "taches": taches(diag, ress, aujourdhui),
        "source_contenus": ress.get("statut", ""),
    }


JOURS = ["lundi", "mardi", "mercredi", "jeudi", "vendredi", "samedi", "dimanche"]


def police_langues(taille: int):
    """Une police qui a les lettres des langues africaines (ɛ, ɔ, ɲ, ŋ) : Ebrima est livrée avec Windows."""
    from PIL import ImageFont
    for nom in ("ebrima.ttf", "segoeui.ttf", "arial.ttf", "DejaVuSans.ttf"):
        try:
            return ImageFont.truetype(nom, taille)
        except OSError:
            continue
    return None


def imprimer_fiches(paquets: list[dict], chemin: Path) -> None:
    """Le meme plan sur papier, 2 eleves par page A4 a decouper : pour ceux qui n'ont pas de PC."""
    from PIL import Image, ImageDraw
    import feuille as F
    s = 2
    gros, moyen, petit = F._police(26 * s), F._police(17 * s), F._police(14 * s)
    locale = police_langues(14 * s) or petit

    def ecrire(d, x: float, y: float, texte: str, taille: int, largeur: float = 860, fill=0, police=None) -> float:
        """Écrit un texte avec ses formules (FORMULES.md), en coordonnées de page ; renvoie le y suivant."""
        choix = police or F._police
        return FO.dessiner(d, x * s, y * s, texte, choix, taille * s, largeur * s, fill, interligne=1.2) / s

    pages = []
    for i in range(0, len(paquets), 2):
        img = Image.new("L", (1000 * s, 1414 * s), 255)
        d = ImageDraw.Draw(img)
        for k, p in enumerate(paquets[i:i + 2]):
            y0 = 50 + k * 707
            if k:
                d.line([(30 * s, (y0 - 25) * s), (970 * s, (y0 - 25) * s)], fill=120, width=2 * s)
                d.text((40 * s, (y0 - 45) * s), "- - - découper ici - - -", font=petit, fill=120)
            y = y0
            y = ecrire(d, 60, y, f"Élève n° {p['eleve']}   {p['evaluation']['titre']}   {p['note']}/{p['sur']}", 26) + 6
            c = p.get("cause")
            if c:
                titre = ("Ton vrai blocage : " if c.get("certaine") else "Piste à vérifier : ") + f"{c['nom']} ({c['classe']})"
                y = ecrire(d, 60, y, titre, 17) + 4
            loc = p.get("langue_eleve")
            if loc:
                y = ecrire(d, 60, y, f"{loc['langue']} : {loc['titre']}", 14, fill=40, police=lambda t: police_langues(t) or F._police(t)) + 4
            for cons in p["conseils"][:3]:
                d.text((60 * s, y * s), "•", font=petit, fill=0)
                y = ecrire(d, 78, y, cons["texte"], 14, 842) + 4
            y += 8
            d.text((60 * s, y * s), "Ton plan (coche quand c'est fait) :", font=moyen, fill=0)
            if loc:
                d.text((480 * s, (y + 3) * s), loc["plan"], font=locale, fill=40)
            y += 30
            for t in sorted(p["taches"], key=lambda x: x["pour"]):
                if y > y0 + 640:
                    break
                jour = dt.date.fromisoformat(t["pour"])
                ligne = f"[  ]  {JOURS[jour.weekday()]} {jour.day}/{jour.month} - {t['titre']} ({t['minutes']} min)"
                y = ecrire(d, 70, y, ligne, 14, 850)
                if t.get("type") == "rattrapage" and t.get("exercice"):
                    y = ecrire(d, 110, y, "Exercice : " + t["exercice"], 14, 820, fill=80)
        pages.append(img)
    if pages:
        pages[0].save(chemin, save_all=True, append_images=pages[1:], resolution=200.0)


def main() -> None:
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--evaluation", required=True)
    p.add_argument("--resultats", required=True)
    p.add_argument("--classe", default="")
    p.add_argument("--ressources", help="rattrapages du sujet ; par défaut, trouvés d'après le sujet (banque.ressources_pour)")
    p.add_argument("--date", default=None, help="aaaa-mm-jj, aujourd'hui par defaut")
    p.add_argument("--langue", default="dioula", help="langue de l'élève (ressources/langues/<langue>.json), « aucune » pour le français seul")
    a = p.parse_args()
    langue = charger_langue("" if a.langue == "aucune" else a.langue)
    ev = json.loads(Path(a.evaluation).read_text(encoding="utf-8"))
    import banque as B
    ress = json.loads(Path(a.ressources or B.ressources_pour(ev)).read_text(encoding="utf-8"))
    bilan = json.loads(Path(a.resultats).read_text(encoding="utf-8"))
    jour = dt.date.fromisoformat(a.date) if a.date else dt.date.today()
    dossier = Path(a.resultats).parent / "paquets"
    dossier.mkdir(exist_ok=True)
    fichier_avis = Path(a.resultats).parent / AVIS
    avis = json.loads(fichier_avis.read_text(encoding="utf-8")) if fichier_avis.exists() else {}
    for res in bilan["eleves"]:
        paq = fabriquer(ev, res, a.classe, jour, ress, avis.get(str(res["numero"])), langue)
        ecrire_sur(dossier / f"{res['numero']}.relais.json", json.dumps(paq, ensure_ascii=False, separators=(",", ":")))
    imprimer_fiches([json.loads(f.read_text(encoding="utf-8")) for f in sorted(dossier.glob("*.relais.json"))], dossier.parent / "fiches-papier.pdf")
    print(f"{len(bilan['eleves'])} paquets -> {dossier} (+ fiches-papier.pdf pour les eleves sans PC)")


if __name__ == "__main__":
    main()
