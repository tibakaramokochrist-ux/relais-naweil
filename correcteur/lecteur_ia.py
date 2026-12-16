"""Lecteur universel : une petite IA de vision, sur le PC du professeur, sans Internet.

Elle lit la photo de n'importe quel sujet ou de n'importe quelle copie.
Le moteur est llama.cpp (logiciel libre, licence MIT) : il tourne sur le processeur,
ou sur la puce graphique intégrée (Vulkan). Le modèle (fichier .gguf) est sur le disque.
Aucune donnée ne sort du PC : le serveur écoute seulement sur 127.0.0.1.

Usage :
    with Moteur("glm-ocr") as m:
        texte, secondes = m.lire("copie.jpg", m.consigne_transcrire)
"""
from __future__ import annotations

import base64
import io
import json
import os
import subprocess
import time
import urllib.request
from pathlib import Path

from PIL import Image

# Dossier hors du projet : les modèles (plusieurs Go) n'entrent jamais dans Git.
DOSSIER_IA = Path(os.environ.get("RELAIS_IA", "C:/Data/relais-ia"))

TRANSCRIRE = ("Recopie exactement tout le texte écrit sur cette image, ligne par ligne, "
              "sans rien corriger, sans rien ajouter, sans explication.")

MODELES = {
    # nom : (fichier du modèle, fichier de vision, consigne de transcription propre au modèle)
    "glm-ocr": ("GLM-OCR-Q8_0.gguf", "mmproj-GLM-OCR-Q8_0.gguf", "Text Recognition:"),
    "qwen3-vl-2b": ("Qwen3-VL-2B-Instruct-Q8_0.gguf", "mmproj-Qwen3-VL-2B-Instruct-Q8_0.gguf", TRANSCRIRE),
    "gemma4-e2b": ("gemma-4-E2B-it-Q4_0.gguf", "mmproj-gemma-4-E2B-it-Q8_0.gguf", TRANSCRIRE),
}


def image_en_base64(chemin: str | Path, cote_max: int) -> str:
    """Réduit l'image (le temps de calcul dépend du nombre de pixels) et l'encode en JPEG."""
    img = Image.open(chemin).convert("RGB")
    img.thumbnail((cote_max, cote_max))
    tampon = io.BytesIO()
    img.save(tampon, "JPEG", quality=90)
    return base64.b64encode(tampon.getvalue()).decode()


class Moteur:
    def __init__(self, modele: str, materiel: str = "cpu", port: int = 8091, fils: int = 4,
                 cote_max: int = 1280, contexte: int = 8192, args_serveur: tuple[str, ...] = ()):
        self.nom = modele
        fichier, vision, self.consigne_transcrire = MODELES[modele]
        self.modele = DOSSIER_IA / "modeles" / fichier
        self.vision = DOSSIER_IA / "modeles" / vision
        self.serveur = DOSSIER_IA / f"llama-{materiel}" / "llama-server.exe"
        self.materiel, self.port, self.fils, self.cote_max, self.contexte = materiel, port, fils, cote_max, contexte
        self.args_serveur = tuple(args_serveur)  # options en plus (ex. « --reasoning off »)
        self.proc: subprocess.Popen | None = None
        self.duree_chargement = 0.0
        self.incidents: list[str] = []  # pannes rattrapées (puce graphique perdue, serveur arrêté...)

    # -- démarrage et arrêt du serveur local
    def __enter__(self) -> "Moteur":
        self._demarrer()
        return self

    def _demarrer(self) -> None:
        self.serveur = DOSSIER_IA / f"llama-{self.materiel}" / "llama-server.exe"
        for f in (self.serveur, self.modele, self.vision):
            if not f.exists():
                raise FileNotFoundError(f"Manque : {f}")
        cmd = [str(self.serveur), "-m", str(self.modele), "--mmproj", str(self.vision),
               "--host", "127.0.0.1", "--port", str(self.port), "-t", str(self.fils),
               "-c", str(self.contexte), "--no-webui", "--temp", "0"]
        if self.materiel == "vulkan":
            cmd += ["-ngl", "99"]
        cmd += self.args_serveur
        t = time.perf_counter()
        self.journal = open(DOSSIER_IA / f"serveur-{self.nom}-{self.materiel}.log", "a", encoding="utf-8")
        self.proc = subprocess.Popen(cmd, stdout=self.journal, stderr=subprocess.STDOUT,
                                     creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0))
        while True:
            if self.proc.poll() is not None:
                raise RuntimeError(f"Le serveur s'est arrêté : voir {self.journal.name}")
            try:
                with urllib.request.urlopen(f"http://127.0.0.1:{self.port}/health", timeout=2) as r:
                    if r.status == 200:
                        break
            except Exception:
                pass
            if time.perf_counter() - t > 600:
                raise TimeoutError("Le modèle n'a pas démarré en 10 minutes")
            time.sleep(0.5)
        self.duree_chargement = time.perf_counter() - t

    def __exit__(self, *_) -> None:
        self._arreter()

    def _arreter(self) -> None:
        if self.proc:
            self.proc.terminate()
            try:
                self.proc.wait(20)
            except subprocess.TimeoutExpired:
                self.proc.kill()
            self.proc = None
        self.journal.close()

    # -- une lecture, qui survit aux pannes
    def lire(self, image: str | Path, consigne: str, max_mots: int = 1500) -> tuple[str, float, dict]:
        """Si le moteur tombe (pilote graphique qui lâche, serveur arrêté), on le redémarre
        et on refait l'image ; s'il retombe sur la puce graphique, on passe sur le processeur."""
        for essai in range(3):
            try:
                return self._lire(image, consigne, max_mots)
            except Exception as e:  # noqa: BLE001
                if essai == 2:
                    raise
                passer_cpu = essai == 1 and self.materiel != "cpu"
                self.incidents.append(f"{Path(image).name} : {type(e).__name__} ; "
                                      + ("passage sur le processeur" if passer_cpu else "redémarrage du moteur"))
                self._arreter()
                if passer_cpu:
                    self.materiel = "cpu"
                self._demarrer()
        raise RuntimeError("inaccessible")

    def _requete(self, corps: dict) -> tuple[str, float, dict]:
        req = urllib.request.Request(f"http://127.0.0.1:{self.port}/v1/chat/completions",
                                     data=json.dumps(corps).encode(), headers={"Content-Type": "application/json"})
        t = time.perf_counter()
        with urllib.request.urlopen(req, timeout=1800) as r:
            rep = json.loads(r.read())
        return (rep["choices"][0]["message"]["content"], time.perf_counter() - t,
                rep.get("timings", {}))

    def lire_texte(self, consigne: str, max_mots: int = 800) -> tuple[str, float, dict]:
        """Une lecture sans image (même serveur) : relire un texte déjà transcrit, par exemple."""
        corps = {"messages": [{"role": "user", "content": [
            {"type": "text", "text": consigne}]}],
            "temperature": 0, "max_tokens": max_mots}
        for essai in range(3):
            try:
                return self._requete(corps)
            except Exception as e:  # noqa: BLE001 - même reprise que pour une image
                if essai == 2:
                    raise
                passer_cpu = essai == 1 and self.materiel != "cpu"
                self.incidents.append(f"relecture du texte : {type(e).__name__} ; "
                                      + ("passage sur le processeur" if passer_cpu else "redémarrage du moteur"))
                self._arreter()
                if passer_cpu:
                    self.materiel = "cpu"
                self._demarrer()
        raise RuntimeError("inaccessible")

    def _lire(self, image: str | Path, consigne: str, max_mots: int) -> tuple[str, float, dict]:
        corps = {
            "messages": [{"role": "user", "content": [
                {"type": "image_url", "image_url": {"url": "data:image/jpeg;base64," + image_en_base64(image, self.cote_max)}},
                {"type": "text", "text": consigne}]}],
            "temperature": 0, "max_tokens": max_mots,
        }
        return self._requete(corps)
