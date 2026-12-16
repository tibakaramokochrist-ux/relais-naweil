"""Images d'essai du lecteur universel (essai 5) : DONNÉES SYNTHÉTIQUES.

On fabrique des images dont on connaît exactement le contenu :
- des sujets imprimés (un QCM, un sujet à réponses ouvertes) ;
- des copies « manuscrites », écrites avec des polices manuscrites libres
  (Caveat, Patrick Hand, Kalam, Indie Flower, Shadows Into Light, Homemade Apple),
  avec des lettres qui bougent un peu, sur papier ligné, à l'encre bleue ou noire.
Chaque image existe en « scan » propre et en « photo » (penchée, floue, ombre, JPEG).

Limite : une police manuscrite reste plus régulière qu'une vraie écriture d'élève.
Ces chiffres ne remplacent pas un essai sur de vraies copies.

Lancer : ..\\.venv\\Scripts\\python essais\\fabriquer_lecteur.py [dossier_polices]
"""
from __future__ import annotations

import json
import random
import sys
from pathlib import Path

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ICI = Path(__file__).resolve().parent
SORTIE = ICI / "lecteur"
POLICES = Path(sys.argv[1]) if len(sys.argv) > 1 else Path("C:/Data/relais-ia/polices")
IMPRIME = Path(__file__).resolve().parents[2] / "design" / "polices" / "AtkinsonHyperlegible-Regular.ttf"
IMPRIME_GRAS = IMPRIME.with_name("AtkinsonHyperlegible-Bold.ttf")
L, H = 1240, 1754  # A4 à 150 points par pouce

# ---------------------------------------------------------------- sujets
SUJET_OUVERT = {
    "titre": "Contrôle de mathématiques - 6e - Les fractions",
    "consigne": "Durée : 30 minutes. Écris tes calculs.",
    "questions": [
        {"n": "1a", "texte": "Exercice 1. Calcule : a) 3/4 + 1/8", "attendu": "7/8"},
        {"n": "1b", "texte": "b) 2/3 - 1/6", "attendu": "1/2"},
        {"n": "2", "texte": "Exercice 2. Simplifie la fraction 12/18.", "attendu": "2/3"},
        {"n": "3", "texte": "Exercice 3. Range dans l'ordre croissant : 2/5 ; 1/2 ; 3/10.", "attendu": "3/10 ; 2/5 ; 1/2"},
        {"n": "4", "texte": "Exercice 4. Awa a 24 mangues. Elle en donne les 3/8 à son frère. Combien de mangues donne-t-elle ? Explique.", "attendu": "9"},
        {"n": "5", "texte": "Exercice 5. Écris 3/4 sous forme décimale.", "attendu": "0,75"},
    ],
}

# Réponses de quelques élèves : justes, ou avec une erreur typique connue.
ELEVES = [
    {"nom": "Élève A", "reponses": {"1a": "3/4 + 1/8 = 6/8 + 1/8 = 7/8", "1b": "2/3 - 1/6 = 4/6 - 1/6 = 3/6 = 1/2",
                                     "2": "12/18 = 2/3", "3": "3/10 ; 2/5 ; 1/2",
                                     "4": "24 : 8 = 3 et 3 x 3 = 9. Elle donne 9 mangues.", "5": "3/4 = 0,75"},
     "finales": {"1a": "7/8", "1b": "1/2", "2": "2/3", "3": "3/10 ; 2/5 ; 1/2", "4": "9", "5": "0,75"}},
    {"nom": "Élève B", "reponses": {"1a": "3/4 + 1/8 = 4/12", "1b": "2/3 - 1/6 = 1/3",
                                     "2": "12/18 = 6/9", "3": "1/2 ; 2/5 ; 3/10",
                                     "4": "24 - 3 = 21. Elle donne 21 mangues.", "5": "3/4 = 3,4"},
     "finales": {"1a": "4/12", "1b": "1/3", "2": "6/9", "3": "1/2 ; 2/5 ; 3/10", "4": "21", "5": "3,4"}},
]


def _police(chemin: Path, taille: int) -> ImageFont.FreeTypeFont:
    try:
        return ImageFont.truetype(str(chemin), taille)
    except OSError:
        return ImageFont.truetype("arial.ttf", taille)


def _lignes(texte: str, police, largeur: int) -> list[str]:
    mots, lignes, cur = texte.split(), [], ""
    for m in mots:
        essai = (cur + " " + m).strip()
        if police.getlength(essai) > largeur and cur:
            lignes.append(cur)
            cur = m
        else:
            cur = essai
    return lignes + ([cur] if cur else [])


def sujet_ouvert() -> tuple[Image.Image, str]:
    img = Image.new("RGB", (L, H), "white")
    d = ImageDraw.Draw(img)
    titre, texte = _police(IMPRIME_GRAS, 40), _police(IMPRIME, 30)
    y, lignes = 110, []
    d.text((110, y), SUJET_OUVERT["titre"], font=titre, fill="black")
    lignes.append(SUJET_OUVERT["titre"])
    y += 70
    d.text((110, y), SUJET_OUVERT["consigne"], font=texte, fill="black")
    lignes.append(SUJET_OUVERT["consigne"])
    y += 80
    for q in SUJET_OUVERT["questions"]:
        for ligne in _lignes(q["texte"], texte, L - 240):
            d.text((110 if not q["texte"].startswith("b)") else 160, y), ligne, font=texte, fill="black")
            lignes.append(ligne)
            y += 46
        y += 90  # place pour répondre
    return img, "\n".join(lignes)


def sujet_qcm() -> tuple[Image.Image, str, list]:
    ev = json.loads((ICI.parent / "evaluations" / "fractions-6e-01.json").read_text(encoding="utf-8"))
    img = Image.new("RGB", (L, H), "white")
    d = ImageDraw.Draw(img)
    titre, texte = _police(IMPRIME_GRAS, 36), _police(IMPRIME, 25)
    y, lignes, questions = 90, [], []
    d.text((90, y), ev["titre"], font=titre, fill="black")
    lignes.append(ev["titre"])
    y += 70
    for q in ev["questions"][:8]:
        t = f"{q['n']}. {q['texte']}"
        for ligne in _lignes(t, texte, L - 180):
            d.text((90, y), ligne, font=texte, fill="black")
            lignes.append(ligne)
            y += 36
        opts = "    ".join(f"{k}) {v}" for k, v in zip("ABCD", q["options"]))
        d.text((130, y), opts, font=texte, fill="black")
        lignes.append(opts)
        y += 62
        questions.append({"n": str(q["n"]), "texte": q["texte"], "options": dict(zip("ABCD", q["options"])), "attendu": q["bonne"]})
    return img, "\n".join(lignes), questions


# ---------------------------------------------------------------- copies
def ecrire_main(d: ImageDraw.ImageDraw, x: int, y: int, texte: str, police, encre, rng: random.Random) -> None:
    """Écrit lettre par lettre, avec un peu de hasard : hauteur, taille, espacement."""
    pente = rng.uniform(-0.02, 0.02)
    x0 = x
    for c in texte:
        dy = rng.gauss(0, 1.6) + (x - x0) * pente
        d.text((x, y + dy), c, font=police, fill=encre)
        x += police.getlength(c) * rng.uniform(0.92, 1.08)


def copie(eleve: dict, police_main: Path, rng: random.Random) -> tuple[Image.Image, str]:
    img = Image.new("RGB", (L, H), (250, 249, 244))
    d = ImageDraw.Draw(img)
    pas = 58
    for y in range(160, H - 60, pas):  # papier ligné
        d.line([(0, y), (L, y)], fill=(170, 200, 225), width=2)
    d.line([(130, 0), (130, H)], fill=(225, 120, 120), width=2)  # marge
    taille = rng.randint(40, 48)
    police = _police(police_main, taille)
    encre = rng.choice([(25, 45, 140), (30, 30, 35)])
    lignes = [eleve["nom"] + " - 6e B", "Contrôle sur les fractions"]
    for n, rep in eleve["reponses"].items():
        prefixe = {"1a": "Ex 1 a)", "1b": "b)", "2": "Ex 2", "3": "Ex 3", "4": "Ex 4", "5": "Ex 5"}[n]
        lignes.append(f"{prefixe} {rep}")
    y = 160 - taille - 2
    for i, ligne in enumerate(lignes):
        morceaux = _lignes(ligne, police, L - 230)
        for m in morceaux:
            ecrire_main(d, 150 + rng.randint(0, 12), y, m, police, encre, rng)
            y += pas
        if i == 1:
            y += pas
    return img, "\n".join(lignes)


# ---------------------------------------------------------------- photo
def photo(img: Image.Image, rng: random.Random) -> Image.Image:
    """Comme une photo de téléphone : penchée, un peu floue, ombre d'un côté, JPEG."""
    a = cv2.cvtColor(np.array(img), cv2.COLOR_RGB2BGR)
    h, w = a.shape[:2]
    m = 0.05
    src = np.float32([[0, 0], [w, 0], [w, h], [0, h]])
    dst = np.float32([[rng.uniform(0, m) * w, rng.uniform(0, m) * h], [w - rng.uniform(0, m) * w, rng.uniform(0, m) * h],
                      [w - rng.uniform(0, m) * w, h - rng.uniform(0, m) * h], [rng.uniform(0, m) * w, h - rng.uniform(0, m) * h]])
    a = cv2.warpPerspective(a, cv2.getPerspectiveTransform(src, dst), (w, h), borderValue=(90, 80, 70))
    ombre = np.linspace(rng.uniform(0.6, 0.8), 1.0, w)[None, :, None]
    a = np.clip(a * ombre, 0, 255).astype(np.uint8)
    a = cv2.GaussianBlur(a, (0, 0), rng.uniform(0.8, 1.4))
    a = np.clip(a + np.random.default_rng(rng.randint(0, 10**6)).normal(0, 4, a.shape), 0, 255).astype(np.uint8)
    ok, jpeg = cv2.imencode(".jpg", a, [cv2.IMWRITE_JPEG_QUALITY, 70])
    return Image.fromarray(cv2.cvtColor(cv2.imdecode(jpeg, cv2.IMREAD_COLOR), cv2.COLOR_BGR2RGB))


def main() -> None:
    rng = random.Random(5)
    SORTIE.mkdir(exist_ok=True)
    verite = {"_": "Données synthétiques fabriquées par fabriquer_lecteur.py, pas de vraies copies.", "images": {}}

    def garder(nom: str, img: Image.Image, info: dict) -> None:
        img.save(SORTIE / f"{nom}-scan.png")
        photo(img, rng).save(SORTIE / f"{nom}-photo.jpg")
        for v in ("scan", "photo"):
            verite["images"][f"{nom}-{v}"] = info | {"fichier": f"{nom}-{v}.{'png' if v == 'scan' else 'jpg'}", "version": v}

    img, texte = sujet_ouvert()
    garder("sujet-ouvert", img, {"type": "sujet", "texte": texte, "questions": SUJET_OUVERT["questions"]})
    img, texte, qs = sujet_qcm()
    garder("sujet-qcm", img, {"type": "sujet", "texte": texte, "questions": qs})

    polices = sorted(POLICES.glob("*.ttf"))
    if not polices:
        sys.exit(f"Aucune police manuscrite dans {POLICES}")
    for p in polices:
        for e in ELEVES:
            img, texte = copie(e, p, rng)
            nom = f"copie-{p.stem}-{e['nom'][-1].lower()}"
            garder(nom, img, {"type": "copie", "ecriture": p.stem, "texte": texte, "finales": e["finales"]})
    (SORTIE / "verite.json").write_text(json.dumps(verite, ensure_ascii=False, indent=1), encoding="utf-8")
    print(f"{len(verite['images'])} images dans {SORTIE}")


if __name__ == "__main__":
    main()
