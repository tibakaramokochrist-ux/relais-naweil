"""Essai 5 : le lecteur universel lit-il les sujets et les copies ? DONNÉES SYNTHÉTIQUES.

Images : essais/lecteur/ (fabriquer_lecteur.py). Pour chaque modèle et chaque image :
- recopie : part des caractères justes (1 - taux d'erreur de caractères) ;
- copies : la réponse finale de chaque exercice, retrouvée dans le texte lu par notre code,
  est-elle celle que l'élève a écrite ? (on mesure la lecture, pas si l'élève a juste) ;
- sujets : le modèle retrouve-t-il les questions ? (modèles généralistes seulement) ;
- temps par image.

Lancer : ..\\.venv\\Scripts\\python essais\\essai_lecteur.py glm-ocr [qwen3-vl-2b ...] [--vulkan] [--photo|--scan] [--limite N]
"""
from __future__ import annotations

import json
import re
import sys
import time
from fractions import Fraction
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from lecteur_ia import MODELES, Moteur  # noqa: E402

ICI = Path(__file__).resolve().parent
DOSSIER = ICI / "lecteur"
COMPRENDRE = ("Voici la photo d'un sujet d'examen. Donne la liste de toutes les questions, "
              "en JSON seulement, sous la forme [{\"n\": \"numéro\", \"texte\": \"énoncé\"}].")


# ------------------------------------------------------------ mesures
def distance(a: str, b: str) -> int:
    prec = list(range(len(b) + 1))
    for i, ca in enumerate(a, 1):
        cur = [i]
        for j, cb in enumerate(b, 1):
            cur.append(min(prec[j] + 1, cur[j - 1] + 1, prec[j - 1] + (ca != cb)))
        prec = cur
    return prec[-1]


def propre(t: str) -> str:
    t = re.sub(r"```\w*|\*\*|#+ |^\s*[-*] ", "", t, flags=re.M)
    return re.sub(r"\s+", " ", t).strip()


def justesse_caracteres(lu: str, vrai: str) -> float:
    a, b = propre(lu), propre(vrai)
    return max(0.0, 1 - distance(a, b) / max(1, len(b)))


# ------------------------------------------------------------ réponses finales
PREFIXES = {"1a": r"ex\s*1\s*a\)?", "1b": r"(?<![a-z])b\)", "2": r"ex\s*2", "3": r"ex\s*3", "4": r"ex\s*4", "5": r"ex\s*5"}


def valeur(t: str):
    """'3/4', '0,75', '9' -> nombre exact ; None si illisible."""
    t = t.strip().replace(" ", "").replace(".", ",").rstrip(",")
    try:
        if "/" in t:
            n, d = t.split("/")
            return Fraction(int(n), int(d))
        return Fraction(t.replace(",", "."))
    except (ValueError, ZeroDivisionError):
        return None


def meme_ecriture(a: str, b: str) -> bool:
    """La réponse lue est-elle exactement celle écrite ? 6/9 n'est pas 2/3 : on lit, on ne juge pas."""
    norm = lambda s: re.sub(r"\s+", "", s).replace(".", ",")
    return norm(a) == norm(b)


def finales(texte: str) -> dict[str, str]:
    """Retrouve la réponse finale de chaque exercice dans le texte lu (code déterministe)."""
    lignes = [l.strip() for l in propre_lignes(texte)]
    res = {}
    for n, motif in PREFIXES.items():
        for l in lignes:
            m = re.match(r"\W*" + motif + r"\s*(.*)$", l, flags=re.I)
            if not m:
                continue
            reste = m.group(1)
            if n == "3":
                res[n] = " ; ".join(re.findall(r"\d+\s*/\s*\d+", reste)).replace(" ", "").replace(";", " ; ")
            elif n == "4":
                nombres = re.findall(r"\d+", reste.split("=")[-1]) or re.findall(r"\d+", reste)
                res[n] = nombres[-1] if nombres else ""
            else:
                fin = reste.split("=")[-1]
                m2 = re.search(r"\d+\s*[/,.]\s*\d+|\d+", fin)
                res[n] = re.sub(r"\s+", "", m2.group(0)) if m2 else ""
            break
    return res


def propre_lignes(t: str) -> list[str]:
    t = re.sub(r"```\w*|\*\*", "", t)
    return [l for l in t.splitlines() if l.strip()]


def questions_trouvees(lu: str, attendues: list) -> float:
    m = re.search(r"\[.*\]", lu, flags=re.S)
    try:
        qs = json.loads(m.group(0)) if m else []
    except json.JSONDecodeError:
        return 0.0
    textes = [propre(str(q.get("texte", ""))) for q in qs if isinstance(q, dict)]
    # On accepte une question retrouvée sans son préfixe (« Exercice 1. ») ou regroupée avec
    # sa voisine (1 a et 1 b dans la même question) : c'est bien la question du sujet.
    sans_prefixe = lambda s: re.sub(r"^(exercice\s*\d+\s*[.:]\s*|[a-z]\)\s*)", "", s, flags=re.I)
    textes = [sans_prefixe(x).lower() for x in textes]
    ok = 0
    for a in attendues:
        cible = sans_prefixe(propre(a["texte"])).lower()
        if any(justesse_caracteres(t, cible) >= 0.8 or cible in t for t in textes):
            ok += 1
    return ok / len(attendues)


# ------------------------------------------------------------ essai
def main() -> None:
    args = sys.argv[1:]
    modeles = [a for a in args if a in MODELES] or list(MODELES)
    materiel = "vulkan" if "--vulkan" in args else "cpu"
    limite = int(args[args.index("--limite") + 1]) if "--limite" in args else None
    verite = json.loads((DOSSIER / "verite.json").read_text(encoding="utf-8"))["images"]
    noms = sorted(verite)
    if "--photo" in args:
        noms = [n for n in noms if n.endswith("photo")]
    if "--scan" in args:
        noms = [n for n in noms if n.endswith("scan")]
    noms = noms[:limite] if limite else noms

    fichier = ICI / "resultats_essai5_lecteur.json"
    tous = json.loads(fichier.read_text(encoding="utf-8")) if fichier.exists() else {}
    for mod in modeles:
        cle = f"{mod} ({materiel})"
        print(f"\n=== {cle}", flush=True)
        details = []
        with Moteur(mod, materiel) as m:
            print(f"    chargé en {m.duree_chargement:.0f} s", flush=True)
            for nom in noms:
                v = verite[nom]
                try:
                    lu, s, tim = m.lire(DOSSIER / v["fichier"], m.consigne_transcrire)
                except Exception as e:  # noqa: BLE001 - une image ratée ne doit pas arrêter l'essai
                    details.append({"image": nom, "type": v["type"], "erreur": repr(e)})
                    print(f"    {nom:32s} ÉCHEC {e!r}", flush=True)
                    continue
                d = {"image": nom, "type": v["type"], "secondes": round(s, 1),
                     "caracteres_justes": round(justesse_caracteres(lu, v["texte"]), 3), "lu": lu}
                if v["type"] == "copie":
                    f = finales(lu)
                    d["reponses_lues"] = {n: {"vrai": vr, "lu": f.get(n), "ok": meme_ecriture(f.get(n) or "", vr)}
                                          for n, vr in v["finales"].items()}
                elif mod != "glm-ocr":
                    lu2, s2, _ = m.lire(DOSSIER / v["fichier"], COMPRENDRE)
                    d["questions_trouvees"] = round(questions_trouvees(lu2, v["questions"]), 2)
                    d["secondes_comprendre"] = round(s2, 1)
                    d["comprendre"] = lu2
                details.append(d)
                rep = d.get("reponses_lues")
                extra = f"  réponses {sum(x['ok'] for x in rep.values())}/{len(rep)}" if rep else (
                    f"  questions {d['questions_trouvees']:.0%}" if "questions_trouvees" in d else "")
                print(f"    {nom:32s} {s:6.1f} s  caractères {d['caracteres_justes']:.0%}{extra}", flush=True)
        rates = [d for d in details if "erreur" in d]
        details = [d for d in details if "erreur" not in d]
        copies = [d for d in details if d["type"] == "copie"]
        rep = [x for d in copies for x in d["reponses_lues"].values()]
        resume = {
            "images": len(details), "chargement_s": round(m.duree_chargement, 1),
            "secondes_par_image": round(sum(d["secondes"] for d in details) / len(details), 1),
            "caracteres_justes_moyenne": round(sum(d["caracteres_justes"] for d in details) / len(details), 3),
            "images_ratees": len(rates), "materiel_final": m.materiel, "incidents": m.incidents,
        }
        for version in ("scan", "photo"):
            rv = [x for d in copies if d["image"].endswith(version) for x in d["reponses_lues"].values()]
            if rv:
                resume[f"reponses_bien_lues_{version}"] = f"{sum(x['ok'] for x in rv)}/{len(rv)}"
        if rep:
            resume["reponses_bien_lues"] = f"{sum(x['ok'] for x in rep)}/{len(rep)}"
        qs = [d["questions_trouvees"] for d in details if "questions_trouvees" in d]
        if qs:
            resume["questions_trouvees_moyenne"] = round(sum(qs) / len(qs), 2)
        print("    " + json.dumps(resume, ensure_ascii=False), flush=True)
        tous[cle] = {"date": time.strftime("%Y-%m-%d %H:%M"), "donnees": "synthétiques", "resume": resume, "details": details + rates}
        fichier.write_text(json.dumps(tous, ensure_ascii=False, indent=1), encoding="utf-8")


if __name__ == "__main__":
    main()
