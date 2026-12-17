"""Console de crise : rejoue devant le jury les pannes du cahier des charges.

Chaque scenario fait tourner le VRAI programme (lecture, scanner, diagnostic,
paquets, prochain controle, Dabord) dans des conditions de panne, et affiche
ce qui tient et ce qui ne tient pas. Les feuilles sont fabriquees par le
programme (donnees synthetiques) : c'est dit a l'ecran, et ce n'est pas un
essai sur le terrain.

Utilisation :
  python crise.py            tous les scenarios
  python crise.py 2 4        seulement les scenarios 2 et 4
  python crise.py --liste
"""
from __future__ import annotations

import datetime as dt
import json
import random
import shutil
import socket
import subprocess
import sys
import tempfile
import time
from pathlib import Path

import cv2
import numpy as np

RACINE = Path(__file__).resolve().parent
sys.path.insert(0, str(RACINE / "essais"))
import diagnostic as D  # noqa: E402
import essai_video as V  # noqa: E402
import feuille as F  # noqa: E402
import lecture as L  # noqa: E402
import paquet as P  # noqa: E402
import prochain_controle as PC  # noqa: E402
import scanner as SC  # noqa: E402
import simuler as S  # noqa: E402

EV = json.loads((RACINE / "evaluations" / "fractions-6e-01.json").read_text(encoding="utf-8"))
RESS = json.loads((RACINE / "ressources" / "fractions.json").read_text(encoding="utf-8"))
JOUR = dt.date(2026, 12, 15)


class SansReseau:
    """Coupe le reseau pour tout le programme : toute tentative de connexion est comptee puis refusee."""

    def __init__(self):
        self.tentatives = 0

    def __enter__(self):
        self._connect, self._create = socket.socket.connect, socket.create_connection

        def refus(*a, **k):
            self.tentatives += 1
            raise OSError("reseau coupe (console de crise)")
        socket.socket.connect = refus
        socket.create_connection = refus
        return self

    def __exit__(self, *a):
        socket.socket.connect, socket.create_connection = self._connect, self._create


def chaine_complete(dossier: Path, nb: int, groupe: int = 1, graine: int = 1) -> dict:
    """Camera -> correction -> diagnostic -> paquets + fiches papier -> controle suivant."""
    t0 = time.perf_counter()
    res = V.essai(nb, groupe, graine, dossier)
    t1 = time.perf_counter()
    bilan = json.loads((dossier / "resultats.json").read_text(encoding="utf-8"))
    paquets = [P.fabriquer(EV, e, "6e B", JOUR, RESS) for e in bilan["eleves"]]
    (dossier / "paquets").mkdir(exist_ok=True)
    for p in paquets:
        SC.ecrire_sur(dossier / "paquets" / f"{p['eleve']}.relais.json", json.dumps(p, ensure_ascii=False, separators=(",", ":")))
    P.imprimer_fiches(paquets, dossier / "fiches-papier.pdf")
    suivant, _ = PC.composer(EV, bilan, 20)
    t2 = time.perf_counter()
    return {"lecture": res, "paquets": len(paquets), "questions_controle_suivant": len(suivant["questions"]),
            "calcul_camera_s": round(t1 - t0, 1), "calcul_diagnostic_paquets_s": round(t2 - t1, 1),
            "taille_paquet_moyenne_ko": round(np.mean([len(json.dumps(p, ensure_ascii=False, separators=(",", ":")).encode()) for p in paquets]) / 1024, 1)}


# ---------------------------------------------------------------- scenarios

def s1_hors_ligne(tmp: Path) -> dict:
    """Internet coupe ET fournisseur d'IA en panne."""
    with SansReseau() as r:
        c = chaine_complete(tmp / "s1", 12)
    ok = r.tentatives == 0 and c["lecture"]["validees"] == 12 and c["paquets"] == 12
    return {"tient": ok, "mesures": {"tentatives_de_connexion": r.tentatives, **c},
            "explication": "Toute la chaine a tourne avec le reseau coupe : aucune connexion tentee. "
                           "Il n'y a pas de fournisseur d'IA : lecture (vision par ordinateur), diagnostic et "
                           "controle suivant sont calcules sur le PC du professeur."}


def s2_coupure_courant(tmp: Path) -> dict:
    """Le PC s'eteint au milieu de la correction (copie 18 sur 30)."""
    rng = random.Random(7)
    passages, total = V.scenario(30, rng)
    coupure = passages[17][0] + 0.2          # pendant que la feuille 18 est devant la camera
    dossier = tmp / "s2"
    sc = SC.Scanner(EV, dossier)
    t = 0.0
    while t < coupure:
        sc.traiter(V.image_a(t, passages, rng), t)
        t += 1 / V.IPS
    avant = sum(1 for s in sc.suivis.values() if s.validee)
    del sc                                    # pas de terminer() : le courant est coupe
    with open(dossier / "journal.jsonl", "a", encoding="utf-8") as f:
        f.write('{"evaluation": "fractions-6e-01", "duree": 0.4, "resul')  # ligne coupee en pleine ecriture
    sc = SC.Scanner(EV, dossier)              # on rallume
    reprises = sc.reprises
    t = passages[17][0] - 0.1                 # le professeur remontre la feuille en cours
    while t < total:
        sc.traiter(V.image_a(t, passages, rng), t)
        t += 1 / V.IPS
    bilan = sc.terminer(t)
    vrais = {n: r for _, _, _, v, _, _ in passages for n, r in v}
    lus = {e["numero"]: e for e in bilan["eleves"]}
    fausses = sum(1 for n, e in lus.items() for d, v in zip(e["details"], vrais[n]) if not d["a_verifier"] and d["reponse"] != v)
    ok = len(lus) == 30 and reprises == avant and fausses == 0
    return {"tient": ok, "mesures": {"copies_validees_avant_coupure": avant, "copies_reprises_au_redemarrage": reprises,
                                     "copies_finales": len(lus), "reponses_fausses_non_signalees": fausses},
            "explication": f"{avant} copies etaient validees avant la coupure ; les {reprises} ont ete retrouvees dans le journal. "
                           "La ligne a moitie ecrite au moment de la coupure est ignoree. Le professeur remontre seulement "
                           "la feuille qui etait devant la camera."}


def s3_synchro_interrompue(tmp: Path) -> dict:
    """Le transfert d'un paquet vers le PC de l'eleve est coupe en plein milieu."""
    p = P.fabriquer(EV, json.loads((RACINE / "resultats" / "demo-6eB" / "resultats.json").read_text(encoding="utf-8"))["eleves"][0], "6e B", JOUR, RESS)
    texte = json.dumps(p, ensure_ascii=False, separators=(",", ":"))
    coupes_refuses = 0
    for k in range(1, 20):
        try:
            json.loads(texte[: len(texte) * k // 20])
        except json.JSONDecodeError:
            coupes_refuses += 1
    # Coupure pendant l'ecriture sur disque : l'ancien fichier doit rester entier.
    f = tmp / "s3" / "001.relais.json"
    f.parent.mkdir(parents=True, exist_ok=True)
    SC.ecrire_sur(f, texte)
    (f.with_suffix(".json.tmp")).write_text(texte[: len(texte) // 2], encoding="utf-8")   # ecriture interrompue
    ancien_intact = json.loads(f.read_text(encoding="utf-8"))["eleve"] == p["eleve"]
    # Cote eleve : les tests de Dabord (refus d'un paquet abime, reimport sans doublon).
    essais = RACINE.parent / "dabord" / "essais.exe"
    dabord = "non lance (essais.exe absent)"
    dabord_ok = False
    if essais.exists():
        sortie = subprocess.run([str(essais)], capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=600).stdout.strip()
        dabord = sortie.splitlines()[-1] if sortie else "?"
        dabord_ok = "0 échec" in dabord
    ok = coupes_refuses == 19 and ancien_intact and dabord_ok
    return {"tient": ok, "mesures": {"paquets_coupes_essayes": 19, "paquets_coupes_refuses": coupes_refuses,
                                     "ancien_fichier_intact_apres_coupure": ancien_intact, "tests_dabord": dabord},
            "explication": "Un paquet coupe n'est jamais lu a moitie : il est refuse, et on le renvoie. "
                           "Renvoyer deux fois le meme paquet ne cree pas de doublon dans Dabord (cle evaluation/tache)."}


def _feuille_crayon(numero, reponses, rng, ton):
    img = S.feuille_vierge(20).copy()
    marques = [F.centre_numero(c, int(ch)) for c, ch in enumerate(numero)]
    marques += [F.centre_reponse(q, F.OPTIONS.index(r)) for q, r in enumerate(reponses, 1) if r]
    for x, y in marques:
        r = int(F.RAYON * S.ECHELLE * rng.uniform(0.8, 1.0))
        cv2.ellipse(img, (x * S.ECHELLE, y * S.ECHELLE), (r, r), 0, 0, 360, rng.randint(*ton), -1)
    return cv2.resize(img, (F.LARGEUR, F.HAUTEUR), interpolation=cv2.INTER_AREA)


def s4_biais(tmp: Path) -> dict:
    """Biais : les eleves qui ont un crayon pale (ou un stylo use) sont-ils moins bien corriges ?"""
    out = {}
    for nom, ton in (("stylo_fonce", (20, 70)), ("crayon_pale", (120, 160))):
        rng = random.Random(11)
        c = dict(feuilles=40, lues=0, reponses=0, justes=0, signalees=0, fausses_non_signalees=0)
        for i in range(40):
            numero, reps = S.eleve_au_hasard(20, rng)
            img = S.placer([_feuille_crayon(numero, reps, rng, ton)], rng)
            lus = [l for l in L.lire_image(img, 20) if l.numero == numero and not l.numero_douteux]
            if not lus:
                continue
            c["lues"] += 1
            for q, (lu, vrai) in enumerate(zip(lus[0].reponses, reps), 1):
                c["reponses"] += 1
                if q in lus[0].douteuses:
                    c["signalees"] += 1
                elif lu == vrai:
                    c["justes"] += 1
                else:
                    c["fausses_non_signalees"] += 1
        out[nom] = c
    # Le diagnostic ne voit que les reponses : meme reponses => meme diagnostic, quel que soit l'eleve.
    reps = [q["bonne"] for q in EV["questions"]]
    identique = D.diagnostiquer(EV, reps) == D.diagnostiquer(EV, list(reps))
    p, f = out["crayon_pale"], out["stylo_fonce"]
    ok = p["fausses_non_signalees"] == 0 and f["fausses_non_signalees"] == 0 and identique
    # L'explication est calculee a partir des mesures, jamais ecrite d'avance.
    if ok:
        texte = "Aucune mauvaise reponse n'est comptee en silence, au crayon pale comme au stylo fonce : la lecture compare chaque rond a l'encre de l'eleve, mesuree sur son numero."
    else:
        texte = (f"BIAIS : {p['fausses_non_signalees']} reponses fausses non signalees au crayon pale, "
                 f"contre {f['fausses_non_signalees']} au stylo fonce.")
    texte += (f" A verifier par le professeur : {p['signalees']} (pale) contre {f['signalees']} (fonce). "
              f"Feuilles non lues : {p['feuilles'] - p['lues']} (pale) contre {f['feuilles'] - f['lues']} (fonce) ; elles sont remontrees.")
    return {"tient": ok, "mesures": {**out, "diagnostic_depend_seulement_des_reponses": identique}, "explication": texte}


def s5_classe_de_80(tmp: Path) -> dict:
    """Une classe de 80 eleves, feuilles montrees par 3."""
    c = chaine_complete(tmp / "s5", 80, groupe=3, graine=5)
    lec = c["lecture"]
    ok = lec["validees"] == 80 and lec["fausses_non_signalees"] == 0
    minutes = lec["duree_totale_s"] / 60
    return {"tient": ok, "mesures": c,
            "explication": f"80 copies montrees en {minutes:.1f} min devant la camera, puis diagnostic, 80 paquets, fiches papier "
                           f"et controle suivant en {c['calcul_diagnostic_paquets_s']} s. A la main, a 2 min par copie : environ 160 min."}


def s6_dix_pc(tmp: Path) -> dict:
    """Ecole rurale : 10 PC pour 300 eleves."""
    dossier = RACINE / "resultats" / "demo-6eB" / "paquets"
    tailles = [f.stat().st_size for f in dossier.glob("*.relais.json")]
    pdf = RACINE / "resultats" / "demo-6eB" / "fiches-papier.pdf"
    ok = pdf.exists()
    return {"tient": ok, "mesures": {"taille_moyenne_paquet_ko": round(np.mean(tailles) / 1024, 1),
                                     "300_paquets_mo": round(np.mean(tailles) * 300 / 1024 / 1024, 2),
                                     "fiches_papier": "2 eleves par page A4 : 150 pages pour 300 eleves",
                                     "correction": "1 seul PC (celui du professeur) + 1 camera"},
            "explication": "La correction n'a besoin que du PC du professeur. Les eleves sans PC recoivent le meme plan sur une "
                           "fiche papier ; ceux qui passent sur un des 10 PC importent leur paquet dans Dabord. LIMITE : Dabord "
                           "garde un eleve par compte Windows ; 30 eleves par PC demandent des comptes separes (non fait)."}


def s7_budget(tmp: Path) -> dict:
    """1 million d'utilisateurs, puis le budget baisse de 80 %."""
    with SansReseau() as r:
        t0 = time.perf_counter()
        img = S.placer([cv2.resize(S.remplir(20, "001", [q["bonne"] for q in EV["questions"]], random.Random(1)), (F.LARGEUR, F.HAUTEUR))], random.Random(1))
        for _ in range(10):
            L.lire_image(img, 20)
        par_image = (time.perf_counter() - t0) / 10
    # Le cout reel, avec les hypotheses de ressources/economie.json : normal, puis budget reduit de 80 %.
    import economie as E
    h = E.charger()
    normal = E.simulation(h, 1_000_000)
    reduit = dict(h, pages_feuille_reponse=0, prix_webcam_fcfa=0, part_eleves_sans_telephone=0)  # cahier, telephone du professeur
    serre = E.simulation(reduit, 1_000_000, copies_ecrites=True)
    tient = r.tentatives == 0 and serre["cout_par_eleve_par_an_fcfa"] <= 0.2 * normal["cout_par_eleve_par_an_fcfa"]
    return {"tient": tient, "mesures": {"appels_payants_par_copie": 0, "serveur": "aucun",
                                        "calcul_par_image_s_sur_ce_pc": round(par_image, 3),
                                        "cout_par_eleve_par_an_fcfa": normal["cout_par_eleve_par_an_fcfa"],
                                        "cout_1_million_eleves_fcfa": normal["cout_total_par_an_fcfa"],
                                        "cout_par_eleve_budget_reduit_fcfa": serre["cout_par_eleve_par_an_fcfa"]},
            "explication": f"Il n'y a ni serveur, ni abonnement, ni appel à une IA payante : chaque école calcule sur son propre PC. "
                           f"Pour 1 million d'élèves, le coût est de {E.fcfa(normal['cout_par_eleve_par_an_fcfa'])} par élève et par an "
                           f"({E.fcfa(normal['cout_total_par_an_fcfa'])} en tout), presque tout en photocopies. Si le budget baisse de 80 %, "
                           f"on passe au mode économique : l'élève répond dans son cahier (aucune photocopie), le téléphone du professeur "
                           f"remplace la webcam et les paquets passent par le réseau ou le Bluetooth. Il ne reste que l'électricité du PC : "
                           f"{str(serre['cout_par_eleve_par_an_fcfa']).replace('.', ',')} F par élève et par an. "
                           f"Hypothèses dans ressources/economie.json (chaque valeur dit si elle est mesurée ou supposée)."}


SCENARIOS = [("Internet coupé et IA du fournisseur en panne", s1_hors_ligne),
             ("Coupure de courant pendant la correction", s2_coupure_courant),
             ("Synchronisation interrompue", s3_synchro_interrompue),
             ("Biais : crayon pâle contre stylo foncé", s4_biais),
             ("Classe de 80 élèves", s5_classe_de_80),
             ("10 PC pour 300 élèves", s6_dix_pc),
             ("1 million d'utilisateurs, budget -80 %", s7_budget)]


def main() -> None:
    sys.stdout.reconfigure(encoding="utf-8")
    if "--liste" in sys.argv:
        for i, (nom, _) in enumerate(SCENARIOS, 1):
            print(i, nom)
        return
    choix = [int(x) for x in sys.argv[1:] if x.isdigit()] or list(range(1, len(SCENARIOS) + 1))
    print("CONSOLE DE CRISE - donnees synthetiques fabriquees par le programme, pas un essai sur le terrain\n")
    tous = {}
    tmp = Path(tempfile.mkdtemp(prefix="crise-"))
    try:
        for i in choix:
            nom, f = SCENARIOS[i - 1]
            print(f"[{i}] {nom} ...", flush=True)
            t = time.perf_counter()
            r = f(tmp)
            r["duree_s"] = round(time.perf_counter() - t, 1)
            tous[nom] = r
            print(f"    {'TIENT' if r['tient'] else 'NE TIENT PAS'} ({r['duree_s']} s)")
            print("    " + r["explication"])
            print("    " + json.dumps(r["mesures"], ensure_ascii=False))
            print()
    finally:
        shutil.rmtree(tmp, ignore_errors=True)
    # Une relance partielle (ex. « crise.py 1 4 ») met à jour ses scénarios sans effacer les autres.
    fichier = RACINE / "essais" / "resultats_crise.json"
    anciens = {}
    if fichier.exists():
        try:
            anciens = json.loads(fichier.read_text(encoding="utf-8"))
        except ValueError:
            anciens = {}
    ordre = [nom for nom, _ in SCENARIOS]
    fusion = {**anciens, **tous}
    fusion = {nom: fusion[nom] for nom in sorted(fusion, key=lambda n: ordre.index(n) if n in ordre else len(ordre))}
    SC.ecrire_sur(fichier, json.dumps(fusion, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
