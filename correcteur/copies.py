"""Corriger de vraies copies, écrites à la main, pour n'importe quel devoir du professeur.

Le professeur ne change pas son devoir. Il donne :
- la liste des questions de SON devoir, avec la bonne réponse et la notion de chacune ;
- les photos des copies (téléphone, webcam, scanner).

Ensuite, pour chaque copie :
1. une IA de vision, sur le PC et sans Internet (lecteur_ia.py), recopie ce que l'élève a écrit ;
2. ce programme retrouve la réponse finale de chaque question : c'est du code, pas l'IA, qui compare au corrigé ;
3. ce qui n'est pas retrouvé ou pas sûr est signalé au professeur, jamais deviné ;
4. le professeur relit avec la photo à côté, corrige si besoin, et il a le dernier mot.
Le résultat a le même format que celui des feuilles à ronds : diagnostic, rattrapages et devoirs suivent.

Coupure de courant : chaque photo lue est gardée aussitôt (lectures-ia.jsonl). En relançant, on reprend.

Utilisation :
  python copies.py sujet  --photo sujet.jpg
  python copies.py creer  --devoir devoir.json
  python copies.py lire   --evaluation evaluations/x.json --photos dossier [--pages 2]
  python copies.py noter  --evaluation evaluations/x.json --dossier resultats/x

Limites : réponses courtes (nombre, fraction, liste, mot, expression). Une rédaction ou une démonstration
n'est pas notée : le professeur la lit et choisit « juste » ou « faux ».
"""
from __future__ import annotations

import argparse
import hashlib
import json
import os
import re
import sys
import time
import unicodedata
from fractions import Fraction
from pathlib import Path

from scanner import ecrire_sur

RACINE = Path(__file__).resolve().parent
PHOTOS = {".jpg", ".jpeg", ".png", ".webp", ".bmp"}
# GLM-OCR lit bien les fractions posées à la verticale (essai 8), et il tient dans 1,5 Go. Gemma comprend mieux un sujet imprimé.
MODELE = os.environ.get("RELAIS_MODELE", "glm-ocr")
MATERIEL = os.environ.get("RELAIS_MATERIEL", "cpu")
COTE = int(os.environ.get("RELAIS_COTE", "1600"))  # taille maximale de l'image donnée à l'IA : plus petit = plus rapide
CONSIGNE = ("Voici la copie d'un élève. Recopie exactement tout ce qui est écrit, ligne par ligne, avec les numéros "
            "des exercices. Garde les fautes et les erreurs de calcul : ne corrige rien, n'ajoute rien, n'explique rien. "
            "Écris chaque fraction sur une ligne, sous la forme 3/4.")
CONSIGNE_SUJET = ("Voici la photo d'un sujet de devoir. Donne la liste de toutes les questions, en JSON seulement, sous la "
                  "forme [{\"repere\": \"1a\", \"texte\": \"énoncé de la question\"}]. Ne donne pas les réponses.")
# Sans choix A, B, C, D, un élève qui ne sait pas tombe rarement juste (0,25 pour un QCM). Hypothèse, à régler avec de vraies copies.
JUSTE_SI_FRAGILE = 0.10


# ------------------------------------------------------------ remettre un texte lu au propre
EXPOSANTS = str.maketrans("⁰¹²³⁴⁵⁶⁷⁸⁹⁻⁺ⁿ", "0123456789-+n")
VULGAIRES = {"½": "1/2", "⅓": "1/3", "⅔": "2/3", "¼": "1/4", "¾": "3/4", "⅕": "1/5", "⅖": "2/5", "⅗": "3/5", "⅘": "4/5",
             "⅙": "1/6", "⅚": "5/6", "⅛": "1/8", "⅜": "3/8", "⅝": "5/8", "⅞": "7/8", "⅒": "1/10"}


def simple(t: str) -> str:
    """Enlève la mise en forme ajoutée par l'IA : LaTeX, gras, blocs de code."""
    t = re.sub(r"\\[dt]?frac\s*\{([^{}]*)\}\s*\{([^{}]*)\}", r"\1/\2", t)
    t = re.sub(r"\\[dt]?frac\s*(\d)\s*(\d)", r"\1/\2", t)
    for a, b in (("\\times", "×"), ("\\cdot", "×"), ("\\div", ":"), ("^{\\circ}", "°"), ("^\\circ", "°"), ("^{o}", "°"), ("^{0}", "°"), ("\\left", ""), ("\\right", ""), ("\\quad", " "),
                 ("\\,", " "), ("\\;", " "), ("\\text", ""), ("\\[", ""), ("\\]", ""), ("\\(", ""), ("\\)", "")):
        t = t.replace(a, b)
    for a, b in VULGAIRES.items():
        t = re.sub(r"(?<=\d)" + a, " " + b, t).replace(a, b)
    t = re.sub(r"```\w*|\*\*|\$", "", t)
    return re.sub(r"^\s*#+\s*", "", t, flags=re.M)


def cle(t: str) -> str:
    """Pour comparer deux écritures : sans accents, majuscules, espaces ni ponctuation finale."""
    t = re.sub(r"[⁰¹²³⁴⁵⁶⁷⁸⁹⁻⁺ⁿ]+", lambda m: "^" + m.group(0).translate(EXPOSANTS), simple(t))
    t = unicodedata.normalize("NFD", t.lower())
    t = "".join(c for c in t if unicodedata.category(c) != "Mn")
    t = t.replace("−", "-").replace("–", "-").replace("×", "*").replace("'", "'")
    t = re.sub(r"\^\{([^{}]*)\}", r"^\1", t)
    t = re.sub(r"(?<=\d)\.(?=\d)", ",", t)
    return re.sub(r"\s+", "", t).strip(".;,:!")


NOMBRE = re.compile(r"(?<![\w,./])[-−]?\s?\d+(?:\s?/\s?\d+|\s?[.,]\s?\d+)?(?![\d/])")


def valeur(t: str) -> Fraction | None:
    """'3/4', '0,75', '9' -> nombre exact ; None si ce n'est pas un seul nombre."""
    t = re.sub(r"\s+", "", t).replace("−", "-").replace(",", ".").rstrip(".")
    try:
        if "/" in t:
            n, d = t.split("/")
            return Fraction(int(n), int(d))
        return Fraction(t)
    except (ValueError, ZeroDivisionError):
        return None


def genre(bonne: str) -> str:
    """nombre, liste (3/10 ; 2/5 ; 1/2) ou texte (mot, expression)."""
    morceaux = [m for m in re.split(r"\s*(?:;|<|>)\s*", bonne) if m.strip()]
    if len(morceaux) > 1 and all(valeur(m) is not None for m in morceaux):
        return "liste"
    return "nombre" if valeur(bonne) is not None else "texte"


# ------------------------------------------------------------ retrouver chaque réponse
def decouper_repere(r: str) -> tuple[str, str]:
    """'1a', 'Ex 1 a)', '2' -> ('1', 'a'), ('2', '')."""
    m = re.search(r"(\d+)\W*([a-z])?\b", r.lower())
    if m:
        return m.group(1), m.group(2) or ""
    m = re.search(r"([a-z])\b", r.lower())
    return "", m.group(1) if m else ""


ETIQUETTE_EX = re.compile(r"^\W*(?:ex(?:ercice|o|er)?|ep(?=\s*\d)|question|quest|q)\s*\.?\s*(?:n\s*[°o]\s*)?(\d{1,2})\b\s*[-.):/]*\s*(?:([a-h])\s*[).:\-]\s*)?", re.I)
ETIQUETTE_N = re.compile(r"^\W*(\d{1,2})\s*(?:([a-h])\s*[).:\-]|[).:\-]\s*(?:([a-h])\s*[).:\-])?|°\s*\)?)(?!\d)\s*", re.I)
ETIQUETTE_L = re.compile(r"^\W*([a-h])\s*[).:\-]\s*", re.I)


def passages(texte: str, reperes: list[str]) -> dict[str, list[str]]:
    """Range les lignes de la copie sous chaque question du devoir."""
    voulus = {decouper_repere(r): r for r in reperes}
    numeros = {n for n, _ in voulus}
    trouves: dict[str, list[str]] = {}
    num, ici = "", None
    for ligne in simple(texte).splitlines():
        reste = ligne.strip()
        if not reste:
            continue
        m, lettre, nouveau = ETIQUETTE_EX.match(reste), "", False
        if m:
            num, lettre, nouveau = m.group(1), (m.group(2) or "").lower(), True
        else:
            m = ETIQUETTE_N.match(reste)
            # « 3 : » peut être un calcul (24 : 8) : on ne l'accepte que si le devoir a bien ce numéro et que la suite n'est pas un nombre seul.
            if m and m.group(1) in numeros and not re.match(r"^\d+\s*[:\-]\s*\d", reste):
                num, lettre, nouveau = m.group(1), (m.group(2) or m.group(3) or "").lower(), True
        if nouveau:
            reste = reste[m.end():]
        if not lettre:
            ml = ETIQUETTE_L.match(reste)
            if ml and (num, ml.group(1).lower()) in voulus:
                lettre, nouveau = ml.group(1).lower(), True
                reste = reste[ml.end():]
        if nouveau:
            ici = voulus.get((num, lettre))
            if ici is not None and ici in trouves and reste.strip():
                trouves[ici].append("\u0000")  # la même question revient deux fois : à vérifier
        if ici is not None:
            trouves.setdefault(ici, [])
            if reste.strip():
                trouves[ici].append(reste.strip())
    return trouves


def finale(lignes: list[str], bonne: str) -> tuple[str | None, str]:
    """La réponse finale écrite par l'élève, et la raison d'un doute ('' si la lecture est nette)."""
    doute = "question trouvée deux fois" if "\u0000" in lignes else ""
    lignes = [l for l in lignes if l != "\u0000"]
    texte = " ".join(lignes).strip()
    if not texte:
        return None, "rien de lu pour cette question"
    if "~~" in texte or re.search(r"\[(illisible|\?)|\?\?", texte, re.I):
        doute = doute or "rature ou mot illisible"
    g = genre(bonne)
    if g == "liste":
        n = len([m for m in re.split(r"\s*(?:;|<|>)\s*", bonne) if m.strip()])
        for l in reversed(lignes):
            if "-" not in bonne and re.search(r"[-−–]", l):  # un « ; » mal formé lu comme un signe moins
                l, doute = re.sub(r"[-−–]", " ; ", l), doute or "signe entre les nombres peu lisible"
            nombres = [re.sub(r"\s+", "", x) for x in NOMBRE.findall(l.split("=")[-1].replace(";", " ; "))]
            if len(nombres) >= 2:
                return " ; ".join(nombres), doute or ("" if len(nombres) == n else f"{len(nombres)} valeurs lues au lieu de {n}")
        return None, "liste non retrouvée"
    if g == "nombre":
        apres = texte.rsplit("=", 1)[-1] if "=" in texte else texte
        nombres = [re.sub(r"\s+", "", x) for x in NOMBRE.findall(apres)] or [re.sub(r"\s+", "", x) for x in NOMBRE.findall(texte)]
        if not nombres:
            return None, "aucun nombre lu"
        if valeur(nombres[0]) != valeur(nombres[-1]):
            # Plusieurs nombres différents après le dernier « = » : on propose le dernier, le professeur tranche.
            doute = doute or "plusieurs résultats possibles"
        return nombres[-1].rstrip(".,"), doute
    attendues = [cle(x) for x in bonne.split("|")]
    dernier = lignes[-1]
    if "=" in dernier and not any("=" in a for a in attendues):
        dernier = dernier.rsplit("=", 1)[-1]
    return dernier.strip(), doute


def juger(q: dict, rep: str | None) -> tuple[str | None, bool, bool]:
    """(réponse normalisée, juste ?, certain ?). Une réponse juste prend l'écriture du corrigé."""
    if rep is None or not str(rep).strip():
        return None, False, True
    bonne = q["bonne"]
    g = genre(bonne)
    if cle(rep) in [cle(x) for x in bonne.split("|")]:
        return bonne, True, True
    if g == "nombre":
        a, b = valeur(rep), valeur(bonne)
        if a is None:
            m = NOMBRE.findall(rep)
            a = valeur(m[-1]) if m else None
        if a is not None and a == b and not q.get("exacte"):
            return bonne, True, True
        certain = a is not None
    elif g == "liste":
        la, lb = [[valeur(x) for x in re.split(r"\s*(?:;|<|>)\s*", t) if x.strip()] for t in (rep, bonne)]
        if la == lb:
            return bonne, True, True
        certain = None not in la
    else:
        # Un mot ou une expression peut s'écrire autrement (6x + 9 + x²) : le code ne déclare pas faux tout seul.
        certain = False
        if len(cle(bonne)) >= 4 and any(len(cle(x)) >= 4 and cle(x) in cle(rep) for x in bonne.split("|")):
            return rep, False, False
    for p in q.get("pieges", {}):
        if cle(p) == cle(rep) or (g == "nombre" and valeur(p) is not None and valeur(p) == valeur(rep)):
            return p, False, True
    return str(rep).strip(), False, certain


def numero_lu(texte: str) -> str | None:
    """Le numéro de l'élève écrit en haut de la copie : « N° 12 », « Élève n° 007 », « Numéro : 3 »."""
    tete = " ".join(simple(texte).splitlines()[:8])
    tete = re.split(r"\b(?:ex(?:ercice|o)?)\b\s*\.?\s*(?:n\s*[°o]\s*)?\d", tete, flags=re.I)[0]
    m = re.search(r"(?:\bn\s*[°ºo]\s*|\bnum[ée]ro\s*)(?:d'[ée]l[èe]ve\s*)?[:.]?\s*(\d{1,3})\b", tete, re.I)
    if not m:  # « N. 032 », « N 004 », ou un nombre à trois chiffres seul sur la première ligne : le petit rond de n° est souvent mal lu
        ligne = next((l for l in simple(texte).splitlines() if l.strip()), "")
        m = re.search(r"^\W*n\s*[.,'*]?\s*(\d{1,3})\b", ligne, re.I) or re.search(r"(?<![\d/,])(\d{3})(?![\d/,])", ligne)
    return f"{int(m.group(1)):03d}" if m else None


# ------------------------------------------------------------ le devoir du professeur
def pieges_connus(q: dict, base_id: str) -> dict[str, str]:
    """Les mauvaises réponses qui trahissent une idée fausse connue, calculées depuis l'énoncé (fractions seulement)."""
    if not base_id.startswith("fractions-"):
        return {}
    p, t = {}, simple(q.get("texte", ""))
    m = re.search(r"(\d+)\s*/\s*(\d+)\s*([+\-−–])\s*(\d+)\s*/\s*(\d+)", t)
    if m:
        a, b, s, c, d = int(m[1]), int(m[2]), m[3], int(m[4]), int(m[5])
        n, e = (a + c, b + d) if s == "+" else (abs(a - c), abs(b - d))
        if e:
            p[f"{n}/{e}"] = "M2"
    elif re.search(r"d[ée]cima", t, re.I) and (m := re.search(r"(\d+)\s*/\s*(\d+)", t)):
        p[f"{m[1]},{m[2]}"] = "M6"
    if genre(q["bonne"]) == "liste":
        p[" ; ".join(reversed([x.strip() for x in re.split(r";|<|>", q["bonne"])]))] = "M1"
    return {k: v for k, v in p.items() if not (valeur(k) is not None and valeur(k) == valeur(q["bonne"]))}


def creer(d: dict) -> Path:
    """Écrit le sujet (evaluations/<id>.json) à partir de ce que le professeur a saisi. Lève ValueError avec un message clair."""
    titre = str(d.get("titre", "")).strip()
    if not titre:
        raise ValueError("Donnez un titre au devoir.")
    lignes = [q for q in d.get("questions", []) if str(q.get("repere", "")).strip() or str(q.get("bonne", "")).strip()]
    if not lignes:
        raise ValueError("Ajoutez au moins une question avec sa bonne réponse.")
    base_id = str(d.get("base", "") or "")
    base = json.loads((RACINE / "evaluations" / f"{base_id}.json").read_text(encoding="utf-8")) if base_id else None
    notions = dict(base["notions"]) if base else {}
    questions, vus = [], set()
    for i, q in enumerate(lignes, 1):
        r, bonne, notion = (str(q.get(k, "")).strip() for k in ("repere", "bonne", "notion"))
        ou = f"Question {r or i}"
        if not any(decouper_repere(r)):
            raise ValueError(f"{ou} : écrivez son numéro comme dans le devoir (1, 2a, 2b…).")
        if decouper_repere(r) in vus:
            raise ValueError(f"{ou} : ce numéro est utilisé deux fois.")
        vus.add(decouper_repere(r))
        if not bonne:
            raise ValueError(f"{ou} : la bonne réponse manque.")
        if not notion:
            raise ValueError(f"{ou} : choisissez la notion.")
        if base and notion not in notions:
            raise ValueError(f"{ou} : notion inconnue ({notion}).")
        if not base:  # matière sans carte des notions : la notion est le mot du professeur
            idn = next((k for k, v in notions.items() if cle(v["nom"]) == cle(notion)), None) or f"N{len(notions) + 1}"
            notions.setdefault(idn, {"nom": notion, "classe": str(d.get("niveau", "")) or "cours", "prerequis": []})
            notion = idn
        try:
            points = int(q.get("points") or 1)
        except (TypeError, ValueError):
            raise ValueError(f"{ou} : les points doivent être un nombre entier.") from None
        if points < 1:
            raise ValueError(f"{ou} : il faut au moins 1 point.")
        n = {"n": i, "repere": "".join(decouper_repere(r)), "notion": notion, "texte": str(q.get("texte", "")).strip(),
             "bonne": bonne, "points": points, "exacte": bool(q.get("exacte"))}
        n["pieges"] = pieges_connus(n, base_id)
        questions.append(n)
    ident = d.get("id") or "devoir-" + (re.sub(r"[^a-z0-9]+", "-", cle(re.sub(r"\s+", "-", titre))).strip("-")[:40] or "sans-titre")
    fichier = RACINE / "evaluations" / f"{ident}.json"
    if fichier.exists() and not d.get("id"):  # ne jamais écraser un autre sujet
        ident += time.strftime("-%m%d-%H%M%S")
        fichier = fichier.with_name(f"{ident}.json")
    ev = {"id": ident, "type": "manuscrit", "titre": titre, "niveau": d.get("niveau", "") or (base or {}).get("niveau", ""),
          "classe": str(d.get("classe", "")).strip(), "base": base_id, "juste_si_fragile": JUSTE_SI_FRAGILE,
          "notions": notions, "erreurs": dict(base["erreurs"]) if base else {}, "questions": questions}
    if not base:
        ev["ressources"] = f"perso/{ident}.json"
        (RACINE / "ressources" / "perso").mkdir(parents=True, exist_ok=True)
        ress = {"statut": "Conseils généraux : aucune fiche de cours n'existe encore pour cette matière.", "erreurs": {}, "notions": {
            k: {"titre": f"Rattrapage : {v['nom']}", "minutes": 20, "explication": f"Relis ton cours sur « {v['nom']} », puis la correction de ton devoir.",
                "exercice": "Refais sans regarder la correction : " + ", ".join("question " + q["repere"] for q in questions if q["notion"] == k) + "."}
            for k, v in notions.items()}}
        ecrire_sur(RACINE / "ressources" / ev["ressources"], json.dumps(ress, ensure_ascii=False, indent=1))
    else:
        import banque as B
        ev["ressources"] = B.ressources_pour(base).name
    ecrire_sur(fichier, json.dumps(ev, ensure_ascii=False, indent=1))
    return fichier


# ------------------------------------------------------------ lire et noter
def analyser(ev: dict, texte: str) -> list[dict]:
    p = passages(texte, [q["repere"] for q in ev["questions"]])
    reponses = []
    for q in ev["questions"]:
        lignes = p.get(q["repere"])
        rep, doute = finale(lignes, q["bonne"]) if lignes is not None else (None, "question non retrouvée sur la copie")
        norme, juste, certain = juger(q, rep)
        if rep is not None and not certain:
            doute = doute or "écriture différente du corrigé"
        if juste and not doute and cle(rep) not in [cle(x) for x in q["bonne"].split("|")] and re.search(r"(?<![\d/,])" + re.escape(cle(rep)) + r"(?![\d/,])", cle(q.get("texte", ""))):
            doute = "l'élève a peut-être recopié l'énoncé"  # « Écris 3/4 sous forme décimale » : 3/4 est égal à 0,75, mais ne répond pas
        if rep is not None and not juste and not doute and norme not in q["pieges"]:
            # Faux, mais pas une erreur connue : peut-être l'IA qui a mal lu. L'élève ne perd pas de point sans que le professeur l'ait vu.
            doute = "réponse fausse : vérifiez que l'IA a bien lu"
        reponses.append({"repere": q["repere"], "lu": rep or "", "passage": " / ".join(l for l in lignes or [] if l != "\u0000"),
                         "juste": juste, "doute": doute, "par": "ia"})
    return reponses


def resultat(ev: dict, copie: dict) -> dict:
    """Une copie, au format de scanner.corriger : le reste de la chaîne ne voit pas la différence."""
    details, erreurs, note, sur = [], {}, 0, 0
    par_repere = {r["repere"]: r for r in copie["reponses"]}
    for q in ev["questions"]:
        r = par_repere.get(q["repere"], {"lu": "", "juste": False, "doute": "question absente", "par": "ia"})
        norme, juste, _ = juger(q, r["lu"])
        if r.get("par") == "professeur":  # son choix passe avant le calcul
            juste = bool(r["juste"])
            norme = q["bonne"] if juste else (norme if norme != q["bonne"] else "(refusée par le professeur)")
        pts = q.get("points", 1)
        sur += pts
        note += pts if juste else 0
        code = None if juste or norme is None else q["pieges"].get(norme)
        if code:
            erreurs[code] = erreurs.get(code, 0) + 1
        a_verifier = bool(r.get("doute")) and not copie.get("valide") and r.get("par") != "professeur"
        details.append({"n": q["n"], "repere": q["repere"], "notion": q["notion"], "reponse": norme, "juste": juste, "erreur": code, "a_verifier": a_verifier})
    return {"numero": copie["numero"], "note": note, "sur": sur, "a_verifier": [d["n"] for d in details if d["a_verifier"]],
            "erreurs": erreurs, "details": details}


def noter(ev: dict, dossier: Path) -> dict:
    """Refait resultats.json depuis copies.json (ce que l'IA a lu, corrigé par le professeur)."""
    lect = json.loads((dossier / "copies.json").read_text(encoding="utf-8"))
    vus = set()
    for c in lect["copies"]:
        if c["numero"] in vus:
            raise ValueError(f"Deux copies ont le numéro {c['numero']} : donnez à chacune son numéro.")
        if not re.fullmatch(r"\d{1,4}", c["numero"]):
            raise ValueError(f"« {c['numero']} » n'est pas un numéro d'élève (chiffres seulement).")
        vus.add(c["numero"])
    copies = sorted(lect["copies"], key=lambda c: c["numero"])
    for c in copies:
        connues = {r["repere"]: r for r in c["reponses"]}
        if any(q["repere"] not in connues for q in ev["questions"]):  # question ajoutée au devoir après la lecture
            connues = {r["repere"]: r for r in analyser(ev, c["texte"])} | connues
        c["reponses"] = [connues[q["repere"]] for q in ev["questions"]]
        for q, r in zip(ev["questions"], c["reponses"]):
            if r.get("par") != "professeur":
                r["juste"] = juger(q, r["lu"])[1]
    ecrire_sur(dossier / "copies.json", json.dumps(lect, ensure_ascii=False, indent=1))
    bilan = {"evaluation": ev["id"], "nb_copies": len(copies), "source": "copies écrites à la main, lues par l'IA locale" + lect.get("note", ""),
             "durees_validation_s": {c["numero"]: c["secondes"] for c in copies}, "eleves": [resultat(ev, c) for c in copies]}
    # Les paquets d'un numéro qui n'existe plus (copie renumérotée) ne doivent pas rester.
    for f in (dossier / "paquets").glob("*.relais.json"):
        if f.name.split(".")[0] not in vus:
            f.unlink()
    ecrire_sur(dossier / "resultats.json", json.dumps(bilan, ensure_ascii=False, indent=2))
    return bilan


def redresser_photo(source: Path, sortie: Path) -> None:
    """Remet la photo à l'endroit (le téléphone note le sens dans le fichier) et la réduit."""
    from PIL import Image, ImageOps
    img = ImageOps.exif_transpose(Image.open(source)).convert("RGB")
    img.thumbnail((1800, 1800))
    img.save(sortie, "JPEG", quality=88)


def trier(photos) -> list[Path]:
    """Dans l'ordre des noms, « copie 2 » avant « copie 10 »."""
    return sorted((f for f in photos if f.suffix.lower() in PHOTOS),
                  key=lambda f: [(0, int(x), "") if x.isdigit() else (1, 0, x) for x in re.split(r"(\d+)", f.name.lower())])


def couper_vide(photo: Path, lettre: int = 18) -> None:
    """Garde seulement la zone écrite : le temps de lecture dépend de la taille de l'image.
    Dans le doute (peu d'écriture trouvée), la photo reste entière."""
    import cv2
    import numpy as np
    img = cv2.imdecode(np.fromfile(str(photo), np.uint8), cv2.IMREAD_COLOR)
    gris = cv2.cvtColor(img, cv2.COLOR_BGR2GRAY)
    h, w = gris.shape
    fond = cv2.medianBlur(cv2.resize(gris, (w // 4, h // 4)), 31)
    encre = (cv2.subtract(cv2.resize(fond, (w, h)), gris) > 35).astype(np.uint8)
    n, _, st, _ = cv2.connectedComponentsWithStats(encre, connectivity=8)
    # Des morceaux de la taille d'une lettre : ni le grain du papier, ni les lignes du cahier, ni le bord de la feuille.
    lettres = [s for s in st[1:] if 10 <= s[3] <= h // 8 and 2 <= s[2] <= w // 3 and s[4] >= 25]
    # Une lettre touche rarement le bord de la photo, et elle a des voisines : le reste est de la table ou une ombre.
    lettres = [s for s in lettres if s[0] > 2 and s[1] > 2 and s[0] + s[2] < w - 2 and s[1] + s[3] < h - 2]
    centres = np.array([(s[0] + s[2] / 2, s[1] + s[3] / 2) for s in lettres]).reshape(-1, 2)
    lettres = [s for s, c in zip(lettres, centres) if (np.abs(centres - c).max(axis=1) < max(w, h) / 12).sum() >= 5]
    if len(lettres) < 15:
        return
    m = max(w, h) // 30
    x0, y0 = max(0, min(s[0] for s in lettres) - m), max(0, min(s[1] for s in lettres) - m)
    x1, y1 = min(w, max(s[0] + s[2] for s in lettres) + m), min(h, max(s[1] + s[3] for s in lettres) + m)
    img = img[y0:y1, x0:x1]
    # L'écriture garde une taille lisible (18 points de haut ; plus pour une image de webcam, moins nette), sans donner à l'IA une image plus grande que nécessaire.
    k = min(1.0 if lettre <= 18 else 1.6, COTE / max(img.shape[:2]), max(lettre / float(np.median([s[3] for s in lettres])), 50 * lettre / max(img.shape[:2])))
    if abs(k - 1) > 0.02:
        img = cv2.resize(img, None, fx=k, fy=k, interpolation=cv2.INTER_AREA if k < 1 else cv2.INTER_CUBIC)
    cv2.imencode(".jpg", img, [cv2.IMWRITE_JPEG_QUALITY, 90])[1].tofile(str(photo))


def lister(dossier: Path) -> list[Path]:
    return trier(dossier.iterdir())


def lire(ev: dict, photos: list[Path], dossier: Path, pages: int = 1, moteur=None, ajouter: bool = False) -> dict:
    """Lit toutes les copies. Les photos déjà lues (même fichier) ne sont pas relues.
    ajouter : garder aussi les copies lues avant, même si leurs photos ne sont pas dans la liste."""
    (dossier / "copies").mkdir(parents=True, exist_ok=True)
    cache_f, cache = dossier / "lectures-ia.jsonl", {}
    if cache_f.exists():
        for l in cache_f.read_text(encoding="utf-8").splitlines():
            try:
                x = json.loads(l)
                cache[x["photo"]] = x
            except (ValueError, KeyError):
                continue
    ancien = {}
    if (dossier / "copies.json").exists():  # garder le travail du professeur sur les copies déjà relues
        ancien = {c["photos"]: c for c in json.loads((dossier / "copies.json").read_text(encoding="utf-8"))["copies"] if c.get("photos")}
    empreinte = {f: hashlib.sha1(f.read_bytes()).hexdigest()[:16] for f in photos}
    a_lire = [f for f in photos if empreinte[f] not in cache]
    demarre = None
    try:
        if a_lire:
            if moteur is None:
                from lecteur_ia import Moteur
                print("Je démarre l'IA de lecture (sur ce PC, sans Internet)…", flush=True)
                moteur = demarre = Moteur(MODELE, MATERIEL, cote_max=COTE, contexte=6144).__enter__()
            temp = dossier / "en-cours.jpg"
            for i, f in enumerate(a_lire, 1):
                print(f"Copie {i} sur {len(a_lire)} : je lis {f.name}…", flush=True)
                redresser_photo(f, temp)
                couper_vide(temp, 27 if f.name.startswith("page-") else 18)  # page-… : prise par camera_copies.py
                consigne = moteur.consigne_transcrire if getattr(moteur, "nom", "") == "glm-ocr" else CONSIGNE
                texte, s, _ = moteur.lire(temp, consigne, 1200)
                x = {"photo": empreinte[f], "texte": texte, "secondes": round(s, 1)}
                cache[empreinte[f]] = x
                with open(cache_f, "a", encoding="utf-8") as j:
                    j.write(json.dumps(x, ensure_ascii=False) + "\n")
                    j.flush()
                    os.fsync(j.fileno())
            temp.unlink(missing_ok=True)
    finally:
        if demarre is not None:
            demarre.__exit__()
    groupes = [photos[i:i + pages] for i in range(0, len(photos), pages)]
    idents = {"+".join(empreinte[f] for f in g) for g in groupes}
    copies = [c for i, c in ancien.items() if i not in idents] if ajouter else []
    if ancien and not ajouter and not set(ancien) <= idents:  # on recommence : le travail du professeur reste dans un fichier à côté
        (dossier / f"copies-avant-{time.strftime('%Y%m%d-%H%M%S')}.json").write_text((dossier / "copies.json").read_text(encoding="utf-8"), encoding="utf-8")
    pris = {c["numero"] for c in copies} | {ancien[i]["numero"] for i in idents if i in ancien}
    for g in groupes:
        ident = "+".join(empreinte[f] for f in g)
        if ident in ancien:
            copies.append(ancien[ident])
            continue
        texte = "\n".join(cache[empreinte[f]]["texte"] for f in g)
        num = numero_lu(texte)
        sur = num is not None and num not in pris
        if not sur:
            num = next(f"{k:03d}" for k in range(1, 1000) if f"{k:03d}" not in pris)
        pris.add(num)
        images = []
        for k, f in enumerate(g, 1):
            nom = f"copies/{empreinte[f]}.jpg"
            redresser_photo(f, dossier / nom)
            images.append(nom)
        copies.append({"numero": num, "numero_lu": sur, "photos": ident, "images": images, "texte": texte, "valide": False,
                       "secondes": round(sum(cache[empreinte[f]]["secondes"] for f in g), 1), "reponses": analyser(ev, texte)})
    copies.sort(key=lambda c: c["numero"])
    ecrire_sur(dossier / "copies.json", json.dumps({"evaluation": ev["id"], "copies": copies}, ensure_ascii=False, indent=1))
    return noter(ev, dossier)


def lire_sujet(photo: Path) -> list[dict]:
    """Pré-remplit la liste des questions depuis la photo du sujet. Le professeur relit, et donne les réponses."""
    import tempfile
    from lecteur_ia import Moteur
    with tempfile.TemporaryDirectory() as t:
        img = Path(t) / "sujet.jpg"
        redresser_photo(photo, img)
        with Moteur("gemma4-e2b", "vulkan") as m:  # GLM-OCR recopie mais ne sait pas faire une liste de questions
            lu, _, _ = m.lire(img, CONSIGNE_SUJET, 1200)
    m = re.search(r"\[.*\]", lu, flags=re.S)
    try:
        qs = json.loads(m.group(0)) if m else []
    except json.JSONDecodeError:
        qs = [{"repere": a, "texte": b} for a, b in re.findall(r'"repere"\s*:\s*"([^"]*)"\s*,\s*"texte"\s*:\s*"((?:[^"\\]|\\.)*)"', lu)]
    return [{"repere": "".join(decouper_repere(str(q.get("repere", "")))), "texte": simple(str(q.get("texte", ""))).strip()} for q in qs if isinstance(q, dict)]


def main() -> None:
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("action", choices=["sujet", "creer", "lire", "noter"])
    p.add_argument("--photo")
    p.add_argument("--devoir")
    p.add_argument("--evaluation")
    p.add_argument("--photos")
    p.add_argument("--dossier")
    p.add_argument("--ajouter", action="store_true", help="garder les copies déjà lues de ce devoir")
    p.add_argument("--pages", type=int, default=1, help="nombre de photos par copie (pages)")
    a = p.parse_args()
    try:
        if a.action == "sujet":
            print("QUESTIONS " + json.dumps(lire_sujet(Path(a.photo)), ensure_ascii=False))
        elif a.action == "creer":
            print("DEVOIR " + str(creer(json.loads(Path(a.devoir).read_text(encoding="utf-8")))))
        else:
            ev = json.loads(Path(a.evaluation).read_text(encoding="utf-8"))
            dossier = Path(a.dossier) if a.dossier else RACINE / "resultats" / ev["id"]
            if a.action == "lire":
                src = Path(a.photos)  # un dossier, ou un fichier texte avec une photo par ligne
                photos = lister(src) if src.is_dir() else trier(Path(l) for l in src.read_text(encoding="utf-8").splitlines() if l.strip())
                if not photos:
                    raise ValueError("Aucune photo dans ce dossier (jpg, png ou webp).")
                if len(photos) % max(1, a.pages):
                    raise ValueError(f"{len(photos)} photos ne se partagent pas en copies de {a.pages} pages. Vérifiez les photos.")
                b = lire(ev, photos, dossier, max(1, a.pages), ajouter=a.ajouter)
            else:
                b = noter(ev, dossier)
            v = sum(1 for e in b["eleves"] if e["a_verifier"])
            n = b["nb_copies"]
            print(f"{n} copie{'s' if n > 1 else ''} lue{'s' if n > 1 else ''}, {v} à vérifier.")
    except (ValueError, FileNotFoundError, RuntimeError, TimeoutError) as e:
        print(str(e))
        sys.exit(1)


if __name__ == "__main__":
    main()
