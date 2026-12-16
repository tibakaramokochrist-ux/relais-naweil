"""Chaîne complète de lecture d'un contrôle, sur le PC du professeur, sans Internet.

1. Photo du sujet      -> questions + corrigé proposé, dans un fichier JSON modifiable.
2. Le professeur relit ce fichier, le corrige si besoin, puis le valide (commande « valider »).
3. Photo de chaque copie -> transcription complète, puis réponses rangées par leur
   étiquette en code (le modèle ne relit le texte que si la copie n'a aucune étiquette).
4. Comparaison par le calcul : 3/4 = 6/8 = 0,75 (jamais par le texte).
5. Une réponse illisible ou ambiguë va « à vérifier par le professeur » : jamais devinée.

Moteur : Gemma 4 E2B (licence Apache 2.0) sur la puce graphique (Vulkan), avec llama.cpp.
Si la puce graphique lâche, le moteur repasse seul sur le processeur. Aucune donnée ne
sort du PC : le serveur écoute seulement sur 127.0.0.1.

Essai : correcteur/essais/essai_chaine.py, sur les images SYNTHÉTIQUES de
essais/lecteur/ (polices manuscrites, aucune vraie copie).

Usage :
    ..\\.venv\\Scripts\\python lecteur_chaine.py sujet photo-sujet.jpg
    ..\\.venv\\Scripts\\python lecteur_chaine.py valider resultats\\lecteur\\photo-sujet.sujet.json
    ..\\.venv\\Scripts\\python lecteur_chaine.py copies resultats\\lecteur\\photo-sujet.sujet.json photos\\*.jpg
    ..\\.venv\\Scripts\\python lecteur_chaine.py autotest
"""
from __future__ import annotations

import argparse
import json
import re
import sys
import time
import unicodedata
from fractions import Fraction
from functools import lru_cache
from math import gcd
from pathlib import Path
from statistics import median

ICI = Path(__file__).resolve().parent
sys.path.insert(0, str(ICI))

from lecteur_ia import Moteur  # noqa: E402

MODELE = "gemma4-e2b"
MATERIEL = "vulkan"
# Gemma 4 réfléchit avant de répondre : sans cette option, la réflexion mange les tokens
# et le JSON arrive coupé (essai du 16/12 : 1200 tokens, 0 question lisible).
OPTIONS_SERVEUR = ("--reasoning", "off")
RESULTATS = ICI / "resultats" / "lecteur"
EXPRESSIONS = (".jpg", ".jpeg", ".png")

# ---------------------------------------------------------------- consignes

CONSIGNE_SUJET = """Voici la photo d'un sujet de contrôle de mathématiques.
Recopie chaque question du sujet, dans l'ordre, avec UNIQUEMENT la réponse finale attendue (le corrigé).
Réponds uniquement par un objet JSON, sans texte autour :
{"titre": "...", "questions": [{"n": "1", "texte": "énoncé", "reponse": "réponse finale"}]}
Règles :
- Une partie a) et une partie b) sont deux questions séparées, même sur la même ligne.
  Exemple : pour « 1. a) 2 + 3  b) 4 + 5 », tu réponds
  {"n": "1", "texte": "1. a) 2 + 3", "reponse": "5"} puis
  {"n": "2", "texte": "1. b) 4 + 5", "reponse": "9"}.
- "n" : le numéro de la question dans l'ordre ("1", "2", "3"...).
- "texte" recopie l'énoncé tel qu'il est écrit.
- "reponse" est la réponse finale seule, sans calcul et sans phrase :
  "7/8", "3/10 ; 2/5 ; 1/2" (un rangement), "9 mangues", "0,75".
  N'écris ni "=", ni le détail du calcul, ni d'explication.
- Si tu n'es pas sûr d'une réponse, écris "?" : le professeur la corrigera."""


TRANSCRIPTION_COPIE = """Recopie exactement tout le texte écrit sur cette copie d'élève,
ligne par ligne, sans rien corriger, sans rien calculer et sans rien ajouter.
Garde les étiquettes exactement comme l'élève les écrit (« Ex 1 », « Exp 2 », « Exo 3 »,
« Exercice 2 », « 4. », « a) », « b) »...), une ligne par élément écrit."""


def consigne_relecture(sujet: dict, transcription: str) -> str:
    """Deuxième passage, sur le texte seul : aligner les réponses sur les questions.

    Le modèle de vision numérote parfois ses propres réponses et saute une ligne ;
    sur une transcription complète, l'alignement est beaucoup plus sûr.
    """
    lignes = "\n".join(f"{q['n']}. {q['texte']}" for q in sujet["questions"])
    return f"""Voici la transcription exacte de la copie d'un élève :
---
{transcription}
---
Le sujet est :
{lignes}

Pour chaque question, dans l'ordre, donne la réponse finale de l'élève : recopie-la
sans corriger et sans recalculer. Si l'élève n'a pas répondu, ou si elle est absente
de la transcription, écris "ILLISIBLE".
Réponds uniquement par un objet JSON, sans texte autour :
{{"eleve": "nom ou numéro si on le voit", "reponses": ["réponse 1", "réponse 2", "ILLISIBLE"]}}
La liste doit contenir exactement {len(sujet['questions'])} réponses, dans l'ordre des questions."""


# ---------------------------------------------------------------- outils de texte

def sans_accents(texte: str) -> str:
    return "".join(c for c in unicodedata.normalize("NFD", texte)
                   if unicodedata.category(c) != "Mn")


def nettoyer(texte: object) -> str:
    """Enlève les décorations Markdown et les espaces en trop."""
    t = str(texte).replace("\u00a0", " ")
    t = re.sub(r"[*_`#]+", "", t)
    return re.sub(r"\s+", " ", t).strip()


MOTS_DOUTE = ("illisible", "illis", "pas sur", "incertain", "peut-etre", "doute",
              "flou", "je ne vois", "je ne lis", "absent", "vide", "non lisible")
MOTIF_DOUTE = re.compile(r"\b(" + "|".join(re.escape(m) for m in MOTS_DOUTE) + r")\b")


def doute(texte: str) -> bool:
    """Le texte dit lui-même qu'il n'est pas sûr, ou il n'y a rien à lire."""
    t = sans_accents(nettoyer(texte)).lower()
    return (not t) or "?" in t or MOTIF_DOUTE.search(t) is not None


MOTIF_NOMBRE = re.compile(r"-?\d+(?:[.,]\d+)?(?:\s*/\s*-?\d+)?")


def en_fraction(jeton: str) -> Fraction | None:
    j = jeton.replace(" ", "").replace(",", ".")
    try:
        if "/" in j:
            haut, bas = j.split("/")
            return Fraction(int(haut), int(bas))
        return Fraction(j)
    except (ValueError, ZeroDivisionError):
        return None


def valeur_reponse(texte: str) -> Fraction | None:
    """Un nombre sûr, ou None (« à vérifier »).

    On accepte « 3/4 », « 0,75 », « = 0,75 », « 9 mangues » (un seul nombre),
    et une réponse qui répète le même nombre (« 9. Elle donne 9 mangues. »).
    On refuse tout ce qui contient deux nombres différents, une phrase inachevée
    ou un signe de doute : dans ce cas le professeur tranche, on ne devine pas.
    """
    t = nettoyer(texte).rstrip(".")
    if doute(t):
        return None
    t = re.sub(r"^[=≈~]+\s*", "", t)
    dernier = re.split(r"[=≈]", t)[-1].strip()
    jetons = MOTIF_NOMBRE.findall(dernier)
    if not jetons:
        return None
    vals = [en_fraction(j) for j in jetons]
    if any(v is None for v in vals) or len(set(vals)) != 1:
        return None
    return vals[0]


def valeurs(texte: str) -> list[Fraction] | None:
    """La valeur d'une réponse, ou la suite de valeurs d'un rangement (« 3/10 ; 2/5 ; 1/2 »)."""
    t = nettoyer(texte)
    if doute(t):
        return None
    if ";" in t:
        morceaux = [m.strip() for m in t.split(";") if m.strip()]
        vals = [valeur_reponse(m) for m in morceaux]
        if len(vals) >= 2 and all(v is not None for v in vals):
            return vals  # type: ignore[return-value]
        return None
    v = valeur_reponse(t)
    return [v] if v is not None else None


def valeurs_libres(texte: str) -> list[Fraction] | None:
    """Toutes les valeurs d'un rangement, dans l'ordre, même si le séparateur est mal lu.

    On accepte « ; », « , », « : » et « = » (un « ; » manuscrit devient souvent « = »
    dans la transcription). La virgule décimale de « 0,75 » n'est pas un séparateur.
    """
    t = nettoyer(texte).rstrip(".")
    if doute(t):
        return None
    morceaux = [m.strip() for m in re.split(r"[;:=]|,(?!\d)", t) if m.strip()]
    vals = [valeur_reponse(m) for m in morceaux]
    if not vals or any(v is None for v in vals):
        return None
    return vals  # type: ignore[return-value]


def meme_texte(lue: str, attendue: str) -> bool:
    def norm(t: str) -> str:
        t = sans_accents(nettoyer(t)).lower().strip(" .;")
        return re.sub(r"\s+", " ", t)

    return norm(lue) == norm(attendue)


def etat(lue: str, attendue: str) -> str:
    """« juste », « faux » ou « a_verifier ». Le doute n'est jamais compté faux."""
    if doute(lue):
        return "a_verifier"
    cle = valeurs(attendue)
    if cle is None:  # corrigé texte : comparaison mot à mot
        return "juste" if meme_texte(lue, attendue) else "faux"
    if len(cle) == 1:  # une seule valeur attendue
        lue_v = valeur_reponse(lue)
        if lue_v is None:  # la copie ne donne pas un nombre clair
            return "a_verifier"
        return "juste" if lue_v == cle[0] else "faux"
    # Plusieurs valeurs attendues (un rangement) : l'ordre compte.
    lue_v = valeurs_libres(lue)
    if lue_v is None or len(lue_v) != len(cle):  # rangement incomplet ou illisible
        return "a_verifier"
    return "juste" if lue_v == cle else "faux"


def remarque(lue: str, attendue: str) -> str | None:
    """Écriture égale mais non simplifiée (6/9 pour 2/3) : ce n'est pas faux, c'est à revoir."""
    t = nettoyer(lue).rstrip(".")
    m = re.fullmatch(r"(-?\d+)\s*/\s*(\d+)", t)
    if not m:
        return None
    haut, bas = int(m.group(1)), int(m.group(2))
    if bas == 0 or haut == 0 or gcd(abs(haut), abs(bas)) == 1:
        return None
    cle = valeurs(attendue)
    if not cle or len(cle) != 1 or valeur_reponse(lue) != cle[0]:
        return None
    return "écriture non simplifiée"


def _fin_equilibree(t: str, debut: int, ouvrant: str, fermant: str) -> int | None:
    """Indice juste après le fermant qui équilibre l'ouvrant, ou None si le texte est coupé."""
    profondeur, chaine, echappe = 0, False, False
    for j in range(debut, len(t)):
        c = t[j]
        if chaine:
            if echappe:
                echappe = False
            elif c == "\\":
                echappe = True
            elif c == '"':
                chaine = False
            continue
        if c == '"':
            chaine = True
        elif c == ouvrant:
            profondeur += 1
        elif c == fermant:
            profondeur -= 1
            if profondeur == 0:
                return j + 1
    return None


PAIRES = {"{": "}", "[": "]"}


def _fermer_coupe(bout: str, ouvrant: str, fermant: str) -> str | None:
    """Réponse coupée en plein JSON : on referme ce qui manque (sans toucher au contenu)."""
    pile: list[str] = []
    chaine = echappe = False
    for c in bout:
        if chaine:
            if echappe:
                echappe = False
            elif c == "\\":
                echappe = True
            elif c == '"':
                chaine = False
            continue
        if c == '"':
            chaine = True
        elif c in PAIRES:
            pile.append(PAIRES[c])
        elif c in "}]":
            if not pile or pile[-1] != c:
                return None
            pile.pop()
    if chaine or echappe:
        return None  # coupé au milieu d'un mot : on ne peut pas réparer sans inventer
    return bout + "".join(reversed(pile))


def extraire_json(texte: str):
    """Trouve le premier objet (ou tableau) JSON de la réponse du modèle.

    Si la réponse a été coupée en plein JSON, on referme les accolades manquantes
    au lieu de prendre un morceau imbriqué pour le tout.
    """
    t = re.sub(r"```(?:json)?", "", texte)
    candidats = []
    for ouvrant, fermant in (("{", "}"), ("[", "]")):
        i = t.find(ouvrant)
        if i != -1:
            candidats.append((i, ouvrant, fermant))
    for i, debut, fin in sorted(candidats):
        borne = _fin_equilibree(t, i, debut, fin)
        essais = [t[i:borne]] if borne is not None else []
        repare = _fermer_coupe(t[i:], debut, fin)
        if repare is not None:
            essais.append(repare)
        for morceau in essais:
            try:
                return json.loads(morceau)
            except json.JSONDecodeError:
                continue
    return None


def _index(objet: dict) -> dict:
    return {sans_accents(str(k)).lower().strip(): v for k, v in objet.items()}


def _cle_numero(t: object) -> str:
    return re.sub(r"[\s.)]+", "", str(t)).lower()


# ---------------------------------------------------------------- sujet

def normaliser_sujet(data, image: str | Path, moteur: "Moteur", brut: str,
                     secondes: float) -> dict:
    """Met la réponse du modèle dans une forme stable, que le professeur peut relire."""
    titre = ""
    questions: list = []
    if isinstance(data, list):
        questions = data
    elif isinstance(data, dict):
        i = _index(data)
        titre = str(i.get("titre") or i.get("title") or "")
        questions = i.get("questions") or i.get("exercices") or i.get("items") or []
        if not questions:  # parfois {"sujet": {"questions": [...]}}
            for v in data.values():
                if isinstance(v, dict) and any(k in _index(v) for k in ("questions", "exercices")):
                    questions = _index(v).get("questions") or _index(v).get("exercices")
                    break
    if isinstance(questions, dict):  # {"1": {...}, "2": "..."}
        questions = [dict(v, n=k) if isinstance(v, dict) else {"n": k, "texte": str(v)}
                     for k, v in questions.items()]

    propres = []
    for rang, q in enumerate(questions, 1):
        if isinstance(q, str):
            q = {"texte": q}
        if not isinstance(q, dict):
            continue
        i = _index(q)
        n_sujet = str(i.get("n") or i.get("numero") or i.get("num") or "").strip()
        texte = str(i.get("texte") or i.get("enonce") or i.get("question") or "").strip()
        reponse = str(i.get("reponse") or i.get("corrige") or i.get("attendu") or "?").strip()
        # Numérotation stable 1, 2, 3... : le modèle lit parfois deux fois « Exercice 1 ».
        # Le numéro du sujet reste dans « n_sujet » pour retrouver la question sur le papier.
        propres.append({"n": str(len(propres) + 1), "n_sujet": n_sujet,
                        "texte": nettoyer(texte), "reponse": nettoyer(reponse)})

    return {
        "titre": nettoyer(titre) or Path(image).stem.replace("-", " "),
        "source": Path(image).name,
        "modele": f"{moteur.nom} ({moteur.materiel})",
        "lu_le": time.strftime("%d/%m/%Y %H:%M"),
        "secondes": round(secondes, 1),
        "valide": False,
        "valide_le": None,
        "consigne": ("Relisez chaque question et chaque réponse. Corrigez le fichier si besoin, "
                     "puis lancez : lecteur_chaine.py valider <ce fichier>"),
        "numerotation": ("Les questions sont numérotées 1, 2, 3... dans l'ordre. « n_sujet » "
                         "rappelle le numéro lu sur le sujet."),
        "questions": propres,
        "lu_brut": brut,
    }


def lire_sujet(image: str | Path, moteur: "Moteur") -> dict:
    brut, secondes, _ = moteur.lire(image, CONSIGNE_SUJET, max_mots=1200)
    data = extraire_json(brut)
    if data is None:
        rappel = CONSIGNE_SUJET + "\nTa réponse précédente n'était pas du JSON valide. Recommence."
        brut2, s2, _ = moteur.lire(image, rappel, max_mots=1200)
        secondes += s2
        brut = brut2
        data = extraire_json(brut)
    if data is None:
        raise ValueError("Le modèle n'a pas répondu en JSON. Réponse brute :\n" + brut)
    return normaliser_sujet(data, image, moteur, brut, secondes)


def verifier_sujet(sujet: dict) -> list[str]:
    """Ce qui empêche de valider : une question sans numéro, un corrigé vide ou « ? »."""
    problemes: list[str] = []
    questions = sujet.get("questions") or []
    if not questions:
        return ["Aucune question dans le fichier."]
    vus: set[str] = set()
    for q in questions:
        n = str(q.get("n") or "").strip()
        if not n:
            problemes.append("Une question n'a pas de numéro.")
        elif n in vus:
            problemes.append(f"Le numéro « {n} » apparaît deux fois.")
        vus.add(n)
        if not str(q.get("texte") or "").strip():
            problemes.append(f"Question « {n} » : énoncé vide.")
        rep = str(q.get("reponse") or "").strip()
        if not rep:
            problemes.append(f"Question « {n} » : réponse vide.")
        elif doute(rep):
            problemes.append(f"Question « {n} » : le corrigé est « {rep} », à écrire en clair.")
    return problemes


def ecrire_json(chemin: Path, donnees) -> None:
    chemin.parent.mkdir(parents=True, exist_ok=True)
    chemin.write_text(json.dumps(donnees, ensure_ascii=False, indent=2), encoding="utf-8")


def charger_sujet(fichier: Path, exiger_valide: bool = True) -> dict:
    sujet = json.loads(fichier.read_text(encoding="utf-8"))
    if exiger_valide and not sujet.get("valide"):
        raise SystemExit(
            f"Le sujet « {fichier.name} » n'est pas validé.\n"
            "Relisez le fichier, corrigez les réponses si besoin, puis lancez :\n"
            f"    lecteur_chaine.py valider \"{fichier}\""
        )
    return sujet


# ---------------------------------------------------------------- copie

def reponses_lues(data, sujet: dict) -> dict[str, str]:
    """Extrait {numéro: texte lu} de la réponse du modèle, sans rien inventer."""
    brut: dict = {}
    liste: list[str] | None = None
    eleve = ""
    if isinstance(data, dict):
        i = _index(data)
        eleve = str(i.get("eleve") or i.get("nom") or i.get("etudiant") or "").strip()
        contenu = (i.get("reponses") or i.get("reponse") or i.get("answers")
                   or i.get("resultats"))
        if isinstance(contenu, dict):
            brut = contenu
        elif isinstance(contenu, list):
            if contenu and not any(isinstance(x, dict) for x in contenu):
                liste = [nettoyer(x) if x not in (None, "") else "ILLISIBLE" for x in contenu]
            else:
                for x in contenu:
                    if isinstance(x, dict):
                        j = _index(x)
                        if j.get("n") is not None:
                            brut[str(j["n"])] = j.get("reponse") or j.get("valeur") or ""
        else:  # le modèle a répondu directement {"1a": "7/8", ...}
            brut = {k: v for k, v in data.items() if isinstance(v, (str, int, float))}

    if liste is not None:
        # Liste dans l'ordre : si elle n'a pas exactement une réponse par question,
        # l'alignement n'est pas sûr et tout va « à vérifier » (on ne décale pas).
        if len(liste) != len(sujet["questions"]):
            liste = ["ILLISIBLE"] * len(sujet["questions"])
        return {"eleve": eleve,
                "reponses": {q["n"]: v for q, v in zip(sujet["questions"], liste)}}

    par_cle = {_cle_numero(k): v for k, v in brut.items()}
    lues = {}
    for q in sujet["questions"]:
        v = par_cle.get(_cle_numero(q["n"]))
        if v in (None, "") and q.get("n_sujet"):
            v = par_cle.get(_cle_numero(q["n_sujet"]))
        lues[q["n"]] = nettoyer(v) if v not in (None, "") else "ILLISIBLE"
    return {"eleve": eleve, "reponses": lues}


# ---------------------------------------------------------------- étiquettes

MOT_EXERCICE = r"(?:exercices?|exo|exp|ex)"


@lru_cache(maxsize=2)
def _motif_etiquettes(accepte_num: bool) -> re.Pattern[str]:
    """Les étiquettes qu'un élève écrit devant une réponse.

    « Ex 2 », « Exp 2 : », « Exo n°2 », « Exercice 2. », « 1a) », « b) », et — quand le
    sujet est numéroté 1, 2, 3... — « 4. » ou « 4) ». « Explique » ne suffit pas : un
    nombre doit suivre le mot, sinon ce n'est pas une étiquette.
    """
    motif = (
        r"(?P<ex>\b" + MOT_EXERCICE + r"\s*[.:]?\s*n?\s*°?\s*(?P<num>\d{1,2})"
        r"(?:\s*[).:-]\s*|\s+)?(?P<part>[a-h])?(?![a-z0-9]))"
        r"|(?P<num_part>(?<![\w])(?P<np_num>\d{1,2})\s*(?P<np_part>[a-h])\s*[).:]\s)"
        r"|(?P<part_seule>(?<![\w])(?P<ps>[a-h])\s*[).:]\s)"
    )
    if accepte_num:
        motif += r"|(?P<num_seul>^\s*(?P<ns>\d{1,2})\s*[).]\s)"
    return re.compile(motif, re.I)


def _cle_de_marque(m: re.Match, courant: str) -> str | None:
    """L'étiquette de papier (« 1a », « 2 »...) d'une marque trouvée dans le texte."""
    g = m.groupdict()
    if g.get("num") is not None:
        return g["num"] + (g.get("part") or "").lower()
    if g.get("np_num") is not None:
        return g["np_num"] + g["np_part"].lower()
    if g.get("ns") is not None:
        return g["ns"]
    if g.get("ps") is not None:
        return courant + g["ps"].lower() if courant else None
    return None


def segments_etiquetes(transcription: str, accepte_num: bool) -> list[tuple[str, str]]:
    """Découpe la transcription en (étiquette, texte), dans l'ordre du papier.

    Une ligne sans étiquette (« et 3 x 3 = 9 ») continue le morceau précédent. Une partie
    seule (« b) ... ») reprend le numéro d'exercice de la ligne d'avant, comme un lecteur.
    """
    motif = _motif_etiquettes(accepte_num)
    morceaux: list[tuple[str, str]] = []
    courant = ""
    for brute in transcription.splitlines():
        ligne = brute.strip().lstrip("-*•·").strip()
        if not ligne or ligne.startswith("```"):
            continue
        marques: list[tuple[int, int, str]] = []
        for m in motif.finditer(ligne):
            cle = _cle_de_marque(m, courant)
            if cle is None:  # « 4. » sur un sujet à parties : ce n'est pas une étiquette
                continue
            courant = re.match(r"\d+", cle).group(0)  # type: ignore[union-attr]
            marques.append((m.start(), m.end(), cle))
        if not marques:
            if morceaux:  # suite de la réponse précédente
                morceaux[-1] = (morceaux[-1][0], (morceaux[-1][1] + " " + ligne).strip())
            continue
        avant = ligne[:marques[0][0]].strip()
        if avant and morceaux:
            morceaux[-1] = (morceaux[-1][0], (morceaux[-1][1] + " " + avant).strip())
        for i, (_debut, fin, cle) in enumerate(marques):
            fin_texte = marques[i + 1][0] if i + 1 < len(marques) else len(ligne)
            texte = ligne[fin:fin_texte].strip()
            morceaux.append((cle, re.sub(r"^[).:\]\s]+", "", texte)))
    return morceaux


def etiquette_du_texte(texte: str, defaut: str) -> str:
    """L'étiquette du papier pour une question du sujet (« 1a », « 2 »...)."""
    t = nettoyer(texte or "")
    m = re.search(r"\b" + MOT_EXERCICE + r"\s*[.:]?\s*n?\s*°?\s*(\d{1,2})", t, re.I)
    if not m:
        return _cle_numero(defaut)
    part = ""
    m2 = re.search(r"\b([a-h])\)", t[m.end():], re.I)  # « Exercice 1. Calcule : a) ... »
    if m2:
        part = m2.group(1).lower()
    return m.group(1) + part


def cles_du_sujet(sujet: dict) -> dict[str, str]:
    """Étiquette de papier -> numéro de question. Une étiquette en double reste ambiguë."""
    vues: dict[str, list[str]] = {}
    for q in sujet["questions"]:
        vues.setdefault(etiquette_du_texte(q.get("texte", ""), q["n"]), []).append(q["n"])
    return {cle: ns[0] for cle, ns in vues.items() if len(ns) == 1}


def aligner_par_etiquettes(transcription: str, sujet: dict) -> dict[str, str] | None:
    """Range les réponses par leur étiquette, en code : instantané, et ça ne décale pas.

    Renvoie None s'il n'y a aucune étiquette exploitable : le modèle relit alors le texte.
    Une étiquette absente donne « ILLISIBLE » pour cette question seule, jamais un décalage.
    """
    cles = cles_du_sujet(sujet)
    if not cles:
        return None
    accepte_num = all(c.isdigit() for c in cles)
    rep: dict[str, str] = {}
    for cle, texte in segments_etiquetes(transcription, accepte_num):
        n = cles.get(cle)
        if n and texte:
            rep[n] = nettoyer(texte)  # le dernier morceau est la réponse finale
    if not rep:
        return None
    return {q["n"]: rep.get(q["n"], "ILLISIBLE") for q in sujet["questions"]}


def nom_depuis_transcription(transcription: str) -> str:
    """« Élève A - 6e B » en tête de copie, quand le modèle le recopie."""
    for ligne in transcription.splitlines()[:4]:
        m = re.search(r"(?:élève|eleve|nom)\s*[:\-]?\s*(.+)", ligne, re.I)
        if m:
            return m.group(1).strip(" .:-")
    return ""


def lire_copie(image: str | Path, sujet: dict, moteur: "Moteur") -> dict:
    """Un passage (transcription), puis le rangement par étiquette en code.

    Le premier passage est le point fort du modèle (essai 5 : 142/144 caractères justes).
    Le rangement par étiquette est du calcul : il ne peut ni inventer ni décaler, et une
    étiquette absente donne « à vérifier » pour cette question seulement. Le modèle ne
    relit le texte (2e passage, ~13 s de plus) que si la copie n'a aucune étiquette.
    """
    transcription, s1, _ = moteur.lire(image, TRANSCRIPTION_COPIE, max_mots=600)
    secondes, brut, passages = s1, "", 1
    lues = aligner_par_etiquettes(transcription, sujet)
    methode = "etiquettes"
    if lues is None:  # aucune étiquette : secours par le modèle, sur le texte seul
        methode, passages = "modele", 2
        consigne = consigne_relecture(sujet, transcription)
        brut, s2, _ = moteur.lire_texte(consigne, max_mots=700)
        secondes += s2
        data = extraire_json(brut)
        if data is None:
            rappel = consigne + "\nTa réponse précédente n'était pas du JSON valide. Recommence, JSON seulement."
            brut2, s3, _ = moteur.lire_texte(rappel, max_mots=700)
            secondes += s3
            brut = brut2
            data = extraire_json(brut)
        if data is None:
            raise ValueError("Le modèle n'a pas répondu en JSON. Réponse brute :\n" + brut)
        lues = reponses_lues(data, sujet)["reponses"]
    eleve = nom_depuis_transcription(transcription)
    if not eleve and brut:
        eleve = reponses_lues(extraire_json(brut) or {}, sujet)["eleve"]
    return {"eleve": eleve, "reponses": lues, "transcription": transcription,
            "secondes": secondes, "passages": passages, "methode": methode, "lu_brut": brut}


def corriger(sujet: dict, reponses: dict[str, str]) -> dict:
    details = {}
    for q in sujet["questions"]:
        lue = reponses.get(q["n"], "ILLISIBLE")
        e = etat(lue, q["reponse"])
        d = {"lu": lue, "attendu": q["reponse"], "etat": e}
        if e == "juste":
            r = remarque(lue, q["reponse"])
            if r:
                d["remarque"] = r
        details[q["n"]] = d
    justes = [n for n, d in details.items() if d["etat"] == "juste"]
    faux = [n for n, d in details.items() if d["etat"] == "faux"]
    a_verifier = [n for n, d in details.items() if d["etat"] == "a_verifier"]
    return {
        "details": details,
        "justes": len(justes),
        "sur": len(details),
        "faux": len(faux),
        "a_verifier": a_verifier,
        "note": f"{len(justes)}/{len(details)}",
    }


# ---------------------------------------------------------------- affichage

def afficher_sujet(sujet: dict) -> None:
    print(f"\nSujet : {sujet.get('titre')}  ({len(sujet['questions'])} questions)")
    for q in sujet["questions"]:
        lu = f"  [sujet : {q['n_sujet']}]" if q.get("n_sujet") and q["n_sujet"] != q["n"] else ""
        print(f"  {q['n']:>4}  {q['texte']}{lu}")
        print(f"        -> {q['reponse']}")


def afficher_copie(nom: str, copie: dict) -> None:
    tete = f"{nom:34s}"
    if copie.get("eleve"):
        tete += f" élève {copie['eleve']:<6s}"
    tete += f" {copie['note']}"
    if copie["a_verifier"]:
        tete += f"  ({len(copie['a_verifier'])} à vérifier : {', '.join(copie['a_verifier'])})"
    print(tete)
    for n, d in copie["details"].items():
        marque = {"juste": "ok", "faux": "FAUX", "a_verifier": "?"}[d["etat"]]
        extra = f"  ({d['remarque']})" if d.get("remarque") else ""
        print(f"    {n:>4}  {d['lu']:<18} attendu {d['attendu']:<18} {marque}{extra}")


# ---------------------------------------------------------------- commandes

def commande_sujet(args) -> None:
    image = Path(args.image)
    if not image.exists():
        raise SystemExit(f"Image absente : {image}")
    sortie = Path(args.sortie) if args.sortie else RESULTATS / f"{image.stem}.sujet.json"
    with Moteur(args.modele, args.materiel, cote_max=args.cote,
                args_serveur=OPTIONS_SERVEUR) as moteur:
        print(f"Moteur {args.modele} ({args.materiel}) chargé en {moteur.duree_chargement:.0f} s")
        sujet = lire_sujet(image, moteur)
        sujet["incidents"] = moteur.incidents
        sujet["materiel_final"] = moteur.materiel
    ecrire_json(sortie, sujet)
    afficher_sujet(sujet)
    print(f"\nÉcrit : {sortie}")
    print("À FAIRE PAR LE PROFESSEUR : relire ce fichier, corriger les réponses,")
    print(f"puis lancer :  lecteur_chaine.py valider \"{sortie}\"")
    print("Aucune copie n'est corrigée tant que le sujet n'est pas validé.")


def commande_valider(args) -> None:
    fichier = Path(args.sujet)
    sujet = charger_sujet(fichier, exiger_valide=False)
    afficher_sujet(sujet)
    problemes = verifier_sujet(sujet)
    if problemes:
        print("\nImpossible de valider :")
        for p in problemes:
            print("  -", p)
        raise SystemExit(1)
    sujet["valide"] = True
    sujet["valide_le"] = time.strftime("%d/%m/%Y %H:%M")
    ecrire_json(fichier, sujet)
    print(f"\nVALIDÉ : {fichier}")
    non_numeriques = [q["n"] for q in sujet["questions"] if valeurs(q["reponse"]) is None]
    if non_numeriques:
        print("Attention : ces corrigés ne sont pas des nombres, la comparaison se fera "
              "mot à mot : " + ", ".join(non_numeriques))


def commande_copies(args) -> None:
    sujet = charger_sujet(Path(args.sujet))
    images: list[Path] = []
    for a in args.images:
        p = Path(a)
        if p.is_dir():
            images += [x for x in sorted(p.iterdir()) if x.suffix.lower() in EXPRESSIONS]
        elif p.exists():
            images.append(p)
        else:
            print(f"Absent, ignoré : {p}")
    if not images:
        raise SystemExit("Aucune image à lire.")
    dossier = Path(args.dossier) if args.dossier else RESULTATS / Path(args.sujet).stem

    resultats = []
    with Moteur(args.modele, args.materiel, cote_max=args.cote,
                args_serveur=OPTIONS_SERVEUR) as moteur:
        print(f"Moteur {args.modele} ({args.materiel}) chargé en {moteur.duree_chargement:.0f} s")
        for image in images:
            debut = time.perf_counter()
            try:
                lecture = lire_copie(image, sujet, moteur)
            except Exception as e:  # noqa: BLE001 - une image ratée ne doit pas arrêter la classe
                print(f"{image.name:34s} ÉCHEC : {e!r}")
                resultats.append({"fichier": image.name, "erreur": repr(e)})
                continue
            copie = corriger(sujet, lecture["reponses"])
            total = time.perf_counter() - debut
            ligne = {
                "fichier": image.name,
                "eleve": lecture.get("eleve", ""),
                "secondes": round(lecture["secondes"], 1),
                "secondes_totales": round(total, 1),
                "passages": lecture.get("passages", 1),
                "methode": lecture.get("methode", ""),
                "transcription": lecture.get("transcription", ""),
                **copie,
                "lu_brut": lecture["lu_brut"],
            }
            resultats.append(ligne)
            ecrire_json(dossier / f"{image.stem}.copie.json", ligne)
            afficher_copie(image.name, copie)
        materiel_final, incidents = moteur.materiel, list(moteur.incidents)

    lues = [r for r in resultats if "erreur" not in r]
    resume = {
        "date": time.strftime("%d/%m/%Y %H:%M"),
        "sujet": sujet.get("titre"),
        "modele": f"{args.modele} ({materiel_final})",
        "images": len(images),
        "copies_lues": len(lues),
        "secondes_mediane": round(median(r["secondes"] for r in lues), 1) if lues else None,
        "justes": sum(r["justes"] for r in lues),
        "faux": sum(r["faux"] for r in lues),
        "a_verifier": sum(len(r["a_verifier"]) for r in lues),
        "incidents": incidents,
    }
    ecrire_json(dossier / "resultats.json", {"resume": resume, "copies": resultats})
    print(f"\n{resume['copies_lues']}/{resume['images']} copies lues · "
          f"médiane {resume['secondes_mediane']} s par copie · "
          f"{resume['justes']} justes, {resume['faux']} faux, {resume['a_verifier']} à vérifier")
    print(f"Résultats : {dossier / 'resultats.json'}")
    if incidents:
        print("Pannes rattrapées : " + " ; ".join(incidents))


# ---------------------------------------------------------------- autotest

CAS = [
    ("3/4", "6/8", "juste"),
    ("6/8", "3/4", "juste"),
    ("0,75", "3/4", "juste"),
    ("0.75", "3/4", "juste"),
    ("= 0,75", "3,4", "faux"),
    ("2/3", "2/3", "juste"),
    ("6/9", "2/3", "juste"),
    ("4/12", "2/3", "faux"),
    ("3,4", "0,75", "faux"),
    ("9 mangues", "9", "juste"),
    ("9. Elle donne 9 mangues.", "9", "juste"),
    ("3/4 = 0,75", "0,75", "juste"),
    ("2/3 - 1/6 = 3/6", "1/2", "juste"),
    ("3/4 + 1/8", "7/8", "a_verifier"),
    ("4/12", "7/8", "faux"),
    ("9", "9 mangues", "juste"),
    ("ILLISIBLE", "7/8", "a_verifier"),
    ("", "7/8", "a_verifier"),
    ("7 sur 8", "7/8", "a_verifier"),
    ("0,75 ou 0,8", "0,75", "a_verifier"),
    ("3/10 ; 2/5 ; 1/2", "0,3 ; 0,4 ; 0,5", "juste"),
    ("3/10 ; 1/2 ; 2/5", "3/10 ; 2/5 ; 1/2", "faux"),
    ("1/2 ; 2/5 ; 3/10", "3/10 ; 2/5 ; 1/2", "faux"),
    ("3/10 = 2/5 ; 1/2", "3/10 ; 2/5 ; 1/2", "juste"),
    ("3/10, 2/5, 1/2", "3/10 ; 2/5 ; 1/2", "juste"),
    ("3/10 : 2/5 : 1/2", "3/10 ; 2/5 ; 1/2", "juste"),
    ("1/2", "3/10 ; 2/5 ; 1/2", "a_verifier"),
    ("0,75", "3/4", "juste"),
    ("3/4 = 0,75", "3/4", "juste"),
    ("oui", "oui", "juste"),
    ("Oui.", "oui", "juste"),
    ("non", "oui", "faux"),
    ("7/8", "7/8", "juste"),
]


def commande_autotest(_args) -> None:
    """Vérifie la comparaison par le calcul, sans téléphone ni modèle."""
    fautes = 0
    for lue, attendue, voulu in CAS:
        obtenu = etat(lue, attendue)
        if obtenu != voulu:
            fautes += 1
            print(f"  FAUX  « {lue} » contre « {attendue} » : {obtenu}, attendu {voulu}")
    r = remarque("6/9", "2/3")
    if r != "écriture non simplifiée":
        fautes += 1
        print(f"  FAUX  remarque 6/9 : {r!r}")
    if remarque("7/8", "7/8"):
        fautes += 1
        print("  FAUX  remarque 7/8 : il ne devrait pas y en avoir")
    json_cas = [
        ('```json\n{"titre": "T", "questions": []}\n```', {"titre": "T", "questions": []}),
        ('Réponse : {"a": {"b": 1}} et voilà.', {"a": {"b": 1}}),
        ('{"titre": "T", "questions": [{"n": "1", "texte": "x", "reponse": "1/2"}',
         {"titre": "T", "questions": [{"n": "1", "texte": "x", "reponse": "1/2"}]}),
        ('[{"n": "1"}, {"n": "2"}]', [{"n": "1"}, {"n": "2"}]),
        ('[{"n": "1"}, {"n": "2"', [{"n": "1"}, {"n": "2"}]),
        ('{"a": 1, "b": "cou', None),
    ]
    for texte, voulu in json_cas:
        obtenu = extraire_json(texte)
        if obtenu != voulu:
            fautes += 1
            print(f"  FAUX  extraire_json({texte[:30]!r}...) : {obtenu!r}, attendu {voulu!r}")
    sujet_test = {"questions": [{"n": "1"}, {"n": "2"}, {"n": "3"}]}
    reponses_cas = [
        ({"reponses": ["a", "b", "c"]}, ["a", "b", "c"]),
        ({"reponses": ["a", "b"]}, ["ILLISIBLE", "ILLISIBLE", "ILLISIBLE"]),
        ({"reponses": {"1": "a", "2": "b", "3": "c"}}, ["a", "b", "c"]),
    ]
    for data, voulu in reponses_cas:
        obtenu = list(reponses_lues(data, sujet_test)["reponses"].values())
        if obtenu != voulu:
            fautes += 1
            print(f"  FAUX  reponses_lues({data!r}) : {obtenu!r}, attendu {voulu!r}")
    sujets_cas = [
        ({"questions": [{"n": "1", "texte": "3/4 + 1/8 ?", "reponse": "7/8"}]}, 0),
        ({"questions": [{"n": "1", "texte": "a", "reponse": "1"},
                        {"n": "1", "texte": "b", "reponse": "2"}]}, 1),
        ({"questions": [{"n": "1", "texte": "a", "reponse": ""}]}, 1),
        ({"questions": [{"n": "1", "texte": "a", "reponse": "?"}]}, 1),
        ({"questions": []}, 1),
    ]
    for sujet, voulu in sujets_cas:
        obtenu = len(verifier_sujet(sujet))
        if obtenu != voulu:
            fautes += 1
            print(f"  FAUX  verifier_sujet({sujet!r}) : {obtenu} problème(s), attendu {voulu}")
    sujet_etiq = {"questions": [
        {"n": "1", "texte": "Exercice 1. Calcule : a) 3/4 + 1/8", "reponse": "7/8"},
        {"n": "2", "texte": "Exercice 1. b) 2/3 - 1/6", "reponse": "1/2"},
        {"n": "3", "texte": "Exercice 2. Simplifie la fraction 12/18.", "reponse": "2/3"},
        {"n": "4", "texte": "Exercice 3. Range : 2/5 ; 1/2 ; 3/10.", "reponse": "3/10 ; 2/5 ; 1/2"},
        {"n": "5", "texte": "Exercice 4. Awa donne 3/8 de 24 mangues.", "reponse": "9 mangues"},
        {"n": "6", "texte": "Exercice 5. 3/4 en décimal.", "reponse": "0,75"},
    ]}
    etiq_cas = [
        ("Ex 1 a) 3/4 + 1/8 = 7/8\nb) 2/3 - 1/6 = 1/2\nEx 2 12/18 = 2/3\n"
         "Ex 3 3/10 ; 2/5 ; 1/2\nEx 4 9 mangues\nEx 5 0,75", ["juste"] * 6),
        # Ligne perdue : la réponse 3 manque, les suivantes ne doivent PAS glisser.
        ("Ex 1 a) 7/8\nb) 1/2\nEx 3 3/10 ; 2/5 ; 1/2\nEx 4 9 mangues\nEx 5 0,75",
         ["juste", "juste", "a_verifier", "juste", "juste", "juste"]),
        # « Exp » et « Exo » doivent être reconnus (5 réponses perdues avec Qwen, dit l'équipe).
        ("Ex 1 a) 7/8\nb) 1/2\nExp 2 12/18 = 2/3\nExo 3 3/10 ; 2/5 ; 1/2\n"
         "Exercice 4. 9 mangues\nEx 5 0,75", ["juste"] * 6),
    ]
    for transcription, voulus in etiq_cas:
        rep = aligner_par_etiquettes(transcription, sujet_etiq)
        obtenu = [etat(rep[q["n"]], q["reponse"]) for q in sujet_etiq["questions"]] if rep else []
        if obtenu != voulus:
            fautes += 1
            print(f"  FAUX  alignement : {obtenu}, attendu {voulus}")
    if aligner_par_etiquettes("7/8\n1/2\n2/3", sujet_etiq) is not None:
        fautes += 1
        print("  FAUX  sans étiquette : l'alignement devrait rendre la main au modèle")
    sujet_num = {"questions": [{"n": "1", "texte": "Question 1.", "reponse": "A"},
                               {"n": "2", "texte": "Question 2.", "reponse": "B"}]}
    rep = aligner_par_etiquettes("1) A\n2) B", sujet_num)
    if not rep or [rep["1"], rep["2"]] != ["A", "B"]:
        fautes += 1
        print(f"  FAUX  étiquettes numériques : {rep!r}")
    rep = aligner_par_etiquettes("Ex 2 2/3\nEx 2 9/9", sujet_etiq)
    if not rep or rep["3"] != "9/9":
        fautes += 1
        print(f"  FAUX  étiquette en double : {rep!r}")
    total = (len(CAS) + 2 + len(json_cas) + len(reponses_cas) + len(sujets_cas)
             + len(etiq_cas) + 3)
    print(f"{total - fautes}/{total} règles justes "
          "(comparaison, JSON, alignement par étiquette et validation du corrigé)")
    if fautes:
        raise SystemExit(1)


def main() -> None:
    p = argparse.ArgumentParser(description="Chaîne de lecture Relais (Gemma 4 E2B, hors connexion).")
    p.add_argument("--modele", default=MODELE)
    p.add_argument("--materiel", default=MATERIEL, choices=("vulkan", "cpu"))
    p.add_argument("--cote", type=int, default=1280, help="côté maximum de l'image envoyée")
    sous = p.add_subparsers(dest="commande", required=True)

    s = sous.add_parser("sujet", help="lire la photo d'un sujet et proposer le corrigé")
    s.add_argument("image")
    s.add_argument("--sortie")
    s.set_defaults(fonction=commande_sujet)

    v = sous.add_parser("valider", help="valider le corrigé relu par le professeur")
    v.add_argument("sujet")
    v.set_defaults(fonction=commande_valider)

    c = sous.add_parser("copies", help="lire des copies et calculer les notes")
    c.add_argument("sujet")
    c.add_argument("images", nargs="+")
    c.add_argument("--dossier")
    c.set_defaults(fonction=commande_copies)

    t = sous.add_parser("autotest", help="vérifier la comparaison par le calcul")
    t.set_defaults(fonction=commande_autotest)

    args = p.parse_args()
    args.fonction(args)


if __name__ == "__main__":
    main()
