"""Fabrique GUIDE-COMPLET-RELAIS.pdf : le guide (guide-complet.html) + la maîtrise du code + TOUT le code source.

Usage (depuis la racine du projet) :
    python docs/dossier/faire-guide-code.py
Le code du téléphone est lu dans le dossier de travail de la branche claude-mobile (MOBILE ci-dessous).
Le PDF est ensuite fabriqué par Edge (voir la fin du script).
"""
import html
import re
import subprocess
import sys
from pathlib import Path

RACINE = Path(__file__).resolve().parents[2]
MOBILE = Path(r"C:\Data\MIAGE HACKTLON-claude\mobile")
if not MOBILE.exists():
    MOBILE = RACINE / "mobile"
DOSSIER = Path(__file__).resolve().parent

# ----------------------------------------------------------------------------------------------
# Les fichiers, dans l'ordre où on les explique
# ----------------------------------------------------------------------------------------------
PY_CHAINE = ["feuille", "lecture", "scanner", "camera_copies", "lecteur_ia", "copies", "diagnostic", "formules",
             "prochain_controle", "banque", "devoirs", "paquet", "avis", "code_eleve", "economie", "demo_classe", "crise"]
PY = [RACINE / "correcteur" / (n + ".py") for n in PY_CHAINE]
PY_ESSAIS = sorted((RACINE / "correcteur" / "essais").glob("*.py"))
CS = sorted((RACINE / "dabord" / "src").glob("*.cs"))
CS_AUTRES = [RACINE / "dabord" / "tests" / "Tests.cs", RACINE / "dabord" / "tests" / "Captures.cs", RACINE / "dabord" / "build.ps1"]
TS = sorted(p for p in (MOBILE / "src").rglob("*") if p.suffix in (".ts", ".tsx") and "donnees" not in p.parts or p.name == "index.ts" and p.parent.name == "donnees")
TS_TESTS = sorted((MOBILE / "tests").glob("*.ts"))
TS_OUTILS = sorted((MOBILE / "outils").glob("*.mjs")) + [MOBILE / "app.json"]

ROLES = {
    "App.cs": "Point d'entrée de Dabord, édition Relais. Elle a son propre dossier de données, ne se lance pas avec Windows et n'installe pas de mise à jour du vrai Dabord.",
    "Apprentissage.cs": "Ce que Dabord reçoit de la correction : la classe Paquet (note, diagnostic, tâches de rattrapage), la lecture d'un fichier .relais.json, et le calcul de ce qui a changé. Sans dépendance à Windows.",
    "Barrage.cs": "L'écran qui recouvre une application interdite pendant le travail du jour. Il ne couvre que l'écran concerné et disparaît dès qu'on change d'application : l'élève n'est jamais coincé.",
    "Classe.cs": "La partie professeur, sans affichage : lit resultats.json et les paquets d'une classe (moyenne, notions, idées fausses) et lance le correcteur Python sans terminal. Testé.",
    "Cle.cs": "La clé publique de Regal. Elle sert seulement à VÉRIFIER la signature d'une mise à jour, jamais à en signer (la clé privée n'est pas dans le projet).",
    "Coeur.cs": "Le cœur de Dabord, sans dépendance à Windows : tâches, règles de blocage, calcul du programme de la semaine. C'est la base reprise en TypeScript sur le téléphone.",
    "Concentration.cs": "Le mode concentration : on se prépare, on travaille, on finit. Minuteur plein écran ou rangé dans un coin, méthode et exercice sous les yeux.",
    "Envoi.cs": "L'envoi rapide sans Internet : un serveur HTTP minimal (TcpListener, port 8642) qui sert les paquets de la classe sur le Wi-Fi, reçoit les accusés « ouvert », les retours et les photos de copies du téléphone, et tient envois.json.",
    "Fenetre.cs": "La fenêtre principale (WPF) : navigation, profils (élève, professeur, administrateur), pages Aujourd'hui, Programme, Cours, Réglages, Crise. Le plus gros fichier d'affichage.",
    "FenetreClasse.cs": "La page Classe du professeur : onglets En bref, Notions, Idées fausses, Élèves, Corriger, Devoirs et interro, Contrôle suivant, Envoyer.",
    "FenetreCopies.cs": "Corriger de vraies copies manuscrites : décrire le devoir, donner les photos (ou la caméra), vérifier la lecture de l'IA avec la photo à côté, valider.",
    "FenetreEditeur.cs": "L'éditeur du professeur : l'IA propose devoirs, interrogation et contrôle suivant, le professeur relit et modifie ; la proposition de l'IA est gardée pour pouvoir y revenir.",
    "FenetreEnvoi.cs": "L'onglet Envoyer (démarrer l'envoi rapide, scanner le code de l'élève, qui a reçu / ouvert / renvoyé) et le geste « Recevoir de mon professeur » côté élève.",
    "FenetreMotivation.cs": "L'affichage de la motivation (idées I17 à I21) : fête et confettis, flamme, carte « tu as avancé », chemin des notions, relayeur, décrochage, langue de l'élève.",
    "FenetreProgres.cs": "La page Progrès : importer un paquet, voir la note, la vraie cause, le plus important maintenant, ce qui est acquis et le plan de la semaine.",
    "Formules.cs": "Le lecteur de formules LaTeX (entre deux $) : fraction, exposant, indice, racine ; erreurs précises ; version texte simple. Même jeu d'essai que correcteur/formules.py.",
    "Guetteur.cs": "Repère l'application ou le site au premier plan (Windows). Seul le nom du site est gardé, jamais l'adresse complète.",
    "Lecteur.cs": "Retrouve les cours dans un tableau lu (emploi du temps Excel ou Word, PDF) : jours, heures, matières, groupes de TD.",
    "MiseAJour.cs": "Cherche une version signée sur la page officielle et l'installe sur demande ; un fichier sans la bonne signature est refusé. Désactivée dans l'édition Relais.",
    "Moteur.cs": "Relie tout : ce qui est à l'écran, les tâches, le minuteur, les rappels et la décision de bloquer. Contient Terminer (finir une tâche) et GarderTemps (minutes travaillées).",
    "Motivation.cs": "Le calcul de la motivation, sans affichage : récompense, flamme qui pardonne, record, décrochage, tu as avancé, chemin des notions, relayeur. On compare l'élève à lui-même, jamais aux autres.",
    "Ocr.cs": "Lit les mots d'un PDF ou d'une image avec la reconnaissance de texte de Windows : rien ne sort du PC.",
    "Palette.cs": "Une palette = trois couleurs choisies ; tout le reste en est tiré et chaque couleur est corrigée si elle devient difficile à lire (contraste).",
    "Qr.cs": "Un générateur de QR code (ISO 18004) écrit à la main, sans bibliothèque : mode octets, correction L, versions 2 à 6, masque 0. Sert au code de l'élève.",
    "Stock.cs": "Garde tout dans un seul fichier sur le PC, avec une copie de secours ; deux mois d'historique.",
    "Tableau.cs": "Lecture d'Excel et de Word sans bibliothèque (fichiers zip + XML) : cellules fusionnées, recherche des groupes de TD.",
    "Ui.cs": "L'apparence tirée de la palette (deux modes, sombre et clair) et les petits éléments d'interface réutilisés : boutons, cartes, formules dessinées.",
    "Tests.cs": "Tous les tests de Dabord (1 245 242 vérifications) : cœur, motivation, formules, envoi, classe, QR, palettes.",
    "Captures.cs": "Fabrique les captures d'écran de l'application pour la documentation (outil, pas du produit).",
    "build.ps1": "Fabrique Dabord-Relais.exe avec le compilateur C# déjà présent dans Windows (aucun logiciel à installer) ; avec -Tests fabrique et lance les tests.",
    "reglages.tsx": "Écran de réglages : il affiche simplement le composant commun Reglages.tsx pour son profil.",
    "crise-reglages.tsx": "Écran de réglages du profil administrateur (composant commun Reglages.tsx).",
    "partage.test.ts": "Teste les textes partagés (résultat et programme) : pas de nom, pas de photo, lettres du français.",
    "app.json": "La configuration Expo de l'application : nom, icône, plugins (caméra, cleartext HTTP pour le Wi-Fi local, mise à jour), runtimeVersion et adresse de mise à jour par câble USB.",
}


def lire(p):
    return p.read_text(encoding="utf-8", errors="replace").replace("\r\n", "\n")


def role(p, texte):
    if p.name in ROLES:
        return ROLES[p.name]
    t = texte.lstrip("\ufeff")
    m = re.match(r'\s*(?:from __future__[^\n]*\n)?\s*"""(.*?)"""', t, re.S)
    if m:
        para = m.group(1).strip().split("\n\n")[0]
        return " ".join(x.strip() for x in para.split("\n"))[:700]
    lignes = []
    for l in t.split("\n"):
        s = l.strip()
        if re.match(r"^(//+|/\*\*?|\*)", s) and "<" not in s[:6]:
            lignes.append(re.sub(r"^(//+|/\*+|\*+/?)\s?", "", s))
        elif s.startswith("///") or not s:
            continue
        elif lignes:
            break
    return " ".join(lignes)[:700] or "Voir le code ci-dessous."


def fonctions(p, texte):
    noms = []
    for l in texte.split("\n"):
        m = None
        if p.suffix == ".py":
            m = re.match(r"^(?:def|class) (\w+)", l)
        elif p.suffix == ".cs":
            m = re.match(r"^\s*(?:public |internal |private |protected )?(?:static |sealed |abstract |override )*(?:class |struct |enum )(\w+)", l) or \
                re.match(r"^\s*(?:public |internal )(?:static |override )*[\w<>\[\],\. ?]+\s+(\w+)\s*\(", l)
        elif p.suffix in (".ts", ".tsx", ".mjs"):
            m = re.match(r"^export (?:default )?(?:async )?(?:function|const|class|type|interface) (\w+)", l) or re.match(r"^(?:async )?function (\w+)", l)
        if m and m.group(1) not in noms and m.group(1) not in ("if", "for", "while", "switch", "new", "return"):
            noms.append(m.group(1))
    return noms[:60]


compteur = {"fichiers": 0, "lignes": 0}
index_lignes = []


def section(p, base, titre_groupe):
    texte = lire(p)
    n = texte.count("\n") + 1
    compteur["fichiers"] += 1
    compteur["lignes"] += n
    rel = str(p.relative_to(base)).replace("\\", "/")
    prefixe = {"correcteur": "correcteur/", "dabord": "dabord/", "mobile": "mobile/"}.get(base.name, "")
    nom = prefixe + rel
    idf = "f%d" % compteur["fichiers"]
    index_lignes.append((titre_groupe, nom, n))
    r = html.escape(role(p, texte))
    fns = fonctions(p, texte)
    f = ", ".join("<code>%s</code>" % html.escape(x) for x in fns) if fns else "—"
    corps = []
    for i, l in enumerate(texte.split("\n"), 1):
        corps.append('<span class="n">%d</span>%s' % (i, html.escape(l)))
    return ('<div class="fichier"><h3 id="%s">%s <span class="nl">%d lignes</span></h3><p class="role"><b>Rôle.</b> %s</p>'
            '<p class="fns"><b>Contient.</b> %s</p><pre class="code">%s</pre></div>' % (idf, html.escape(nom), n, r, f, "\n".join(corps)))


def groupe(titre, intro, fichiers, base):
    sortie = ['<h2 class="page">%s</h2><p>%s</p>' % (html.escape(titre), intro)]
    for p in fichiers:
        if p.exists():
            sortie.append(section(p, base, titre))
    return "\n".join(sortie)


# ----------------------------------------------------------------------------------------------
# La partie « maîtriser le code » (article 10 : épreuve de maîtrise technique)
# ----------------------------------------------------------------------------------------------
MAITRISE = r"""
<div class="page"></div>
<h1>Partie 2 : maîtriser le code (épreuve de l'article 10)</h1>
<div class="carte j"><b>Ce que dit le cahier des charges.</b> Lors de la soutenance, le jury peut désigner au hasard un membre de chaque équipe pour : expliquer une partie du code choisie par le jury, justifier un choix algorithmique ou architectural, identifier et corriger un dysfonctionnement simulé, modifier en direct une fonctionnalité, expliquer les conséquences techniques d'une modification imposée. <b>Sans l'aide des coéquipiers ni d'outil d'IA.</b> Chacun doit donc maîtriser tout le projet.<br>Cette partie sert de fiche de révision : la carte du code, les algorithmes expliqués, les choix et leurs raisons, où regarder en cas de panne, comment modifier, et les questions probables avec leurs réponses. La partie 3 contient <b>tout le code source</b>, fichier par fichier.</div>

<h2>1. La carte du projet</h2>
<table><tr><th>Dossier</th><th>Langage</th><th>Rôle</th><th>Taille</th></tr>
<tr><td><code>correcteur/</code></td><td>Python 3 (OpenCV, NumPy, Pillow)</td><td>Le cerveau du PC : lit les feuilles et les copies, diagnostique, fabrique paquets, devoirs, contrôle suivant, console de crise</td><td>~3 800 lignes + 1 800 d'essais</td></tr>
<tr><td><code>dabord/src/</code></td><td>C# 5, WPF, aucune dépendance</td><td>L'application Windows : écrans élève et professeur, envoi rapide Wi-Fi, motivation, formules, QR</td><td>~8 200 lignes</td></tr>
<tr><td><code>dabord/tests/</code></td><td>C#</td><td>Tests de Dabord (1 245 242 vérifications)</td><td>~1 000 lignes</td></tr>
<tr><td><code>mobile/</code></td><td>TypeScript, Expo 58, React Native</td><td>L'APK Android : même parcours élève, mêmes calculs réécrits</td><td>~5 400 lignes</td></tr>
<tr><td><code>correcteur/evaluations/</code>, <code>ressources/</code></td><td>JSON</td><td>Les sujets (questions, notions, pièges) et les rattrapages ; copiés dans <code>mobile/src/donnees/</code></td><td>données</td></tr></table>
<h3>Comment les trois parties se parlent</h3>
<ul>
<li><b>Dabord (C#) lance le correcteur (Python)</b> comme un programme séparé (<code>Classe.cs</code> démarre <code>python correcteur/…</code> sans terminal) et lit ses fichiers JSON de résultats. Aucun port réseau entre les deux : des fichiers et la sortie du programme.</li>
<li><b>Le correcteur lance l'IA de lecture</b> (<code>lecteur_ia.py</code>) : un serveur <code>llama-server</code> local, sur <code>127.0.0.1</code>, appelé en HTTP avec <code>temperature: 0</code>. Rien ne sort du PC.</li>
<li><b>Dabord ↔ téléphone</b> : <code>Envoi.cs</code> est un petit serveur HTTP sur le port <b>8642</b> (<code>GET /</code> page d'accueil avec un bouton par élève, <code>GET /paquet/N</code>, <code>POST /ouvert/N</code>, <code>POST /retour/N</code>, <code>POST /copie/N</code>). Le téléphone appelle ces adresses avec <code>fetch</code> (<code>mobile/src/coeur/wifi.ts</code>).</li>
<li><b>Mêmes calculs, trois langages</b> : le diagnostic existe en Python (<code>diagnostic.py</code>) et en TypeScript (<code>diagnostic.ts</code>) ; la motivation en C# (<code>Motivation.cs</code>) et TypeScript ; les formules en Python, C# et TypeScript. Un <b>jeu d'essai commun</b> (fichiers JSON) force les versions à donner exactement le même résultat.</li></ul>

<h2>2. Le voyage d'une copie, fichier par fichier</h2>
<table><tr><th>Étape</th><th>Fichier</th><th>Ce qui se passe</th></tr>
<tr><td>1. Montrer la copie</td><td><code>camera_copies.py</code></td><td>La webcam regarde ; dès que l'écriture est visible, assez grosse et immobile, la plus nette des images est gardée</td></tr>
<tr><td>2. Lire l'écriture</td><td><code>lecteur_ia.py</code></td><td>Envoie l'image au modèle de vision local (llama.cpp + GLM-OCR) et récupère le texte</td></tr>
<tr><td>3. Retrouver les réponses</td><td><code>copies.py</code> (<code>passages</code>, <code>finale</code>, <code>juger</code>)</td><td>Coupe le texte par repère de question, prend la réponse finale, la compare au corrigé (fractions égales, listes, mots). Doute = « à vérifier »</td></tr>
<tr><td>4. Corriger / noter</td><td><code>copies.py</code> (<code>noter</code>), <code>scanner.py</code> (<code>corriger</code>)</td><td>Note, erreurs typiques via les <i>pièges</i> du sujet</td></tr>
<tr><td>5. Diagnostiquer</td><td><code>diagnostic.py</code></td><td>Compare des hypothèses sur le graphe des notions, donne la vraie cause et sa certitude</td></tr>
<tr><td>6. Faire le paquet</td><td><code>paquet.py</code> (<code>fabriquer</code>, <code>taches</code>, <code>conseils</code>)</td><td>Rattrapages (3 au plus) et révisions à J+2 et J+6, conseils, langue de l'élève</td></tr>
<tr><td>7. Le professeur décide</td><td><code>avis.py</code>, <code>FenetreCopies.cs</code></td><td>Il peut changer ou annuler la cause ; le paquet est refait</td></tr>
<tr><td>8. Envoyer</td><td><code>Envoi.cs</code>, <code>Qr.cs</code></td><td>Serveur Wi-Fi, ou code QR contenant tout le résultat</td></tr>
<tr><td>9. Recevoir</td><td><code>Apprentissage.cs</code> / <code>paquetPc.ts</code>, <code>wifi.ts</code></td><td>L'élève importe, Dabord place le rattrapage dans sa semaine (<code>Coeur.cs</code>)</td></tr>
<tr><td>10. Relancer</td><td><code>prochain_controle.py</code>, <code>devoirs.py</code>, <code>banque.py</code></td><td>Contrôle suivant et devoirs fabriqués sur les lacunes</td></tr></table>

<h2>3. Les algorithmes, expliqués pour les défendre</h2>
<h3>3.1 Le diagnostic (diagnostic.py, diagnostic.ts)</h3>
<p><b>Idée.</b> Les notions forment un graphe de prérequis (fractions égales → addition de fractions…). Si une notion n'est pas acquise, tout ce qui en dépend est fragile. On ne regarde donc pas « quelles questions sont ratées » mais « quelle <i>lacune d'origine</i> explique le mieux l'ensemble des réponses ».</p>
<p><b>Méthode (raisonnement bayésien, une comparaison d'hypothèses).</b></p>
<ul>
<li>Hypothèses : H0 « aucune lacune », et Hk « la lacune d'origine est la notion k » (k et toutes les notions qui en dépendent, <code>_dependants</code>, sont fragiles).</li>
<li>Vraisemblance : si la notion de la question est solide, l'élève répond juste avec probabilité <b>0,90</b> (10 % d'étourderie) ; si elle est fragile, <b>0,25</b> (il devine parmi 4 choix). On additionne des <b>logarithmes</b> (<code>_log_vraisemblance</code>) pour éviter les nombres minuscules. Une question laissée vide compte <b>0,6</b> d'une erreur.</li>
<li>A priori : <b>0,30</b> pour « aucune lacune », le reste réparti entre les notions.</li>
<li>Normalisation : on soustrait le maximum des log avant d'exponentier (<code>exp(v - m)</code>), puis on divise par la somme : c'est la probabilité de chaque hypothèse.</li>
<li><b>Cause</b> = hypothèse la plus probable ; sa probabilité est la <b>certitude</b> ; elle est « certaine » si ≥ <b>0,5</b>. On donne aussi « combien de fois plus probable que sans lacune ».</li>
<li><b>Maîtrise d'une notion</b> = probabilité qu'elle ne soit fragile sous aucune hypothèse : ≥ 0,7 « acquise », ≤ 0,3 « non acquise », sinon « incertaine ».</li>
<li><b>Anti-coup de chance</b> : une question réussie sur une notion « non acquise » est signalée.</li>
<li><b>Erreurs de raisonnement</b> : chaque mauvaise réponse proposée correspond à un <i>piège</i> nommé dans le sujet.</li></ul>
<p><b>Limite à dire au jury.</b> On suppose <b>une seule lacune d'origine</b>. Deux lacunes indépendantes se voient comme la plus importante des deux ; le professeur voit aussi la liste des notions fragiles. Les probabilités 0,90 / 0,25 / 0,30 sont des choix de modèle, pas des valeurs mesurées sur de vrais élèves.</p>
<p><b>Ce que prouve l'essai 3.</b> Sur des élèves virtuels dont on connaît la lacune, la cause est retrouvée dans 0,74 des cas avec le graphe contre 0,42 sans lui (données synthétiques).</p>

<h3>3.2 Lire une feuille à cocher (feuille.py, lecture.py, scanner.py)</h3>
<ul>
<li><b>Quatre repères ArUco</b> aux coins de la feuille (identifiants 0 à 3). OpenCV les détecte même penchés ; si les 4 ne sont pas trouvés, on réessaie sur l'image agrandie ×1,6 et rendue plus nette (<code>_detecter</code>). Plusieurs feuilles dans une image sont séparées par <code>_grouper</code>.</li>
<li><b>Redressement</b> : transformation de perspective (homographie) des 4 repères vers leurs positions théoriques : la feuille redevient un rectangle droit.</li>
<li><b>Mesure</b> : pour chaque rond, noirceur moyenne du centre (<code>_noirceur</code>, rayon × 0,62) par rapport au fond de la feuille : 0 = blanc, 1 = noir.</li>
<li><b>Décision sans deviner</b> (<code>_choisir</code>) : rond « plein » si noirceur ≥ <b>0,45</b>, « vide » si ≤ <b>0,22</b>. Un seul plein et aucun intermédiaire → réponse sûre. Aucun rond → vide. Deux pleins ou un rond à moitié → réponse proposée <b>mais signalée douteuse</b>.</li>
<li><b>Caméra en direct</b> (<code>scanner.py</code>) : une feuille est validée quand <b>2 lectures concordent</b>, en 3 secondes au plus ; le programme ne traite que les images qu'il a le temps de traiter.</li>
<li><b>Numéro d'élève</b> : 3 chiffres noircis ; illisible → contour rouge, la feuille n'est pas validée.</li></ul>

<h3>3.3 Corriger une copie manuscrite (copies.py)</h3>
<ul>
<li>Le professeur donne <b>son</b> devoir : repères de questions (1, 2a…), bonne réponse, notion, points. Il ne change pas sa copie.</li>
<li><code>passages</code> découpe le texte lu en tronçons par repère ; <code>finale</code> choisit la réponse finale de l'élève : pour un nombre, le dernier nombre après le dernier « = » ; pour une liste, les nombres de la dernière ligne qui en contient ; elle note la raison d'un doute (rature, mot illisible, plusieurs résultats).</li>
<li><code>juger</code> compare à la bonne réponse. <b>Nombre</b> : on compare des fractions exactes (<code>Fraction</code>), donc 6/9 = 2/3, sauf si le devoir impose « forme exacte ». <b>Liste</b> : on compare les éléments dans l'ordre. <b>Mot ou expression</b> : jamais déclaré faux tout seul (« certain = False »), renvoyé au professeur. Une erreur reconnue dans les <i>pièges</i> du sujet donne l'erreur typique.</li>
<li><b>Principe : ne jamais présenter un doute comme une certitude.</b> Le retour est un triplet (réponse, juste ?, certain ?).</li></ul>

<h3>3.4 Rattrapage et révisions espacées (paquet.py)</h3>
<p><code>taches</code> : on prend les notions à travailler, la <b>cause d'abord</b>, au plus <b>3 rattrapages</b>, le premier le lendemain, puis tous les 2 jours (<code>1 + 2·i</code>). Pour chaque rattrapage, deux <b>révisions à J+2 et J+6</b> après la séance (courbe de l'oubli : revoir juste avant d'oublier).</p>

<h3>3.5 Fabriquer des questions justes (prochain_controle.py, banque.py)</h3>
<p>Les questions ne sont <b>pas écrites par une IA générative</b> : des générateurs mathématiques inventent des nombres et <b>calculent</b> la bonne réponse (juste par construction). Chaque mauvaise réponse correspond à une erreur de raisonnement connue (« additionne les dénominateurs »). Essai 4 : 0 faute sur 20 000 questions, recalculées par une méthode indépendante. Pour un autre sujet sans générateur, <code>banque.py</code> reprend les questions du sujet lui-même.</p>

<h3>3.6 La lecture par IA locale (lecteur_ia.py)</h3>
<p>llama.cpp (licence MIT) lancé en serveur sur <code>127.0.0.1</code> avec le modèle GLM-OCR (fichiers .gguf sur le disque). Appel HTTP avec <code>temperature: 0</code> (résultat reproductible) et un long délai (1 800 s, la lecture est lente : ~38 s par copie). Si le serveur n'est pas prêt, on attend son <code>/health</code>. Aucune donnée ne sort du PC.</p>

<h3>3.7 Le code QR sans bibliothèque (Qr.cs)</h3>
<p>Norme ISO 18004 : mode octets, correction d'erreur L, versions 2 à 6 (jusqu'à 134 octets), masque 0. On écrit les données, le Reed-Solomon, les motifs de repérage, puis on choisit le masque. Limite : ~134 octets, donc le code de l'élève ne contient que ce qui est vital ; le téléphone <b>refait le diagnostic lui-même</b> à partir de la note et des réponses (<code>paquet.ts</code>, <code>paquetPc.ts</code>).</p>

<h3>3.8 L'envoi rapide Wi-Fi (Envoi.cs, wifi.ts)</h3>
<ul>
<li><code>TcpListener</code> sur toutes les interfaces, port <b>8642</b> ; une requête = lire l'en-tête, répondre, fermer. Pas de bibliothèque web.</li>
<li><b>Sécurité</b> : <code>NomSur</code> n'accepte qu'un numéro d'élève de 20 caractères au plus, fait de lettres, chiffres et tirets (donc ni <code>..</code> ni <code>/</code> : impossible de sortir du dossier) ; <code>LireCorps</code> refuse un corps absent, nul ou plus grand que 15 Mo ; les images doivent être JPEG ou PNG. Le téléphone n'accepte que des adresses privées (10.x, 172.16-31.x, 192.168.x).</li>
<li><b>Non chiffré</b> : choix assumé (réseau local, pas de certificat à gérer pour un professeur). À dire au jury comme limite.</li>
<li><code>envois.json</code> : l'état de chaque élève (<code>recu</code>, <code>ouvert</code>, <code>retour</code>, <code>copie</code>).</li></ul>

<h3>3.9 La motivation (Motivation.cs, motivation.ts)</h3>
<ul>
<li><b>Jour travaillé</b> : au moins <b>10 minutes</b> d'étude ou une tâche finie ce jour-là.</li>
<li><b>Flamme qui pardonne</b> : <code>serie</code> remonte les jours ; un jour manqué est pardonné s'il est entouré de jours travaillés, <b>une grâce par période de 7 jours</b> (écart ≥ 7 entre deux grâces). Ne pas avoir encore travaillé aujourd'hui n'éteint pas la flamme (on part d'hier). Exemple vérifié : 19 jours travaillés avec deux trous à 8 jours d'écart → série 19.</li>
<li><b>Décrochage</b> : trois signaux (flamme à 0 après une série ≥ 3 finie il y a 2 à 9 jours ; moins de 40 % des minutes de la semaine d'avant si elle comptait ≥ 60 min ; ≥ 2 rattrapages en retard de 2 jours). <b>Il en faut deux</b> pour afficher la carte. Rien n'est envoyé au professeur.</li>
<li><b>Tu as avancé</b> : compare les deux derniers bilans ; une notion est la même si le <b>nom ET le numéro</b> sont identiques (N3 = fraction en 6e, « nombre dérivé » en Terminale). Un recul est montré aussi.</li>
<li><b>Relayeur</b> : seuils <b>1, 3, 6, 10</b> aides (Relayeur, confirmé, Grand relayeur, Pilier de la classe) ; une aide ne compte que sur une notion acquise, une fois par jour et par notion.</li></ul>

<h3>3.10 Les formules (formules.py, Formules.cs, formules.ts)</h3>
<p>Sous-ensemble de LaTeX entre deux <code>$</code> : <code>\frac</code>, exposants, indices, <code>\sqrt</code>, symboles. Un <b>lecteur</b> (analyseur) construit des nœuds (texte, exposant, indice, fraction, racine). Deux sorties : <b>dessin</b> (vraie fraction empilée) et <b>texte simple</b> (<code>e^{3x}</code> → e³ˣ, <code>\frac{3}{4}</code> → 3/4). Un texte mal écrit est <b>refusé à la fabrication</b> (<code>exiger</code>) et reste tel quel à l'affichage (jamais de plantage). Les trois langages passent le même jeu d'essai <code>formules-corpus.json</code> (19 justes, 10 refusés).</p>

<h3>3.11 Les palettes et les contrastes (Palette.cs, palettes.ts)</h3>
<p>Trois couleurs choisies (principale, vive, douce) ; tout le reste (fonds, textes, cadres) en est tiré. Chaque couleur est corrigée si le <b>contraste</b> avec son fond tombe sous <b>4,5</b> (norme d'accessibilité WCAG AA). Le test <code>themes.test.ts</code> vérifie toutes les palettes, en clair et en sombre.</p>

<h2>4. Les choix d'architecture et leurs raisons</h2>
<table><tr><th>Choix</th><th>Pourquoi</th><th>Contre-partie à reconnaître</th></tr>
<tr><td>Tout hors connexion</td><td>Critère souveraineté ; l'Internet est rare et cher en classe</td><td>L'IA de lecture est limitée à ce qui tient sur un PC (lente : ~38 s par copie)</td></tr>
<tr><td>C# 5 avec le compilateur de Windows, sans dépendance</td><td>Aucun logiciel à installer sur un PC d'école ; un seul .exe</td><td>Langage ancien (pas de <code>?.</code>, pas d'interpolation) ; QR, Excel, Word, serveur HTTP écrits à la main</td></tr>
<tr><td>Python + OpenCV pour la lecture</td><td>Bibliothèque libre et mûre ; repères ArUco robustes</td><td>Python doit être installé (une fois, avec Internet)</td></tr>
<tr><td>Diagnostic par comparaison d'hypothèses (bayésien)</td><td>Donne une cause <i>et sa certitude</i> ; explicable ; pas besoin de données d'entraînement</td><td>Modèle à une seule lacune ; paramètres choisis, non mesurés sur le terrain</td></tr>
<tr><td>Générateurs mathématiques plutôt qu'IA générative pour les questions</td><td>Réponse juste par construction ; les pièges sont des erreurs connues</td><td>Un générateur à écrire par notion (la banque du sujet sert de repli)</td></tr>
<tr><td>Expo / React Native pour le téléphone</td><td>Une base de code pour Android et iPhone ; APK sans Android Studio</td><td>Fabriquer l'APK est long (~18 min) et demande 8 Go de mémoire</td></tr>
<tr><td>Calculs réécrits dans chaque langage + jeux d'essai communs</td><td>Pas de serveur ; le téléphone marche seul</td><td>Trois versions à garder alignées (les essais communs le vérifient)</td></tr>
<tr><td>Le code QR contient tout le résultat</td><td>Marche sans réseau du tout</td><td>~134 octets : il faut refaire le diagnostic sur place</td></tr>
<tr><td>Paquets en JSON de quelques ko</td><td>Voyagent par fichier, QR, Bluetooth, Wi-Fi, texte</td><td>Non signés ni chiffrés</td></tr>
<tr><td>Le professeur a le dernier mot</td><td>L'IA peut se tromper ; décision pédagogique humaine</td><td>Demande du temps de vérification</td></tr>
<tr><td>Doute signalé, jamais deviné</td><td>Confiance et équité</td><td>Plus de réponses « à vérifier » quand l'écriture est difficile</td></tr></table>

<h2>5. Dysfonctionnements : où regarder (si le jury en simule un)</h2>
<table><tr><th>Symptôme</th><th>Où chercher d'abord</th></tr>
<tr><td>Une feuille n'est pas reconnue</td><td><code>lecture.py</code> : <code>_detecter</code> (4 repères trouvés ?), <code>_parametres</code> (taille des repères), <code>PLEIN</code>/<code>VIDE</code></td></tr>
<tr><td>Une réponse cochée est lue de travers</td><td><code>lecture.py</code> : <code>_noirceur</code>, <code>_choisir</code> (seuils 0,45 et 0,22) ; <code>feuille.py</code> : positions des ronds</td></tr>
<tr><td>Une fraction juste est comptée fausse</td><td><code>copies.py</code> : <code>valeur</code>, <code>juger</code> (option « exacte » du devoir)</td></tr>
<tr><td>La cause trouvée est absurde</td><td><code>diagnostic.py</code> : graphe <code>prerequis</code> du sujet, constantes <code>JUSTE_SI_SOLIDE</code>, <code>P_SANS_LACUNE</code>, <code>SEUIL_CAUSE</code></td></tr>
<tr><td>Les rattrapages tombent le mauvais jour</td><td><code>paquet.py</code> : <code>taches</code> (<code>1 + 2 * i</code>, révisions (2, 6))</td></tr>
<tr><td>Le téléphone « ne répond pas »</td><td><code>wifi.ts</code> (adresse, port, délai) ; <code>Envoi.cs</code> (serveur démarré ? pare-feu Windows) ; même Wi-Fi ?</td></tr>
<tr><td>Un élève n'apparaît pas « ouvert »</td><td><code>Envoi.cs</code> : route <code>POST /ouvert/N</code>, <code>Paquet(n)</code> ; <code>envois.json</code></td></tr>
<tr><td>La flamme retombe à 0</td><td><code>Motivation.cs</code> / <code>motivation.ts</code> : <code>travaille</code> (10 minutes), <code>serie</code> (grâce), <code>flamme</code> (départ d'hier)</td></tr>
<tr><td>Une formule s'affiche en brut</td><td><code>Formules.cs</code> / <code>formules.ts</code> : <code>lire</code> (erreur de syntaxe ?), <code>Formule.tsx</code> ; texte hors <code>$…$</code></td></tr>
<tr><td>Un texte de langue africaine s'affiche mal</td><td><code>paquet.py</code> : <code>en_langue</code>, <code>charger_langue</code> ; <code>donnees/langue-*.json</code> ; <code>paquetPc.ts</code> : <code>langueRelue</code></td></tr>
<tr><td>Une couleur est illisible</td><td><code>Palette.cs</code> / <code>palettes.ts</code> : correction de contraste ; <code>themes.test.ts</code></td></tr>
<tr><td>Le .exe ne se fabrique pas</td><td><code>dabord/build.ps1</code> ; compilateur <code>csc</code> de .NET Framework 4 ; C# 5 seulement</td></tr>
<tr><td>Les tests échouent</td><td>Dabord : <code>build.ps1 -Tests</code> ; mobile : <code>npm test</code> (<code>node --test</code>) ; Python : <code>correcteur/essais/</code></td></tr></table>

<h2>6. Modifier en direct : recettes rapides</h2>
<table><tr><th>Demande probable</th><th>Où et comment</th></tr>
<tr><td>Changer le seuil d'un rond noirci</td><td><code>lecture.py</code> : <code>PLEIN</code>, <code>VIDE</code> (puis relancer <code>essais/essai_images.py</code>)</td></tr>
<tr><td>Rendre le diagnostic plus ou moins prudent</td><td><code>diagnostic.py</code> : <code>SEUIL_CAUSE</code>, <code>JUSTE_SI_FRAGILE</code>, <code>P_SANS_LACUNE</code>. Même valeur dans <code>diagnostic.ts</code> (sinon le test commun échoue)</td></tr>
<tr><td>Changer le nombre de rattrapages ou les jours de révision</td><td><code>paquet.py</code> : <code>max_rattrapages</code>, <code>(2, 6)</code></td></tr>
<tr><td>Passer le temps minimal d'un jour de travail à 15 minutes</td><td><code>motivation.ts</code> : <code>MINUTES_MINI</code> ; C# : constante équivalente dans <code>Motivation.cs</code> ; adapter <code>tests/motivation.test.ts</code></td></tr>
<tr><td>Changer les seuils de badges</td><td><code>motivation.ts</code> : <code>SEUILS</code> et <code>TITRES</code> (et <code>Motivation.cs</code>)</td></tr>
<tr><td>Ajouter un sujet / une matière</td><td>Écrire <code>correcteur/evaluations/&lt;sujet&gt;.json</code> et <code>correcteur/ressources/&lt;sujet&gt;.json</code> (20 questions, notions avec <code>classe</code> et <code>prerequis</code>, pièges), contrôler avec <code>python formules.py</code>, recopier dans <code>mobile/src/donnees/</code> et déclarer dans <code>index.ts</code></td></tr>
<tr><td>Ajouter une langue</td><td>Fichier <code>correcteur/ressources/langues/&lt;code&gt;.json</code> (statut « BROUILLON, NON RELU » tant que non relue), copier en <code>langue-&lt;code&gt;.json</code>, déclarer dans <code>LANGUES</code> (<code>donnees/index.ts</code>)</td></tr>
<tr><td>Changer le port d'envoi</td><td><code>Envoi.cs</code> : <code>Port</code> ; <code>wifi.ts</code> : constante du port ; le texte des codes QR</td></tr>
<tr><td>Ajouter un onglet à la page Classe</td><td><code>FenetreClasse.cs</code> (liste des onglets et sa fonction d'affichage) ; mobile : <code>app/classe/index.tsx</code></td></tr>
<tr><td>Ajouter un écran au téléphone</td><td>Créer un fichier dans <code>mobile/src/app/eleve/</code> (expo-router en fait une route) puis un bouton qui appelle <code>router.push</code></td></tr>
<tr><td>Ajouter une palette</td><td><code>Palette.cs</code> et <code>theme/palettes.ts</code> : trois couleurs ; le test des contrastes dira si elle est lisible</td></tr></table>
<div class="carte"><b>Conséquences à savoir expliquer.</b> Baisser <code>VIDE</code> ou monter <code>PLEIN</code> → plus de réponses « douteuses » (plus prudent, plus de travail de vérification). Monter <code>JUSTE_SI_FRAGILE</code> → une bonne réponse prouve moins la maîtrise, le diagnostic devient plus tolérant. Passer le seuil de décrochage à un signal → beaucoup plus de fausses alertes. Changer un identifiant de notion dans un sujet → casser « tu as avancé » (nom et numéro comparés) et les prérequis. Un texte sans <code>$…$</code> n'est jamais interprété comme formule.</div>

<h2>7. Questions probables du jury, et réponses</h2>
<table><tr><th>Question</th><th>Réponse courte</th></tr>
<tr><td>Pourquoi pas une grosse IA en ligne ?</td><td>Hors connexion obligatoire (souveraineté) et budget zéro. Une IA en ligne n'est qu'une option, jamais requise.</td></tr>
<tr><td>Comment savez-vous que le diagnostic est juste ?</td><td>Sur des élèves virtuels à lacune connue : 0,74 contre 0,42 sans graphe. C'est un essai synthétique ; un essai de terrain est prévu. Le professeur peut toujours changer la cause.</td></tr>
<tr><td>Que se passe-t-il quand l'IA lit mal ?</td><td>Le doute est signalé (« certain = faux », « à vérifier »). Essais de biais : 0 erreur non signalée sur 1 280 réponses.</td></tr>
<tr><td>Pourquoi des probabilités 0,90 et 0,25 ?</td><td>0,90 laisse 10 % d'étourderie ; 0,25 = deviner parmi 4 choix (A à D). Ce sont des hypothèses de modèle, modifiables.</td></tr>
<tr><td>Pourquoi un graphe de notions ?</td><td>Une erreur visible vient souvent d'une notion plus ancienne ; le graphe permet de la remonter.</td></tr>
<tr><td>Pourquoi ne pas utiliser une bibliothèque QR ?</td><td>Aucune dépendance, un seul .exe ; ISO 18004 est assez simple pour un code court.</td></tr>
<tr><td>Le Wi-Fi n'est pas chiffré, est-ce acceptable ?</td><td>Pour un réseau d'école ou un partage de connexion, avec numéro d'élève validé et taille limitée ; limite reconnue. Les paquets ne contiennent pas de donnée sensible au-delà de la note et du blocage.</td></tr>
<tr><td>Qu'est-ce qui garantit que PC et téléphone calculent la même chose ?</td><td>Des jeux d'essai communs (diagnostic, formules, paquets de la classe de démonstration) que les deux versions doivent passer.</td></tr>
<tr><td>Données personnelles ?</td><td>Tout reste sur l'appareil ; le retour envoyé ne contient ni nom ni photo ; la décision de montrer la carte de décrochage est celle de l'élève ; aucun vrai élève dans Git.</td></tr>
<tr><td>Qu'est-ce qui n'est pas fait ?</td><td>Essai de terrain ; langues relues par un locuteur ; voix enregistrée ; lecture manuscrite dans le téléphone ; essai de l'APK et du Wi-Fi sur un vrai téléphone.</td></tr>
<tr><td>Comment passer à 1 000 élèves ?</td><td>Pas de serveur : le coût ne grandit que avec le papier. <code>economie.py</code> chiffre 1 000, 100 000 et 1 000 000 d'élèves (estimation).</td></tr></table>

<h2>8. Fabriquer, lancer, tester</h2>
<table><tr><th>Quoi</th><th>Commande</th></tr>
<tr><td>Fabriquer le .exe</td><td><code>powershell -ExecutionPolicy Bypass -File dabord\build.ps1 -Sortie ..\Dabord-Relais.exe</code></td></tr>
<tr><td>Tests de Dabord</td><td><code>dabord\build.ps1 -Tests essais.exe -SansApp</code>, puis lancer <code>essais.exe</code></td></tr>
<tr><td>Tests du téléphone</td><td><code>cd mobile</code> puis <code>npm test</code>, <code>npx tsc --noEmit</code>, <code>npx expo lint</code></td></tr>
<tr><td>Essais du correcteur</td><td><code>cd correcteur</code> puis <code>..\.venv\Scripts\python essais\essai_diagnostic.py</code> (et les autres essais)</td></tr>
<tr><td>Console de crise</td><td><code>..\.venv\Scripts\python crise.py</code></td></tr>
<tr><td>Mise à jour du téléphone par câble</td><td><code>node outils/mise-a-jour-usb.mjs</code> (USB débogage allumé)</td></tr></table>
<p class="note">Les données (sujets, rattrapages, classes de démonstration) sont des fichiers JSON, listés dans <code>mobile/src/donnees/</code> et <code>correcteur/evaluations|ressources|resultats</code>. Ils ne sont pas imprimés ici : ce sont des données, pas du code. Les élèves de démonstration sont <b>inventés</b>.</p>
"""

# ----------------------------------------------------------------------------------------------
parties = []
parties.append(groupe("Partie 3 : tout le code source. A. Le correcteur (Python)",
    "Dans l'ordre de la chaîne : feuille, lecture, scanner, caméra, IA de lecture, copies, diagnostic, formules, contrôle suivant, banque, devoirs, paquet, avis, code élève, économie, classe de démonstration, console de crise. Chaque fichier : son rôle, ses fonctions principales, puis le code complet avec numéros de ligne.",
    PY, RACINE / "correcteur"))
parties.append(groupe("B. Les essais du correcteur (Python)",
    "Les essais qui produisent les chiffres du rapport. Tous travaillent sur des données <b>synthétiques</b>.", PY_ESSAIS, RACINE / "correcteur"))
parties.append(groupe("C. Dabord, édition Relais (C#)",
    "L'application Windows. C# 5, sans dépendance : tout (QR, lecture d'Excel et de Word, serveur HTTP) est écrit à la main.", CS, RACINE / "dabord"))
parties.append(groupe("D. Les tests et la fabrication de Dabord",
    "Les 1 245 242 vérifications de Dabord, l'outil de captures et le script de fabrication.", CS_AUTRES, RACINE / "dabord"))
parties.append(groupe("E. L'application Android (TypeScript, Expo)",
    "Le cœur de calcul (<code>coeur/</code>), les composants, les écrans (<code>app/</code>), l'apparence (<code>ui.tsx</code>, <code>theme/</code>) et l'état. Les fichiers <code>donnees/*.json</code> (sujets, rattrapages, classes de démonstration, langues) ne sont pas imprimés : ce sont des données.",
    TS, MOBILE.parent))
parties.append(groupe("F. Les tests et les outils de l'application Android",
    "Les 55 essais du téléphone, l'outil de mise à jour par câble USB et la configuration Expo.", TS_TESTS + TS_OUTILS, MOBILE.parent))

# L'index des fichiers
idx = ['<div class="page"></div><h2>Index de tous les fichiers du code source</h2><table class="long"><tr><th>Partie</th><th>Fichier</th><th class="n">Lignes</th></tr>']
for g, n, l in index_lignes:
    idx.append('<tr><td>%s</td><td><code>%s</code></td><td class="n">%d</td></tr>' % (html.escape(g.split(". ")[-1][:40]), html.escape(n), l))
idx.append('<tr class="gagne"><td colspan="2">Total : %d fichiers</td><td class="n">%d</td></tr></table>' % (compteur["fichiers"], compteur["lignes"]))

CSS = """
.fichier { margin-top: 10pt; } .fichier h3 { font-size: 12pt; color: #2E3A8C; border-bottom: 1px solid #d7daea; padding-bottom: 2pt; margin: 14pt 0 3pt; break-after: avoid; font-family: Consolas, monospace; }
.nl { font-size: 8.5pt; color: #5B5E6E; font-weight: normal; font-family: "Segoe UI", sans-serif; }
.role, .fns { font-size: 9.2pt; margin: 2pt 0; } .fns code { font-size: 8pt; }
pre.code { font-family: Consolas, monospace; font-size: 6.2pt; line-height: 1.28; background: #F6F7FB; border: 1px solid #dfe2f0; border-left: 3px solid #2E3A8C; padding: 3pt 4pt; margin: 3pt 0 0; white-space: pre-wrap; word-break: break-all; overflow-wrap: anywhere; }
pre.code .n { display: inline-block; width: 22pt; margin-right: 4pt; color: #9aa0bb; text-align: right; user-select: none; }
h2.page { break-before: page; margin-top: 0; }
table.long { break-inside: auto; }
tr.gagne td { background: #E4E7F7; font-weight: bold; }
td.n, th.n { text-align: right; }
"""

base = (DOSSIER / "guide-complet.html").read_text(encoding="utf-8")
base = base.replace("</style>", CSS + "</style>", 1)
base = base.replace('<p class="note">Documents liés', '<p class="note">La suite du document : maîtriser le code (partie 2) et tout le code source (partie 3). Documents liés', 1)
assemble = base.replace("</body></html>", MAITRISE + "\n" + "\n".join(idx) + "\n" + "\n".join(parties) + "\n</body></html>")
sortie = DOSSIER / "guide-complet-code.html"
sortie.write_text(assemble, encoding="utf-8")
print("HTML :", sortie, len(assemble) // 1024, "Ko ;", compteur["fichiers"], "fichiers,", compteur["lignes"], "lignes")

EDGE = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
pdf = RACINE / "docs" / "GUIDE-COMPLET-RELAIS.pdf"
if "--sans-pdf" not in sys.argv:
    subprocess.run([EDGE, "--headless=new", "--disable-gpu", "--no-pdf-header-footer", "--print-to-pdf=" + str(pdf), sortie.as_uri()],
                   check=True, timeout=1500)
    print("PDF :", pdf, pdf.stat().st_size // 1024, "Ko")
