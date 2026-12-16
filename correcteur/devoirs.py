"""Fabrique des devoirs d'entrainement adaptes a chaque eleve, et une mini-feuille d'interrogation pour la classe.

Les feuilles ont la presentation des devoirs de lycee : en-tete (etablissement, annee scolaire,
classe, duree), titre encadre, exercices notes sur 20 (vrai ou faux, tableau a choix A/B/C,
relier, situation), puis un corrige separe. Elles se photocopient en noir et blanc.

Chaque devoir vise les notions que l'eleve n'a pas acquises, en commencant par la vraie cause de
ses erreurs. Les questions sont fabriquees par les generateurs de prochain_controle.py : la bonne
reponse est calculee, et chaque mauvaise reponse proposee correspond a une idee fausse connue,
expliquee dans le corrige.

La mini-feuille d'interrogation (10 min, sur 10) porte sur les lacunes de toute la classe. Elle a
deux sujets, A et B, sur la meme page A4 a couper en deux, pour que deux voisins n'aient pas le
meme. Le corrige du professeur est en derniere page.

Utilisation :
  python devoirs.py --evaluation evaluations/fractions-6e-01.json --resultats resultats/demo-6eB/resultats.json
Sorties dans le dossier de la classe, sous-dossier entrainement/ :
  devoir-<eleve>.pdf, devoirs-classe.pdf (tous les devoirs, a imprimer d'un coup), interrogation.pdf
"""
from __future__ import annotations

import argparse
import datetime as dt
import json
import random
import re
from collections import Counter
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

import diagnostic as D
import feuille as F
import prochain_controle as P

RACINE = Path(__file__).resolve().parent
S = 2                  # finesse du dessin : 2 points par unite
LARGEUR, HAUTEUR = 1000, 1414   # une page A4, en unites
MARGE = 70
LETTRES = "ABCD"


def police(taille: float, style: str = "") -> ImageFont.FreeTypeFont:
    """Times, comme les devoirs tapes a la machine ; sinon la police du projet."""
    nom = {"": "times.ttf", "b": "timesbd.ttf", "i": "timesi.ttf", "bi": "timesbi.ttf"}[style]
    try:
        return ImageFont.truetype(nom, int(taille * S))
    except OSError:
        return F._police(int(taille * S), "b" in style)


class Document:
    """Des pages A4 en noir et blanc, remplies de haut en bas."""

    def __init__(self, hauteur: int = HAUTEUR):
        self.pages: list[Image.Image] = []
        self.hauteur = hauteur
        self.nouvelle()

    def nouvelle(self) -> None:
        self.img = Image.new("L", (LARGEUR * S, self.hauteur * S), 255)
        self.d = ImageDraw.Draw(self.img)
        self.pages.append(self.img)
        self.y = 60

    def place(self, h: float) -> None:
        """Passe a la page suivante s'il ne reste pas h unites."""
        if self.y + h > self.hauteur - 60:
            self.nouvelle()

    def texte(self, x: float, y: float, t: str, f, gris: int = 0) -> None:
        self.d.text((x * S, y * S), t, font=f, fill=gris)

    def long(self, t: str, f) -> float:
        return self.d.textlength(t, font=f) / S

    def couper(self, t: str, f, largeur: float) -> list[str]:
        lignes, ligne = [], ""
        for mot in t.split():
            essai = (ligne + " " + mot).strip()
            if self.long(essai, f) > largeur and ligne:
                lignes.append(ligne)
                ligne = mot
            else:
                ligne = essai
        return lignes + [ligne] if ligne else lignes or [""]

    def trait(self, x1, y1, x2, y2, ep: float = 1, gris: int = 0) -> None:
        self.d.line([(x1 * S, y1 * S), (x2 * S, y2 * S)], fill=gris, width=max(1, int(ep * S)))

    def cadre(self, x1, y1, x2, y2, ep: float = 1) -> None:
        self.d.rectangle([x1 * S, y1 * S, x2 * S, y2 * S], outline=0, width=max(1, int(ep * S)))

    def paragraphe(self, x: float, t: str, f, largeur: float, interligne: float = 1.25, gris: int = 0) -> None:
        taille = f.size / S
        for l in self.couper(t, f, largeur):
            self.place(taille * interligne)
            self.texte(x, self.y, l, f, gris)
            self.y += taille * interligne

    def souligne(self, x: float, t: str, f) -> None:
        taille = f.size / S
        self.texte(x, self.y, t, f)
        self.trait(x, self.y + taille * 1.05, x + self.long(t, f), self.y + taille * 1.05, 0.8)

    def tableau(self, x: float, largeurs: list[float], lignes: list[list[str]], f, fe, centrer: set[int] = frozenset()) -> None:
        """Un tableau a bordures ; la premiere ligne est l'en-tete, en gras."""
        taille = f.size / S
        for i, ligne in enumerate(lignes):
            pf = fe if i == 0 else f
            cellules = [self.couper(c, pf, w - 16) for c, w in zip(ligne, largeurs)]
            h = max(len(c) for c in cellules) * taille * 1.22 + 14
            self.place(h)
            xx = x
            for j, (c, w) in enumerate(zip(cellules, largeurs)):
                self.cadre(xx, self.y, xx + w, self.y + h)
                yy = self.y + (h - len(c) * taille * 1.22) / 2 + 1
                for l in c:
                    dx = (w - self.long(l, pf)) / 2 if j in centrer or i == 0 else 8
                    self.texte(xx + dx, yy, l, pf)
                    yy += taille * 1.22
                xx += w
            self.y += h

    def pdf(self, chemin: Path, autres: list[Image.Image] | None = None) -> None:
        pages = self.pages + (autres or [])
        pages[0].save(chemin, save_all=True, append_images=pages[1:], resolution=200.0)


# ---------- Les questions

def option(q: dict, lettre: str) -> str:
    return q["options"][LETTRES.index(lettre)]


def affirmation(q: dict, reponse: str) -> str | None:
    """La question devenue une phrase a juger vraie ou fausse, avec la reponse proposee."""
    t = q["texte"]
    m = re.match(r"Complète : (.+) = \?/(\d+)$", t)
    if m:
        return f"{m.group(1)} = {reponse}/{m.group(2)}"
    if t.endswith(" = ?"):
        return t[:-1] + reponse
    m = re.match(r"Dans la fraction (\S+), quel est le dénominateur \?", t)
    if m:
        return f"Dans la fraction {m.group(1)}, le dénominateur est {reponse}."
    m = re.match(r"Quelle est la plus (grande|petite) fraction \?", t)
    if m:
        return f"Parmi {' ; '.join(sorted(q['options']))}, la plus {m.group(1)} est {reponse}."
    m = re.match(r"Quelle est la forme simplifiée de (\S+) \?", t)
    if m:
        return f"La forme simplifiée de {m.group(1)} est {reponse}."
    m = re.match(r"Combien font (\S+) de (\d+) (.+) \?", t)
    if m:
        return f"{m.group(1)} de {m.group(2)} {m.group(3)}, cela fait {reponse} {m.group(3)}."
    m = re.match(r"(\S+) s'écrit aussi :", t)
    if m:
        return f"La fraction {m.group(1)} s'écrit aussi {reponse}."
    m = re.match(r"(.+)\. Quelle fraction (du|de la) (.+) a été prise \?", t)
    if m:
        return f"{m.group(1)}. La fraction {m.group(2)} {m.group(3)} prise est {reponse}."
    return None


def valeur(t: str):
    """La valeur d'une reponse (3/4, 0,75 ou 6), pour comparer deux ecritures d'un meme nombre."""
    from fractions import Fraction
    t = t.strip()
    try:
        if "/" in t:
            a, b = t.split("/")
            return Fraction(int(a), int(b)) if int(b) else t
        return Fraction(t.replace(",", "."))
    except ValueError:
        return t


def paire(q: dict) -> tuple[str, str] | None:
    """Pour l'exercice « relier » : l'expression a gauche, la bonne reponse a droite."""
    t, b = q["texte"], option(q, q["bonne"])
    m = re.match(r"Complète : (.+) = \?/(\d+)$", t)
    if m:
        return f"Le nombre qui manque : {m.group(1)} = …/{m.group(2)}", b
    if t.endswith(" = ?"):
        return t[:-4], b
    m = re.match(r"Quelle est la forme simplifiée de (\S+) \?", t)
    if m:
        return f"La forme simplifiée de {m.group(1)}", b
    m = re.match(r"Combien font (\S+) de (\d+) (.+) \?", t)
    if m:
        return f"{m.group(1)} de {m.group(2)} {m.group(3)}", b
    m = re.match(r"(\S+) s'écrit aussi :", t)
    if m:
        return f"{m.group(1)} en écriture décimale", b
    return None


def tirer(rng: random.Random, notion: str, deja: set) -> dict:
    """Une question nouvelle sur la notion (jamais deux fois le meme enonce dans un devoir)."""
    for _ in range(30):
        q = P.GENERATEURS[notion](rng, 0)
        if q["texte"] + "|".join(sorted(q["options"])) not in deja:
            break
    deja.add(q["texte"] + "|".join(sorted(q["options"])))
    return q


def cycle(notions: list[str], n: int) -> list[str]:
    return [notions[i % len(notions)] for i in range(n)]


def profondeur(ev: dict, n: str) -> int:
    p = ev["notions"][n]["prerequis"]
    return 0 if not p else 1 + max(profondeur(ev, x) for x in p)


def cibles(ev: dict, diag: dict) -> tuple[list[str], bool]:
    """Les notions a travailler : la vraie cause d'abord, puis les autres non acquises, des plus anciennes aux plus recentes.
    Si tout est acquis : les notions de la classe actuelle, pour s'approfondir."""
    faibles = [n for n, m in diag["maitrise"].items() if m["etat"] != "acquise"]
    cause = diag["cause"]["notion"] if diag["cause"] else None
    faibles.sort(key=lambda n: (n != cause, profondeur(ev, n), n))
    if faibles:
        # Avec une ou deux lacunes seulement, le devoir serait repetitif : on ajoute les notions les plus avancees.
        autres = sorted((n for n in ev["notions"] if n not in faibles), key=lambda n: (-profondeur(ev, n), n))
        return faibles + autres[:max(0, 3 - len(faibles))], False
    niveau = ev.get("niveau", "")
    hautes = [n for n, x in ev["notions"].items() if x["classe"] == niveau] or list(ev["notions"])
    return sorted(hautes, key=lambda n: (-profondeur(ev, n), n)), True


# ---------- Le devoir d'un eleve

def composer_devoir(ev: dict, ress: dict, notions: list[str], rng: random.Random) -> dict:
    deja: set = set()
    # Exercice 1 : vrai ou faux (4 points). La moitie environ est fausse, avec une idee fausse connue.
    vf = []
    for n in cycle(notions, 4):
        for _ in range(10):
            q = tirer(rng, n, deja)
            vrai = rng.random() < 0.5
            pieges = [l for l in q["pieges"] if l != q["bonne"]]
            lettre = q["bonne"] if vrai or not pieges else rng.choice(pieges)
            texte = affirmation(q, option(q, lettre))
            if texte:
                break
        vf.append({"texte": texte, "vrai": lettre == q["bonne"], "juste": option(q, q["bonne"]), "idee": ev["erreurs"].get(q["pieges"].get(lettre, ""), "")})
    # Exercice 2 : tableau A / B / C (6 points).
    qcm = []
    for n in cycle(notions, 4):
        q = tirer(rng, n, deja)
        mauvaises = [l for l in q["pieges"] if l != q["bonne"]] + [l for l in LETTRES if l != q["bonne"] and l not in q["pieges"]]
        choix = [q["bonne"]] + mauvaises[:2]
        rng.shuffle(choix)
        qcm.append({"texte": q["texte"], "options": [option(q, l) for l in choix], "bonne": "ABC"[choix.index(q["bonne"])],
                    "idees": {"ABC"[i]: ev["erreurs"][q["pieges"][l]] for i, l in enumerate(choix) if l in q["pieges"] and q["pieges"][l] in ev["erreurs"]}})
    # Exercice 3 : relier (4 points), avec une reponse en trop qui est un piege.
    possibles = [n for n in notions if n in ("N5", "N6", "N7", "N8", "N9", "N10")] or ["N5", "N6", "N8", "N10"]
    gauche, droite, pieges = [], [], []
    for n in cycle(possibles, 40):
        if len(gauche) == 4:
            break
        q = tirer(rng, n, deja)
        p = paire(q)
        # Deux reponses de meme valeur (1/3 et 2/6) rendraient l'exercice ambigu.
        if not p or any(valeur(p[1]) == valeur(x) for x in droite):
            continue
        gauche.append(p[0])
        droite.append(p[1])
        pieges += [option(q, l) for l in q["pieges"]]
    # La reponse en trop : un piege dont la valeur ne correspond a aucune expression de la colonne A.
    piege = next((x for x in pieges if all(valeur(x) != valeur(d) for d in droite)), None)
    colonne = droite + ([piege] if piege else [])
    rng.shuffle(colonne)
    relier = {"gauche": gauche, "droite": colonne, "solution": [colonne.index(b) for b in droite]}
    # Exercice 4 : situation (6 points), tiree du rattrapage de la notion la plus importante.
    n = next((x for x in notions if x in ress["notions"]), notions[0])
    r = ress["notions"].get(n, {})
    morceaux = [m.strip().rstrip(".") for m in re.split(r"\s*;\s*", r.get("exercice", "")) if m.strip()]
    consigne = ""
    if len(morceaux) == 1:
        consigne, morceaux = morceaux[0] + ".", []
    elif morceaux and ":" in morceaux[0]:
        # « Écris en nombre décimal : 1/4 ; 3/10 » : la consigne une fois, puis les questions.
        consigne, morceaux[0] = [x.strip() for x in morceaux[0].split(":", 1)]
        consigne += " :"
    situation = {"notion": n, "nom": ev["notions"][n]["nom"], "classe": ev["notions"][n]["classe"], "consigne": consigne,
                 "items": morceaux, "methode": r.get("explication", "")}
    return {"vf": vf, "qcm": qcm, "relier": relier, "situation": situation}


def en_tete(doc: Document, etablissement: str, annee: str, classe: str, duree: str, matiere: str, titre: str, eleve: str) -> None:
    pt, pb = police(15), police(15, "b")
    doc.texte(MARGE, doc.y, "Établissement : " + (etablissement or "……………………………………"), pt)
    doc.texte(LARGEUR - MARGE - doc.long("Année scolaire : " + annee, pb), doc.y, "Année scolaire : " + annee, pb)
    doc.y += 24
    doc.texte(MARGE, doc.y, "Classe : " + classe, pb)
    doc.texte(LARGEUR - MARGE - doc.long("Durée : " + duree, pb), doc.y, "Durée : " + duree, pb)
    doc.y += 36
    grand = police(26, "b")
    l = doc.long(matiere, grand) + 70
    x = (LARGEUR - l) / 2
    doc.cadre(x, doc.y, x + l, doc.y + 52, 1.2)
    doc.cadre(x + 4, doc.y + 4, x + l - 4, doc.y + 48, 0.6)
    doc.texte(x + 35, doc.y + 11, matiere, grand)
    doc.y += 72
    st = police(17, "b")
    doc.souligne((LARGEUR - doc.long(titre, st)) / 2, titre, st)
    doc.y += 34
    doc.texte(MARGE, doc.y, "Nom et prénoms : ……………………………………………………", pt)
    doc.texte(LARGEUR - MARGE - doc.long(f"Élève n° {eleve}", pb), doc.y, f"Élève n° {eleve}", pb)
    doc.y += 28
    doc.texte(MARGE, doc.y, "NB : l'élève traitera tous les exercices sur sa feuille de copie.", police(14, "bi"))
    doc.y += 34


def titre_exercice(doc: Document, numero: int, points: str, consigne: str) -> None:
    doc.place(80)
    f = police(16, "b")
    t = f"EXERCICE {numero}"
    doc.souligne(MARGE, t, f)
    doc.texte(MARGE + doc.long(t, f) + 6, doc.y, f"({points})", police(16))
    doc.y += 24
    doc.paragraphe(MARGE, consigne, police(15, "b"), LARGEUR - 2 * MARGE)
    doc.y += 8


def dessiner_devoir(doc: Document, dv: dict, intro: str) -> None:
    pt = police(15)
    doc.paragraphe(MARGE, intro, police(14, "i"), LARGEUR - 2 * MARGE)
    doc.y += 12
    titre_exercice(doc, 1, "4 points", "Recopie le numéro de chaque affirmation suivi de Vrai ou de Faux.")
    doc.tableau(MARGE, [60, LARGEUR - 2 * MARGE - 60], [["N°", "AFFIRMATIONS"]] + [[str(i + 1), a["texte"]] for i, a in enumerate(dv["vf"])], pt, police(15, "b"), {0})
    doc.y += 22
    titre_exercice(doc, 2, "6 points", "Recopie le numéro de chaque proposition suivi de la lettre A, B ou C qui donne une affirmation correcte.")
    w = LARGEUR - 2 * MARGE
    doc.tableau(MARGE, [45, w - 45 - 3 * 125, 125, 125, 125], [["N°", "Propositions", "A", "B", "C"]] +
                [[str(i + 1), q["texte"]] + q["options"] for i, q in enumerate(dv["qcm"])], pt, police(15, "b"), {0, 2, 3, 4})
    doc.y += 22
    r = dv["relier"]
    titre_exercice(doc, 3, "4 points", "Relie chaque élément de la colonne A à l'élément de la colonne B qui lui correspond. Une réponse de la colonne B est en trop.")
    hauteur = max(len(r["gauche"]), len(r["droite"])) * 34 + 40
    doc.place(hauteur)
    pb = police(16, "b")
    doc.texte(300 - doc.long("A", pb) / 2, doc.y, "A", pb)
    doc.texte(690 - doc.long("B", pb) / 2, doc.y, "B", pb)
    y0 = doc.y + 34
    for i, t in enumerate(r["gauche"]):
        y = y0 + i * 34
        doc.texte(450 - doc.long(f"{i + 1}. {t}", pt), y, f"{i + 1}. {t}", pt)
        doc.texte(462, y - 4, "•", police(20, "b"))
    for i, t in enumerate(r["droite"]):
        y = y0 + i * 34
        doc.texte(600, y - 4, "•", police(20, "b"))
        doc.texte(620, y, f"{'abcde'[i]})  {t}", pt)
    doc.y += hauteur + 6
    s = dv["situation"]
    titre_exercice(doc, 4, "6 points", f"Situation : pour préparer le prochain devoir, ton professeur te demande de t'entraîner sur « {s['nom'].lower()} ».")
    if s["consigne"]:
        doc.paragraphe(MARGE + 10, s["consigne"], pt, LARGEUR - 2 * MARGE - 10)
    for i, t in enumerate(s["items"]):
        doc.paragraphe(MARGE + 10, f"{i + 1}. {t}", pt, LARGEUR - 2 * MARGE - 10, 1.45)


def dessiner_corrige(doc: Document, dv: dict, eleve: str, titre: str) -> None:
    pt, pb, pi = police(14.5), police(14.5, "b"), police(13.5, "i")
    grand = police(22, "b")
    t = "CORRIGÉ"
    doc.texte((LARGEUR - doc.long(t, grand)) / 2, doc.y, t, grand)
    doc.y += 34
    doc.paragraphe(MARGE, f"{titre}, élève n° {eleve}. À regarder seulement après avoir fini. Compte tes points sur 20.", pi, LARGEUR - 2 * MARGE)
    doc.y += 10
    w = LARGEUR - 2 * MARGE - 20

    def bloc(titre_b: str) -> None:
        doc.place(60)
        doc.y += 8
        doc.souligne(MARGE, titre_b, police(15.5, "b"))
        doc.y += 26
    bloc("Exercice 1 (1 point par réponse juste)")
    for i, a in enumerate(dv["vf"]):
        doc.paragraphe(MARGE + 10, f"{i + 1} : {'Vrai' if a['vrai'] else 'Faux'}" + ("" if a["vrai"] else f" (la bonne réponse est {a['juste']})"), pb, w)
        if not a["vrai"] and a["idee"]:
            doc.paragraphe(MARGE + 30, "Le piège : " + a["idee"].lower() + ".", pi, w - 20, gris=60)
    bloc("Exercice 2 (1,5 point par réponse juste)")
    for i, q in enumerate(dv["qcm"]):
        doc.paragraphe(MARGE + 10, f"{i + 1} : {q['bonne']}  ({q['options']['ABC'.index(q['bonne'])]})", pb, w)
        for l, idee in sorted(q["idees"].items()):
            doc.paragraphe(MARGE + 30, f"Si tu as mis {l} : {idee.lower()}.", pi, w - 20, gris=60)
    bloc("Exercice 3 (1 point par flèche juste)")
    r = dv["relier"]
    doc.paragraphe(MARGE + 10, "   ".join(f"{i + 1} → {'abcde'[k]}" for i, k in enumerate(r["solution"])), pb, w)
    reste = [r["droite"][k] for k in range(len(r["droite"])) if k not in r["solution"]]
    if reste:
        doc.paragraphe(MARGE + 30, f"La réponse en trop était « {reste[0]} » : c'est le résultat d'une erreur fréquente.", pi, w - 20, gris=60)
    bloc("Exercice 4 (6 points)")
    s = dv["situation"]
    doc.paragraphe(MARGE + 10, f"Notion travaillée : {s['nom']} ({s['classe']}).", pb, w)
    if s["methode"]:
        doc.paragraphe(MARGE + 10, "La méthode : " + s["methode"], pt, w)
    doc.paragraphe(MARGE + 10, "Vérifie chaque réponse avec la méthode. Si tu bloques encore, montre ta copie à ton professeur.", pi, w)


def pied(doc: Document, texte: str) -> None:
    for img in doc.pages:
        d = ImageDraw.Draw(img)
        f = police(11, "i")
        d.text((MARGE * S, (doc.hauteur - 40) * S), texte, font=f, fill=110)


# ---------- La mini-feuille d'interrogation

def composer_interro(ev: dict, poids: Counter, rng: random.Random, nb: int = 5) -> list[dict]:
    ordre = [n for n, _ in poids.most_common()] or list(ev["notions"])
    retenues = ordre[:3]
    deja: set = set()
    qs = []
    for n in sorted(cycle(retenues, nb), key=lambda x: (profondeur(ev, x), x)):
        q = tirer(rng, n, deja)
        mauvaises = [l for l in q["pieges"] if l != q["bonne"]] + [l for l in LETTRES if l != q["bonne"] and l not in q["pieges"]]
        choix = [q["bonne"]] + mauvaises[:2]
        rng.shuffle(choix)
        qs.append({"texte": q["texte"], "options": [option(q, l) for l in choix], "bonne": "ABC"[choix.index(q["bonne"])],
                   "idees": {"ABC"[i]: ev["erreurs"][q["pieges"][l]] for i, l in enumerate(choix) if l in q["pieges"] and q["pieges"][l] in ev["erreurs"]}})
    return qs


def dessiner_interro(doc: Document, y0: float, sujet: str, qs: list[dict], etablissement: str, classe: str, matiere: str) -> None:
    pt, pb = police(14.5), police(14.5, "b")
    doc.y = y0
    doc.texte(MARGE, doc.y, "Établissement : " + (etablissement or "……………………………"), pt)
    doc.texte(LARGEUR - MARGE - doc.long(f"Sujet {sujet}", pb), doc.y, f"Sujet {sujet}", pb)
    doc.y += 30
    grand = police(20, "b")
    t = "INTERROGATION ÉCRITE"
    l = doc.long(t, grand) + 40
    doc.cadre((LARGEUR - l) / 2, doc.y - 6, (LARGEUR + l) / 2, doc.y + 32, 1)
    doc.texte((LARGEUR - l) / 2 + 20, doc.y, t, grand)
    doc.y += 44
    ligne = f"{matiere}   —   Classe : {classe}   —   Durée : 10 min"
    doc.texte((LARGEUR - doc.long(ligne, pb)) / 2, doc.y, ligne, pb)
    doc.y += 32
    doc.texte(MARGE, doc.y, "Nom et prénoms : ……………………………………………   N° : ……", pt)
    doc.texte(LARGEUR - MARGE - doc.long("Note : ……… / 10", pb), doc.y, "Note : ……… / 10", pb)
    doc.y += 30
    doc.texte(MARGE, doc.y, "Entoure la lettre de la bonne réponse. (2 points par question)", police(14, "bi"))
    doc.y += 30
    for i, q in enumerate(qs):
        for j, l in enumerate(doc.couper(f"{i + 1}. {q['texte']}", pt, LARGEUR - 2 * MARGE)):
            doc.texte(MARGE + (0 if j == 0 else 18), doc.y, l, pt)
            doc.y += 20
        x = MARGE + 30
        for k, o in enumerate(q["options"]):
            t = f"{'ABC'[k]})  {o}"
            doc.texte(x, doc.y, t, pt)
            x += max(200, doc.long(t, pt) + 40)
        doc.y += 30


# ---------- Programme

def main() -> None:
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--evaluation", required=True)
    p.add_argument("--resultats", required=True)
    p.add_argument("--classe", default="")
    p.add_argument("--etablissement", default="", help="nom de l'etablissement ; laisse vide, une ligne a remplir")
    p.add_argument("--ressources", default=str(RACINE / "ressources" / "fractions.json"))
    p.add_argument("--matiere", default="MATHÉMATIQUES")
    a = p.parse_args()
    ev = json.loads(Path(a.evaluation).read_text(encoding="utf-8"))
    ress = json.loads(Path(a.ressources).read_text(encoding="utf-8"))
    bilan = json.loads(Path(a.resultats).read_text(encoding="utf-8"))
    dossier = Path(a.resultats).parent
    classe = a.classe
    if not classe:
        paquets = sorted((dossier / "paquets").glob("*.relais.json"))
        classe = json.loads(paquets[0].read_text(encoding="utf-8")).get("classe", "") if paquets else ""
    classe = classe or ev.get("niveau", "")
    aujourdhui = dt.date.today()
    debut = aujourdhui.year if aujourdhui.month >= 9 else aujourdhui.year - 1
    annee = f"{debut} - {debut + 1}"
    sortie = dossier / "entrainement"
    sortie.mkdir(exist_ok=True)

    toutes: list[Image.Image] = []
    poids: Counter = Counter()
    for e in sorted(bilan["eleves"], key=lambda x: x["numero"]):
        diag = D.diagnostiquer(ev, [x["reponse"] for x in e["details"]])
        if diag["cause"]:
            poids[diag["cause"]["notion"]] += 2
        for n, m in diag["maitrise"].items():
            if m["etat"] != "acquise":
                poids[n] += 1
        notions, approfondir = cibles(ev, diag)
        rng = random.Random(f"{ev['id']}-{e['numero']}")
        dv = composer_devoir(ev, ress, notions, rng)
        noms = ", ".join(ev["notions"][n]["nom"].lower() for n in notions[:3])
        intro = (f"Tu maîtrises les bases du contrôle « {ev['titre']} ». Ce devoir t'entraîne sur les notions de ta classe : {noms}."
                 if approfondir else f"Ce devoir est fait pour toi, d'après tes réponses au contrôle « {ev['titre']} ». Il insiste sur : {noms}.")
        doc = Document()
        en_tete(doc, a.etablissement, annee, classe, "1 h", a.matiere, "DEVOIR D'ENTRAÎNEMENT", e["numero"])
        dessiner_devoir(doc, dv, intro)
        corrige = Document()
        dessiner_corrige(corrige, dv, e["numero"], f"Devoir d'entraînement — {ev['titre']}")
        pied(doc, f"Devoir d'entraînement fabriqué par Relais pour l'élève n° {e['numero']}, d'après ses erreurs. Le corrigé est à la dernière page.")
        pied(corrige, "Exercices fabriqués automatiquement : les bonnes réponses sont calculées. Le contenu de l'exercice 4 est à faire relire par un enseignant.")
        doc.pdf(sortie / f"devoir-{e['numero']}.pdf", corrige.pages)
        toutes += doc.pages + corrige.pages

    # Tous les devoirs dans un seul fichier, pour imprimer la classe d'un coup.
    toutes[0].save(sortie / "devoirs-classe.pdf", save_all=True, append_images=toutes[1:], resolution=200.0)

    # La mini-feuille d'interrogation : deux sujets sur une page A4, a couper, puis le corrige.
    rng = random.Random(f"{ev['id']}-interro")
    sujets = {"A": composer_interro(ev, poids, rng), "B": composer_interro(ev, poids, rng)}
    feuille_i = Document()
    for k, (s, qs) in enumerate(sujets.items()):
        dessiner_interro(feuille_i, 50 + k * 707, s, qs, a.etablissement, classe, a.matiere.capitalize())
    feuille_i.trait(30, 707, LARGEUR - 30, 707, 0.8, 120)
    feuille_i.texte(40, 688, "- - - - - - - - - - - - - - couper ici - - - - - - - - - - - - - -", police(12, "i"), 110)
    prof = Document()
    prof.texte(MARGE, prof.y, "Corrigé de l'interrogation (pour le professeur)", police(20, "b"))
    prof.y += 36
    noms = ", ".join(ev["notions"][n]["nom"].lower() for n, _ in poids.most_common(3))
    prof.paragraphe(MARGE, f"Classe {classe}. Les questions portent sur les lacunes les plus fréquentes de la classe au contrôle « {ev['titre']} » : {noms}.", police(14, "i"), LARGEUR - 2 * MARGE)
    for s, qs in sujets.items():
        prof.y += 14
        prof.souligne(MARGE, f"Sujet {s}", police(16, "b"))
        prof.y += 28
        for i, q in enumerate(qs):
            prof.paragraphe(MARGE + 10, f"{i + 1}. {q['bonne']}  ({q['options']['ABC'.index(q['bonne'])]})", police(14.5, "b"), LARGEUR - 2 * MARGE - 10)
            for l, idee in sorted(q["idees"].items()):
                prof.paragraphe(MARGE + 30, f"{l} : {idee.lower()}.", police(13.5, "i"), LARGEUR - 2 * MARGE - 30, gris=60)
    feuille_i.pdf(sortie / "interrogation.pdf", prof.pages)
    print(f"{len(bilan['eleves'])} devoirs d'entrainement + interrogation (sujets A et B) -> {sortie}")


if __name__ == "__main__":
    main()
