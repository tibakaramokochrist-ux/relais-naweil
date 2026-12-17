"""Les formules du contenu de Relais : écrites en LaTeX entre deux $, pour toutes les classes et toutes les matières.

Règle complète : FORMULES.md. Ce module :
- lit un texte et ses formules (sous-ensemble de LaTeX, sans rien télécharger) ;
- CONTRÔLE le contenu avant toute fabrication : un texte mal écrit est refusé, avec l'endroit ;
- donne une version texte simple (pour la console, les infobulles) ;
- DESSINE les formules sur les fiches papier et les sujets PDF (exposants, indices, fractions, racines).

Le même jeu d'essai (essais/formules-corpus.json) est passé par ce lecteur et par celui de Dabord (Formules.cs).

Utilisation : python formules.py <sujet.json> [<ressources.json> ...]   (contrôle des fichiers)
"""
from __future__ import annotations

import json
import re
import sys
from pathlib import Path

SYMBOLES = {
    "times": "×", "div": "÷", "cdot": "·", "pm": "±", "leq": "≤", "geq": "≥", "neq": "≠", "approx": "≈",
    "infty": "∞", "to": "→", "Rightarrow": "⇒", "Leftrightarrow": "⇔", "in": "∈", "notin": "∉", "subset": "⊂",
    "cup": "∪", "cap": "∩", "pi": "π", "alpha": "α", "beta": "β", "gamma": "γ", "delta": "δ", "Delta": "Δ",
    "theta": "θ", "lambda": "λ", "mu": "μ", "sigma": "σ", "omega": "ω", "Omega": "Ω", "varphi": "φ",
    "circ": "°", "ldots": "…", ",": " ", ";": " ", " ": " ", "{": "{", "}": "}", "%": "%",
}
ENSEMBLES = {"R": "ℝ", "N": "ℕ", "Z": "ℤ", "Q": "ℚ", "C": "ℂ"}
DELIMITEURS = set("()[]|.")

HAUT = dict(zip("0123456789+-=()nixaeouhkmt", "⁰¹²³⁴⁵⁶⁷⁸⁹⁺⁻⁼⁽⁾ⁿⁱˣᵃᵉᵒᵘʰᵏᵐᵗ"))
HAUT["−"] = "⁻"
BAS = dict(zip("0123456789+-=()aeoxhklmnpst", "₀₁₂₃₄₅₆₇₈₉₊₋₌₍₎ₐₑₒₓₕₖₗₘₙₚₛₜ"))
BAS["−"] = "₋"


class ErreurFormule(ValueError):
    pass


# ------------------------------------------------------------------ lecture

def _lire_math(s: str, i: int, fin: str | None) -> tuple[list, int]:
    """Lit des noeuds jusqu'à `fin` (« } ») ou la fin du texte. Noeuds : ("t", texte), ("sup", n), ("sub", n),
    ("frac", n, n), ("sqrt", n)."""
    noeuds: list = []

    def texte(c: str):
        if noeuds and noeuds[-1][0] == "t":
            noeuds[-1] = ("t", noeuds[-1][1] + c)
        else:
            noeuds.append(("t", c))

    while i < len(s):
        c = s[i]
        if fin and c == fin:
            return _espaces(noeuds), i + 1
        if c == "}":
            raise ErreurFormule("accolade « } » en trop")
        if c == "{":
            groupe, i = _lire_math(s, i + 1, "}")
            for n in groupe:
                texte(n[1]) if n[0] == "t" else noeuds.append(n)
            continue
        if c in "^_":
            arg, i = _argument(s, i + 1, "exposant" if c == "^" else "indice")
            noeuds.append(("sup" if c == "^" else "sub", arg))
            continue
        if c == "\\":
            nom, i = _commande(s, i + 1)
            if nom == "frac":
                a, i = _argument(s, i, "numérateur de \\frac", accolades=True)
                b, i = _argument(s, i, "dénominateur de \\frac", accolades=True)
                noeuds.append(("frac", a, b))
            elif nom == "sqrt":
                a, i = _argument(s, i, "contenu de \\sqrt", accolades=True)
                noeuds.append(("sqrt", a))
            elif nom == "text":
                if i >= len(s) or s[i] != "{":
                    raise ErreurFormule("\\text doit être suivi de {…}")
                j = s.find("}", i)
                if j < 0:
                    raise ErreurFormule("accolade non fermée après \\text")
                texte(s[i + 1:j])
                i = j + 1
            elif nom == "mathbb":
                if not (i + 2 < len(s) and s[i] == "{" and s[i + 2] == "}" and s[i + 1] in ENSEMBLES):
                    raise ErreurFormule("\\mathbb s'écrit \\mathbb{R}, {N}, {Z}, {Q} ou {C}")
                texte(ENSEMBLES[s[i + 1]])
                i += 3
            elif nom in ("left", "right"):
                if i < len(s) and s[i] == "\\" and i + 1 < len(s) and s[i + 1] in "{}":
                    texte(s[i + 1]); i += 2
                elif i < len(s) and s[i] in DELIMITEURS:
                    if s[i] != ".":
                        texte(s[i])
                    i += 1
                else:
                    raise ErreurFormule(f"\\{nom} doit être suivi d'une parenthèse ou d'un crochet")
            elif nom in SYMBOLES:
                texte(SYMBOLES[nom])
            else:
                raise ErreurFormule(f"commande inconnue « \\{nom} » (voir FORMULES.md)")
            continue
        texte(c)
        i += 1
    if fin:
        raise ErreurFormule("accolade « { » non fermée")
    return _espaces(noeuds), i


def _espaces(noeuds: list) -> list:
    """Comme en LaTeX, plusieurs espaces dans une formule n'en font qu'un."""
    return [("t", re.sub(r"\s+", " ", n[1])) if n[0] == "t" else n for n in noeuds]


def _commande(s: str, i: int) -> tuple[str, int]:
    if i >= len(s):
        raise ErreurFormule("« \\ » seul à la fin de la formule")
    if s[i].isalpha():
        j = i
        while j < len(s) and s[j].isalpha():
            j += 1
        return s[i:j], j
    return s[i], i + 1


def _argument(s: str, i: int, quoi: str, accolades: bool = False) -> tuple[list, int]:
    if i >= len(s) or s[i] == "}" or (s[i] == " " and not accolades):
        raise ErreurFormule(f"il manque le {quoi}")
    if s[i] == "{":
        return _lire_math(s, i + 1, "}")
    if accolades:
        raise ErreurFormule(f"le {quoi} doit être entre accolades")
    if s[i] == "\\":
        nom, j = _commande(s, i + 1)
        if nom not in SYMBOLES:
            raise ErreurFormule(f"après ^ ou _, mettre « \\{nom} » entre accolades")
        return [("t", SYMBOLES[nom])], j
    return [("t", s[i])], i + 1


def lire(texte: str) -> list:
    """Le texte en morceaux : ("txt", texte normal) et ("math", noeuds). Lève ErreurFormule si c'est mal écrit."""
    s = texte or ""
    morceaux = s.split("$")
    if len(morceaux) % 2 == 0:
        raise ErreurFormule("nombre de « $ » impair : une formule n'est pas fermée")
    res = []
    for k, m in enumerate(morceaux):
        if k % 2 == 0:
            for interdit, nom in (("^", "« ^ »"), ("_", "« _ »"), ("\\", "« \\ »")):
                if interdit in m:
                    raise ErreurFormule(f"{nom} hors d'une formule : écrire la formule entre deux $, par exemple $e^{{u}}$")
            if m:
                res.append(("txt", m))
        else:
            if not m.strip():
                raise ErreurFormule("formule vide « $$ »")
            res.append(("math", _lire_math(m, 0, None)[0]))
    return res


def erreur(texte: str) -> str | None:
    try:
        lire(texte)
        return None
    except ErreurFormule as e:
        return str(e)


# ------------------------------------------------------------------ texte simple et structure

def _lin(noeuds: list) -> str:
    out = ""
    for n in noeuds:
        if n[0] == "t":
            out += n[1]
        elif n[0] in ("sup", "sub"):
            dedans = _lin(n[1])
            table = HAUT if n[0] == "sup" else BAS
            if dedans and all(c in table for c in dedans):
                out += "".join(table[c] for c in dedans)
            else:
                signe = "^" if n[0] == "sup" else "_"
                out += signe + (dedans if len(dedans) == 1 else f"({dedans})")
        elif n[0] == "frac":
            a, b = _lin(n[1]), _lin(n[2])
            simple = lambda x: re.fullmatch(r"[A-Za-z0-9.,]+", x) is not None
            out += (a if simple(a) else f"({a})") + "/" + (b if simple(b) else f"({b})")
        elif n[0] == "sqrt":
            a = _lin(n[1])
            out += "√" + (a if re.fullmatch(r"[A-Za-z0-9.,]+", a) else f"({a})")
    return out


def _struct(noeuds: list) -> str:
    out = ""
    for n in noeuds:
        if n[0] == "t":
            out += n[1]
        elif n[0] == "sup":
            out += "[^" + _struct(n[1]) + "]"
        elif n[0] == "sub":
            out += "[_" + _struct(n[1]) + "]"
        elif n[0] == "frac":
            out += "[frac " + _struct(n[1]) + "|" + _struct(n[2]) + "]"
        elif n[0] == "sqrt":
            out += "[sqrt " + _struct(n[1]) + "]"
    return out


def lineaire(texte: str) -> str:
    """Le texte sans LaTeX, en caractères simples : $e^{3x}$ → e³ˣ, $\\frac{3}{4}$ → 3/4."""
    return "".join(m[1] if m[0] == "txt" else _lin(m[1]) for m in lire(texte))


def structure(texte: str) -> str:
    """Forme de contrôle, identique dans Dabord (Formules.cs) : e[^u], [frac 3|4], H[_2]O."""
    return "".join(m[1] if m[0] == "txt" else _struct(m[1]) for m in lire(texte))


# ------------------------------------------------------------------ contrôle du contenu

def _textes(objet, chemin: str):
    if isinstance(objet, str):
        yield chemin, objet
    elif isinstance(objet, dict):
        for k, v in objet.items():
            if not str(k).startswith("_"):
                yield from _textes(v, f"{chemin} › {k}" if chemin else str(k))
    elif isinstance(objet, list):
        for i, v in enumerate(objet):
            yield from _textes(v, f"{chemin} › {i + 1}")


# Champs qui ne sont pas du texte montré aux élèves (identifiants, lettres, dates).
_PAS_DU_TEXTE = re.compile(r"(^| › )(id|bonne|niveau|classe|statut|n|notion|prerequis|date|code|source)( › |$)")


def verifier(contenu: dict, nom: str = "") -> list[str]:
    """Toutes les formules mal écrites d'un fichier de contenu (sujet, ressources, langue), avec leur endroit."""
    fautes = []
    for chemin, texte in _textes(contenu, ""):
        if _PAS_DU_TEXTE.search(chemin):
            continue
        e = erreur(texte)
        if e:
            fautes.append(f"{nom} › {chemin} : {e}\n    texte : {texte}")
    return fautes


_deja: set[int] = set()


def exiger(*contenus: dict) -> None:
    """Arrête la fabrication si un contenu est mal écrit. Appelé avant les paquets et les fiches."""
    fautes = []
    for c in contenus:
        if c is None or id(c) in _deja:
            continue
        fautes += verifier(c, c.get("id") or c.get("langue") or c.get("statut", "contenu"))
    if fautes:
        raise ErreurFormule("Contenu mal écrit, rien n'a été fabriqué (règle : FORMULES.md) :\n" + "\n".join(fautes))
    _deja.update(id(c) for c in contenus if c is not None)


# ------------------------------------------------------------------ dessin (fiches papier, sujets PDF)

class _Boite:
    def __init__(self, largeur: float, haut: float, bas: float, dessin):
        self.largeur, self.haut, self.bas, self.dessin = largeur, haut, bas, dessin  # haut/bas : au-dessus/au-dessous de la ligne de base


def _boite_texte(t: str, taille: float, police, d, fill) -> _Boite:
    f = police(round(taille))
    a, b = f.getmetrics()
    return _Boite(d.textlength(t, font=f), a, b, lambda x, base: d.text((x, base), t, font=f, fill=fill, anchor="ls"))


def _boites(noeuds: list, taille: float, police, d, fill) -> list[_Boite]:
    res = []
    for n in noeuds:
        if n[0] == "t":
            res.append(_boite_texte(n[1], taille, police, d, fill))
        elif n[0] in ("sup", "sub"):
            dedans = _rangee(_boites(n[1], taille * 0.7, police, d, fill))
            dy = -taille * 0.42 if n[0] == "sup" else taille * 0.22
            res.append(_Boite(dedans.largeur + taille * 0.04, max(0, dedans.haut - dy), max(0, dedans.bas + dy),
                              lambda x, base, b=dedans, dy=dy: b.dessin(x, base + dy)))
        elif n[0] == "frac":
            a = _rangee(_boites(n[1], taille * 0.8, police, d, fill))
            b = _rangee(_boites(n[2], taille * 0.8, police, d, fill))
            l = max(a.largeur, b.largeur) + taille * 0.2
            barre = taille * 0.3
            ep = max(1, round(taille / 14))

            def dessin(x, base, a=a, b=b, l=l, barre=barre, ep=ep):
                y = base - barre
                d.line([(x, y), (x + l, y)], fill=fill, width=ep)
                a.dessin(x + (l - a.largeur) / 2, y - ep - a.bas)
                b.dessin(x + (l - b.largeur) / 2, y + ep + b.haut)
            res.append(_Boite(l + taille * 0.1, barre + ep + a.haut + a.bas, max(0, b.haut + b.bas + ep - barre), dessin))
        elif n[0] == "sqrt":
            rac = _boite_texte("√", taille, police, d, fill)
            a = _rangee(_boites(n[1], taille, police, d, fill))
            ep = max(1, round(taille / 14))

            def dessin(x, base, rac=rac, a=a, ep=ep):
                rac.dessin(x, base)
                x2 = x + rac.largeur
                y = base - a.haut - ep
                d.line([(x2 - ep, y), (x2 + a.largeur + ep, y)], fill=fill, width=ep)
                a.dessin(x2, base)
            res.append(_Boite(rac.largeur + a.largeur + ep * 2, max(rac.haut, a.haut + ep * 2), max(rac.bas, a.bas), dessin))
    return res


def _rangee(boites: list[_Boite]) -> _Boite:
    l = sum(b.largeur for b in boites)
    h = max([b.haut for b in boites] or [0])
    bas = max([b.bas for b in boites] or [0])

    def dessin(x, base):
        for b in boites:
            b.dessin(x, base)
            x += b.largeur
    return _Boite(l, h, bas, dessin)


def dessiner(d, x: float, y: float, texte: str, police, taille: float, largeur: float, fill=0, interligne: float = 1.25) -> float:
    """Écrit `texte` (avec ses formules) à partir de (x, y), en revenant à la ligne avant `largeur`.
    `police(taille)` renvoie une police PIL. Renvoie le y sous la dernière ligne."""
    # Mots : (nombre d'espaces avant, boîtes). Plusieurs espaces de suite sont gardés (colonnes A) B) C) D)).
    mots, courant, ecart = [], [], 0
    for m in lire(texte):
        if m[0] == "txt":
            for k, bout in enumerate(re.split(r"(\s+)", m[1])):
                if k % 2 == 1:
                    if courant:
                        mots.append((ecart, courant))
                        courant = []
                    ecart = len(bout)
                elif bout:
                    courant.append(_boite_texte(bout, taille, police, d, fill))
        else:
            courant += _boites(m[1], taille, police, d, fill)
    if courant:
        mots.append((ecart, courant))
    espace = d.textlength(" ", font=police(round(taille)))
    lignes, ligne, l = [], [], 0.0
    for ecart, mot in mots:
        w = sum(b.largeur for b in mot)
        if ligne and l + espace * ecart + w > largeur:
            lignes.append(ligne)
            ligne, l = [], 0.0
        ligne.append((ecart if ligne else 0, mot))
        l += espace * (ecart if l else 0) + w
    if ligne:
        lignes.append(ligne)
    a, b = police(round(taille)).getmetrics()
    for ligne in lignes:
        haut = max([a] + [bt.haut for _, mot in ligne for bt in mot])
        bas = max([b] + [bt.bas for _, mot in ligne for bt in mot])
        base = y + haut
        xx = x
        for ecart, mot in ligne:
            xx += espace * ecart
            for bt in mot:
                bt.dessin(xx, base)
                xx += bt.largeur
        y = base + bas + (a + b) * (interligne - 1)
    return y


def main() -> None:
    if len(sys.argv) < 2:
        print(__doc__)
        return
    fautes = []
    for f in sys.argv[1:]:
        fautes += verifier(json.loads(Path(f).read_text(encoding="utf-8")), Path(f).name)
    if fautes:
        print("\n".join(fautes))
        print(f"\n{len(fautes)} texte(s) mal écrit(s). Règle : FORMULES.md")
        sys.exit(1)
    print("Toutes les formules sont bien écrites.")


if __name__ == "__main__":
    main()
