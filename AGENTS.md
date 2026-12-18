# Règles communes à toutes les IA du projet

Ce fichier est lu par OpenCode (DeepSeek ou autre) et par Claude Code (via `CLAUDE.md`). Toutes les IA qui travaillent sur le projet le suivent.

Projet : **Relais**, de l'équipe **Kernel Overflow** (Nyopa Morel, Tiba Karamoko Christ), pour le NAWEIL Hackathon (IA et systèmes éducatifs africains). Soutenance le 19/12/2026.

## 0. Objectif : 100/100 (règle prioritaire)

Chaque amélioration se décide **par les points qu'elle rapporte** au barème du hackathon.

- **Avant** toute amélioration : écrire la fiche de décision du skill `strategie-100` (`.claude/skills/strategie-100/SKILL.md`). Elle donne le critère visé, les points estimés, le coût, le risque, et un **avis stratégique tranché** (faire maintenant, faire après, ou abandonner).
- **Après** : mettre à jour le score et la preuve dans `docs/STRATEGIE-100.md`, puis annoncer à l'équipe le score avant et après, et le prochain meilleur coup.
- Donner son vrai avis, même s'il contredit la demande. Proposer des idées **innovantes**, gratuites et hors connexion, démontrables en moins d'une minute.

## 1. Qui travaille où

Décision de l'équipe du 18/12/2026 : DeepSeek (version gratuite) s'arrête quand ses crédits finissent. **Claude fait maintenant la partie mobile**, et DeepSeek **reprend au même point** quand les crédits de Claude approchent 99 %. Une seule IA écrit dans `mobile/` à la fois, pour éviter le travail en double et les conflits.

| IA | Dossier de travail | Branche | Sa zone |
|---|---|---|---|
| Claude (Claude Code) | `C:\Data\MIAGE HACKTLON` | `main` | `correcteur/`, `dabord/`, `docs/RAPPORT-ESSAIS.md` et, tant que `docs/RELAIS.md` dit « Claude », `mobile/` |
| DeepSeek (OpenCode) | `C:\Data\MIAGE HACKTLON-deepseek` | `deepseek` | `mobile/` quand `docs/RELAIS.md` dit « DeepSeek » |

- **Le relais** : `docs/RELAIS.md` dit qui tient `mobile/`, ce qui est fini, ce qui reste, dans l'ordre. L'IA qui s'arrête le met à jour **avant** de s'arrêter (et dans son journal). L'IA qui reprend le lit en premier, puis fusionne `main` dans sa branche (`git merge main`) si besoin.
- Besoin de changer un fichier hors de sa zone : ne pas le faire. L'écrire dans son journal (point 3), l'autre IA ou l'équipe s'en charge.
- `AGENTS.md`, `CLAUDE.md` et `.gitignore` ne se changent qu'à la demande de l'équipe.
- Une IA ne fusionne pas vers `main` (sauf `git merge main` dans sa propre branche), ne réécrit pas l'historique (`rebase`, `reset --hard`, `push --force`) et ne pousse rien sur Internet sans l'accord de l'équipe.

## 2. Ce qui est interdit

- **Publier la clé de signature de Dabord** (dossier `cle/` de Dabord). Elle n'est pas dans ce projet et ne doit jamais y entrer. Le code de Dabord appartient à Regal : ne pas le mettre sur un dépôt public.
- Mettre des clés d'API, des mots de passe ou des fichiers `.env` dans Git.
- Mettre des données de vrais élèves dans Git (`correcteur/resultats/` est exclu, sauf la classe de démo synthétique).
- **Présenter une simulation comme un résultat réel** (règle du cahier des charges). Chaque essai dit s'il porte sur des données synthétiques ou réelles.
- Faire dépendre une fonction d'Internet ou d'une IA en ligne : tout doit marcher **sans connexion** (critère « souveraineté / hors connexion »). Une IA en ligne peut seulement être une option.

## 3. Le suivi (obligatoire)

Le règlement demande de déclarer ce qui est ajouté, et le jury peut lire l'historique.

- Chaque IA tient **son propre journal**, pour ne pas écrire dans le même fichier en même temps :
  - Claude : `docs/SUIVI.md` (journal principal et tableau de déclaration), y compris pour son travail dans `mobile/` ;
  - DeepSeek : `docs/journal-deepseek.md`.
- Pour chaque travail, noter ce qui est **ajouté**, **modifié** et **retiré**, et ce qui a été vérifié (ou pas).
- Un enregistrement Git par travail terminé, avec un message clair en français.

## 4. Qualité

- Une fonction n'est « finie » que testée. Dire ce qui n'a pas été vérifié (par exemple : pas essayé sur un vrai téléphone).
- Quand l'IA de lecture des copies n'est pas sûre, elle **signale** la réponse au professeur au lieu de deviner.
- Textes pour les élèves et les professeurs : français simple, avec les accents.
- Application mobile : suivre aussi `mobile/AGENTS.md` (règles Expo).
- Correcteur Python : `..\.venv\Scripts\python`. Dabord : C# 5 seulement (`dabord/build.ps1`), lancer les tests avec `-Tests`.

## 5. Le projet en bref

- `correcteur/` (Python, PC du professeur) : lecture des feuilles devant la caméra, diagnostic de la vraie cause d'une erreur, paquets élèves, fiches papier, contrôle suivant, console de crise.
- `dabord/` (C#, Windows) : l'application de l'élève, édition Relais. Elle reçoit les résultats et adapte le programme de la semaine, avec un coach.
- `mobile/` (Expo, Android et iPhone) : la même chaîne sur téléphone, sans Internet. Prochaine étape : lire les copies dans le téléphone (cases par question, lecture de texte sur l'appareil, puis petite IA de vision).
- `docs/` : suivi, rapport d'essais, idées.

## 6. Reprendre dans l'application mobile les ajouts I17 à I23 de l'exe

Demande de l'équipe du 18/12/2026 : le `.exe` devient une application de téléphone. Cette partie dit comment y mettre **tous** les ajouts de la session « Dabord attirant, Terminale, formules » (17/12). Les autres fonctions de l'exe (Wi-Fi, emploi du temps, thèmes, page Classe) sont dans `docs/CONSIGNE-MOBILE.md`, et l'ordre général dans `docs/RELAIS.md`.

État relevé le 18/12/2026 en lisant le code et en comparant les résultats, pas sur un vrai téléphone.

### 6.0 Avant de commencer : partir du bon mobile

- Le mobile à jour est sur la branche **`deepseek`** (`2daa16d` : trois profils, Progrès, Programme, page Classe). Le `mobile/` de `main` est l'**ancienne** version. **Ne rien coder dans l'ancienne.**
- C'est l'équipe qui décide la fusion. Un essai à blanc montre des conflits dans `mobile/`, `correcteur/lecteur_ia.py` et `docs/STRATEGIE-100.md`. Pour `mobile/`, partir de la version `deepseek` et relire `app.json`. Pour les deux autres, partir de `main` et relire ce que `deepseek` ajoute.
- Le C# ne se copie pas dans Expo : on réécrit le **calcul** en TypeScript et l'**affichage** en React Native. En cas de doute, le comportement de l'exe fait foi.
- Calcul dans `mobile/src/coeur/` : pas de React, pas de JSON importé, `m: Date` en paramètre (jamais `new Date()` dedans), pour que `npm test` puisse le lire. Affichage dans `mobile/src/composants/`, avec les couleurs de `useTheme()`.

### 6.1 La liste complète

Chemins de l'exe : `dabord/src/`. Chemins du téléphone : `mobile/src/`.

| N° | Ajout | Source dans l'exe | Où le mettre | État sur le téléphone |
|---|---|---|---|---|
| I17a | Récompense : ce que l'élève gagne | `Motivation.Recompense`, `Fenetre.Vedette` | `coeur/motivation.ts`, `app/eleve/index.tsx` | Partiel : autre texte |
| I17b | Bravo et confettis quand une tâche est finie | `Motivation.Bravo`, `Moteur.Fini`, `Feter`, `Pluie` | `composants/Fete.tsx` | Absent (écran « Bravo » simple après une séance) |
| I17c | Carte « tu as avancé » | `Motivation.Avancees`, `CarteAvancees` | `composants/CarteAvancees.tsx` | Absent |
| I17d | Phrase positive de la carte du dernier contrôle | `FenetreProgres.CarteRelais` | `app/eleve/index.tsx` | Absent |
| I18a | Flamme qui pardonne, record, 7 ronds | `Flamme`, `CarteFlamme`, `DessinFlamme` | `composants/CarteFlamme.tsx` | **Partiel et différent de l'exe** |
| I18b | Alerte de décrochage | `Decrochage`, `CarteDecrochage` | `composants/CarteDecrochage.tsx` | Absent |
| I19 | Chemin des notions | `Chemin`, `Etape`, `CarteChemin` | `composants/CarteChemin.tsx` | Absent (les prérequis sont déjà là) |
| I20 | Badges de relayeur | `Aide`, `Relayeur`, `CarteRelayeur` | `composants/CarteRelayeur.tsx` | Absent |
| I21a | Message dans la langue de l'élève | `LangueRelue`, `CarteLangue`, `correcteur/paquet.py` | `composants/CarteLangue.tsx`, `coeur/paquetPc.ts` | Partiel : jamais de langue par code QR |
| I21b | Voix enregistrée par une vraie personne | `paquet.voix`, `CarteLangue` | `composants/CarteLangue.tsx` | Absent |
| I22 | Sujet, rattrapages et classe de Terminale | `correcteur/evaluations/`, `ressources/`, `demo_classe.py` | `donnees/` | **Fait** : sujet, rattrapages et 40 copies identiques au PC |
| I23a | Formules en caractères simples | `Formules.Lineaire` | `coeur/formules.ts` | Fait pour les textes justes, écarts sur les autres |
| I23b | Formules dessinées (fraction, exposant, racine) | `Ui.Formule`, `Ui.RenduFormule` | `composants/Formule.tsx` | Absent |
| I23c | Contrôle du contenu mal écrit | `formules.verifier`, `formules.exiger` | `tests/formules.test.ts` | Absent |

**Ordre conseillé** : 6.2, I23a, I18a, I17, I19, I21a, I20, I18b, I23b et I23c, puis I21b (seulement si une vraie voix existe). Un enregistrement Git par ligne finie.

### 6.2 La base commune (à faire en premier)

1. **Créer `coeur/motivation.ts`**, réécriture de `Motivation.cs`. Il importe seulement `dabord.ts` et les types de `paquetPc.ts`. Y déplacer `travaille`, `flamme` et `recompense`, aujourd'hui dans `coeur/eleve.ts` (qui importe du JSON, donc `npm test` ne peut pas les essayer), et corriger les imports de `app/eleve/index.tsx`.
2. **Ajouter deux données de l'élève** dans `etat.tsx` (type `Etat['eleve']` **et** valeur `VIDE`) :
   - `etude: Record<string, number>` : minutes travaillées par jour, clé `aaaa-mm-jj` ;
   - `aides: { notion: string; nom: string; le: string }[]` : les aides données. Jamais le nom du camarade.
   Les anciennes sauvegardes s'ouvrent sans rien faire : `FournisseurEtat` complète avec `VIDE.eleve`.
3. **Compter les minutes** : dans `app/concentration.tsx`, `garder` ajoute aussi `minutes` à `etude[cle(new Date())]`. Compter `Math.floor(Math.min(secondes, voulu) / 60)`, comme `Moteur.GarderTemps` (minutes entières, jamais plus que la séance).
4. **Une seule fonction pour finir une tâche**, comme `Moteur.Terminer`. Deux endroits la finissent aujourd'hui : `finir` dans `LigneTache.tsx` et `garder(true)` dans `concentration.tsx`. Les deux appellent la même fonction, qui lance la fête (I17b). Décocher une tâche ne lance rien.
5. **Un seul `dernierBilan(bilans)`**, trié par `date`, puis `recuLe`, puis ordre d'arrivée. Attention : par code QR, `date` est le jour du **scan**, pas celui du contrôle.

### 6.3 I17 : récompense, fête, « tu as avancé »

**I17a, récompense.** `n` = nombre de `aFaire(taches, m)`. Le téléphone ne bloque pas les réseaux : reprendre les textes de l'exe **sans blocage**, ne jamais écrire « débloqués ».
- `n = 0` : « Tout est fait pour aujourd'hui. » ; sinon « Encore *n* tâche(s) pour finir ta journée. »
- Place : sous le titre d'« Aujourd'hui », en jaune sur fond sombre.

**I17b, fête.** Titre selon `origine` : `rattrapage` « Une marche de plus. », `revision` « Révision faite, ça reste en tête. », sinon « Bien joué ! ». Texte : « Tout est fait pour aujourd'hui. Profite. » ou « Encore *n* tâche(s) pour aujourd'hui. », plus « Ta flamme : *x* jours. » si `x ≥ 2`. Calculer **après** avoir marqué la tâche finie.
- Confettis : 70 rectangles, 5 couleurs, chute de 1,5 à 2,6 s, départ décalé de 0 à 0,5 s, retirés après 3,2 s. `Animated` de React Native suffit (`useNativeDriver: true`, seulement `transform`), dans un calque `pointerEvents="none"` posé dans `app/_layout.tsx`, pour survivre au changement d'écran.
- Pas de confettis si `AccessibilityInfo.isReduceMotionEnabled()` est vrai ; le message reste.
- Dans `concentration.tsx`, remplacer « Ta flamme continue. » par ce texte calculé.

**I17c, « tu as avancé ».** Comparer les deux derniers bilans. Rang : `non acquise` 0, `incertaine` 1, `acquise` 2. Garder les notions dont le rang change, les progrès d'abord, puis par nom.
- **Même notion = même nom ET même numéro** (le numéro peut manquer d'un côté). Le numéro seul ne suffit pas : `N3` est une fraction en 6e et « Nombre dérivé et tangente » en Terminale (erreur corrigée dans `36cac37`).
- Une notion qui recule est montrée aussi. Rien à comparer : pas de carte.
- `importer` **remplace** le bilan du même sujet et du même élève : il faut deux sujets différents pour voir la carte.
- Affichage : nom, pastille d'avant, flèche, pastille d'après (« À travailler », « Presque », « Acquis »).

**I17d, dernier contrôle.** Sur « Aujourd'hui », une carte avec la note, « Ton vrai blocage : … » (ou « Piste à vérifier : … »), et « 1 séance de rattrapage est dans ta journée : c'est par elle que tu avances. » (pluriel : « *n* séances de rattrapage sont dans ta journée : c'est par elles que tu avances. »). Bouton vers Progrès. Compter les tâches dont `cle` commence par `<evaluation>/`.

### 6.4 I18 : flamme et décrochage

**I18a, flamme. Défaut à corriger** : `flamme()` du téléphone donne une seule grâce pour toute la série, l'exe en donne une **par 7 jours**. Même élève, 19 jours travaillés avec deux jours manqués à 8 jours d'écart : 13 sur le téléphone, **19** selon la règle de l'exe. Le téléphone ignore aussi les 10 minutes de travail sans tâche finie.

Un jour compte avec **10 minutes** dans `etude` **ou** une tâche finie. Calcul essayé, 7 cas sur 7 justes :

```ts
export const travaille = (d: D, j: Date) => (d.etude[cle(j)] ?? 0) >= 10 || d.taches.some((t) => t.finie && t.finieLe === cle(j));
export function serie(d: D, fin: Date, graces: string[] = []): number {
  let n = 0;
  let derniere: Date | null = null;
  for (let k = 0; k < 400; k++) {
    const j = plusJours(minuit(fin), -k);
    if (travaille(d, j)) { n++; continue; }
    if (n > 0 && travaille(d, plusJours(j, -1)) && (!derniere || ecart(j, derniere) >= 7)) { derniere = j; graces.push(cle(j)); continue; }
    break;
  }
  return n;
}
/** Ne pas avoir encore travaillé aujourd'hui n'éteint rien. */
export const flamme = (d: D, m: Date) => serie(d, travaille(d, m) ? m : plusJours(m, -1));
```

- `record` : la plus longue `serie` qui finit l'un des 60 derniers jours. `semaine` : 7 jours, états `travail`, `grace`, `rien`, `aujourdhui`. `phrase` : les quatre textes de `Flamme.Phrase`.
- Carte : flamme dessinée avec `react-native-svg` (reprendre le tracé de `DessinFlamme`, cadre 64 × 82, pas l'émoji 🔥), nombre de jours dedans, grise à 0 ; record s'il dépasse la série ; 7 ronds (coche, cœur pour la grâce, rond vide entouré pour aujourd'hui). Elle remplace la bulle 🔥 de `app/eleve/index.tsx`.

**I18b, décrochage.** Trois signaux. Un seul n'affiche **rien**, deux affichent la carte :
1. flamme à 0 après une série d'au moins 3 jours, finie il y a 2 à 9 jours ;
2. moins de 40 % des minutes de la semaine d'avant, si celle-ci compte au moins 60 minutes (semaines finissant hier) ;
3. au moins 2 rattrapages ou révisions en retard de 2 jours ou plus.

Carte « On reprend doucement ? », avec ses raisons et « ces signaux peuvent se tromper » (écrire « ce téléphone », pas « ce PC »). Juste avant la flamme. **Rien n'est envoyé au professeur** : l'élève choisit de montrer la carte. Les seuils sont des choix de départ, pas validés avec de vrais élèves : le dire au jury.

### 6.5 I19 : le chemin des notions

- Données prêtes : `bilan.notions[].prerequis` existe, par paquet du PC ou par code QR. Ancien paquet sans prérequis : lire `EVALUATIONS[bilan.evaluation]` **dans l'écran**, et le donner en paramètre au calcul.
- Colonnes : classes présentes, dans l'ordre CP, CE1, CE2, CM1, CM2, 6e, 5e, 4e, 3e, 2de, 1re, Tle. Classe inconnue : à la fin. Les notions d'une classe s'empilent. Un prérequis absent du contrôle est ignoré.
- **« Tu es ici »** : la vraie cause si elle n'est pas acquise ; sinon la première notion non acquise dont tous les prérequis sont acquis ; sinon « Tout le chemin est allumé. Bravo ! ». Une seule marque.
- Titre accordé : « du CE2 », « au CM2 » jusqu'au CM2, puis « de la 6e », « à la Tle ». Exemple : « Ton chemin, de la 2de à la Tle ».
- Dessin : `Svg` et `Path`. Traits d'abord (courbe de Bézier, pleine si les deux notions sont acquises, sinon en pointillé), puis ronds de rayon 19, puis noms sur un fond de la couleur de la carte, pour que les traits ne les barrent pas. 104 points entre deux lignes.
- **Petit écran** : au moins 112 points par colonne, dans un `ScrollView` horizontal qui s'ouvre sur « Tu es ici ». Pas d'infobulle : toucher un rond affiche nom, classe et état. Donner un `accessibilityLabel` à chaque rond.
- Couleurs : les mêmes que les pastilles « Ce que tu maîtrises » de `progres.tsx`, dans une seule fonction. Toujours une icône ou un mot avec la couleur.
- Place : Progrès, après « tu as avancé ». Pas de carte avec moins de 2 notions.

### 6.6 I20 : les badges de relayeur

- Notions proposées : acquises au **dernier** contrôle, classes les plus avancées d'abord, 4 au plus.
- `noterAide` refuse une notion non acquise, ou déjà notée aujourd'hui. Seuils **1, 3, 6, 10** : Relayeur, Relayeur confirmé, Grand relayeur, Pilier de la classe. Sous les badges : « Encore *n* aide(s) pour devenir « … ». » (`Relayeur.Suivant`), rien quand tout est gagné.
- Avant de noter, demander avec `Alert.alert` : « Note-le seulement si c'est vrai : ton professeur pourra te demander de lui montrer. Le nom de ton camarade n'est pas gardé. » Nouveau badge : message et confettis.
- `aides` garde les numéros `N1`, `N2`…, comme l'exe. Ces numéros se répètent d'un sujet à l'autre : comparer **aussi le nom** pour compter « expliquée *x* fois » et pour la limite du jour.
- Pas de classement entre élèves. Place : Progrès, après « Ce que tu maîtrises ».

### 6.7 I21 : la langue de l'élève et la voix

**I21a, texte.** Deux trous :
1. Par **code QR**, `fabriquer` (`coeur/paquetPc.ts`) met toujours `langue_eleve: null` : l'élève qui scanne ne voit jamais le dioula. Copier `correcteur/ressources/langues/dioula.json` dans `donnees/`, réécrire `en_langue` de `correcteur/paquet.py`, et donner la langue en paramètre à `fabriquer` depuis `recevoir`. Calculer **après** le choix du professeur. Le test « même paquet que le PC » continue de passer.
2. La carte montre `langue.titre` sans `lineaire` : en Terminale, l'élève lit `$e^{u}$`.

Étiquette : « Relu par un locuteur » seulement si le statut n'est pas vide et ne contient ni « BROUILLON » ni « NON RELU » (en majuscules) ; sinon « Brouillon, pas encore relu ». **Ne jamais enlever cette étiquette** : le texte dioula est écrit par une IA et n'est pas relu. Place : dans le panneau bleu, sous le blocage. Le panneau actuel ne montre que la note : y ajouter « Ton vrai blocage : … ».

**I21b, voix.** Aucune voix n'est enregistrée aujourd'hui : ne pas annoncer cette fonction comme montrée.
- `importer` jette `audio` et `voix_par` : les ajouter à `PaquetPc` et à `Bilan`. Refuser un son de plus de 1 000 000 de caractères ou illisible, **en gardant le texte**.
- Le son (WAV en base64) ne tient pas dans un code QR : il arrive par Wi-Fi, fichier ou paquet collé.
- Le garder sous sa propre clé, pas dans `relais.dabord.v1` : tout l'état y est réécrit à chaque changement.
- Il faut `npx expo install expo-audio`, sans doute un fichier temporaire avec `expo-file-system`, puis refaire l'APK. Lire d'abord la documentation Expo 58 (`mobile/AGENTS.md`). Pas encore essayé.
- Bouton « Écouter l'explication », avec « Voix de … ». Jamais de voix de synthèse.

### 6.8 I22 : la Terminale et tout autre sujet

Le sujet, ses rattrapages et la classe Tle D sont déjà dans le téléphone. Pour **ajouter un sujet** :
1. Écrire `correcteur/evaluations/<sujet>.json` et `correcteur/ressources/<sujet>.json` sur le modèle de `analyse-tle-01.json` et `terminale-analyse.json` : 20 questions, notions avec `classe` et `prerequis`, pièges, formules entre `$`.
2. Contrôler : `..\.venv\Scripts\python formules.py evaluations\<sujet>.json ressources\<sujet>.json` (dans `correcteur/`).
3. Fabriquer une classe d'élèves **inventés** : `demo_classe.py`, commande dans `correcteur/README.md`. Elle reste marquée synthétique.
4. Copier les deux JSON dans `mobile/src/donnees/` et les déclarer dans `donnees/index.ts` (`EVALUATIONS` **et** `RESSOURCES`). Sinon le code QR de ce sujet est refusé. Toujours modifier dans `correcteur/`, puis recopier.

Le contenu de Terminale est un brouillon à faire relire par un professeur. `demo_classe.py` reste sur le PC.

### 6.9 I23 : les formules

La règle est dans `correcteur/FORMULES.md` : LaTeX entre deux `$`, nulle part ailleurs. Ne pas reprendre l'ancien découpeur de « ^ » (`659393f`) : il devinait, il a été retiré.

**I23a, `coeur/formules.ts`.** Les 19 textes justes passent. À corriger :
- Un texte mal écrit doit rester **tel quel**. Sur les 10 textes refusés du jeu d'essai, 8 sont transformés en silence (`$\frac{1}$` donne `1/()`). Réécrire le vrai lecteur de `Formules.cs` (nœuds `t`, `sup`, `sub`, `frac`, `sqrt`, et erreurs), avec `structure`, `erreur` et `lineaire`.
- Aligner les tables sur `Formules.cs` : `\circ` donne `°`, `\mathbb{C}` donne `ℂ`, le point de `\left.` ne s'affiche pas, exposants `o h m` et indices manquants.
- Passer par `lineaire` les textes encore bruts : `iaNom`, `cause.nom` et `langue.titre` dans `progres.tsx`, `t.titre` dans l'`Alert` de `LigneTache.tsx`, les `alertes` de `programme.tsx`.

**I23b, `composants/Formule.tsx`** (remplace `Ui.Formule`). Texte simple : un `Text`. Avec formule : une `View` en ligne qui revient à la ligne **entre les mots**, sans couper une formule. Exposant et indice à 70 % de la taille, fraction empilée à 80 % avec sa barre, racine avec un trait au-dessus. `accessibilityLabel={lineaire(texte)}`. Garder `lineaire` pour `Alert`, boutons, partage en texte et étiquettes.

**I23c, contrôle.** Le refus avant envoi reste dans le correcteur (`paquet.py` appelle `formules.exiger`). Sur le téléphone, un **test** lit tous les JSON de sujets et de rattrapages de `donnees/` et échoue si un texte est mal écrit. Les champs à ignorer sont dans `formules.verifier`. À l'affichage, rester tolérant : jamais de plantage.

**Reste sur le PC** : le dessin sur papier et PDF (`formules.dessiner`, fiches papier, sujet imprimé).

### 6.10 Ce qui ne se reprend pas

- `Dabord-Relais.exe`, `build.ps1`, `Captures.cs` : propres à Windows. Sur téléphone : refaire l'APK (`docs/RELAIS.md`), captures avec `npx expo start --web`.
- `Rappel.Montrer` devient un message dans l'application ; les infobulles deviennent un toucher ou un `accessibilityLabel`.
- Les phrases sur les réseaux et les jeux débloqués : le téléphone ne bloque rien.

### 6.11 Les essais à reprendre

Créer `mobile/tests/motivation.test.ts` avec les cas de `Motivations()` dans `dabord/tests/Tests.cs` (les noms des essais commencent par « flamme : », « chemin : », etc.). Au minimum :

| Ajout | Cas (jours travaillés comptés en arrière, 0 = aujourd'hui) | Attendu |
|---|---|---|
| Flamme | rien ; 1 à 5 ; 9 minutes aujourd'hui en plus ; 12 minutes | 0 ; 5 ; 5 ; 6 |
| Flamme | 0,1,3,4,5 ; 0,1,3,5,6 ; 0,1,4,5 ; 0 à 6 puis 8,9 | 5 ; 3 ; 2 ; 9 |
| Flamme | 0 à 5, 7 à 13, 15 à 20 | 19 |
| Record | 0,1, puis 10 à 16 | 7 |
| Décrochage | 7 à 16 (30 min par jour) ; 2,3,4 ; 0 à 19 | 2 raisons, carte ; pas de carte ; rien |
| Avancées | `N3` « Comparer… » puis `N3` « Nombre dérivé… » | liste vide |
| Chemin | cause `N5` non acquise ; puis acquise ; puis tout acquis | ici = `N5` ; prochaine ouverte ; aucune |
| Chemin | CE2 à 6e ; 2de à Tle | « du CE2 à la 6e » ; « de la 2de à la Tle » |
| Relayeur | notion non acquise ; deux fois le même jour ; 1, 3, 6, 10 aides | refus ; refus ; badges 1, 2, 3, 4 |
| Langue | statut « NON RELU » ; « Relu par … » ; vide ; son abîmé | brouillon ; relu ; brouillon ; texte gardé |
| Formules | `formules-corpus.json` en entier | 19 `structure` et `lineaire` justes, 10 refus, texte gardé tel quel |

Puis `npx tsc --noEmit`, `npx expo lint`, `npm test` (les 14 essais d'avant passent toujours). À l'œil, en clair et en sombre, largeur 360 : élève 6e B n° 001 (dioula, chemin du CE2 à la 6e) et Tle D n° 004 (blocage eᵘ, chemin de la 2de à la Tle).

Une ligne de 6.1 devient « Fait » quand son essai passe **et** que l'écran a été regardé. Sans essai sur un vrai téléphone, l'écrire. Mettre à jour le tableau 6.1, `docs/RELAIS.md` et le journal en même temps.

### 6.12 D'où vient chaque ajout

`1cfb8b3` I17 · `760ed16` I18 · `8d62ac5` I19 · `e9aeccd` I20 · `4edc12e` I21 · `7a07973` I22 · `36cac37` correction de « tu as avancé » · `659393f` premiers exposants (remplacés) · `17d7681` I23 · `7d42a54`, `82c104b`, `3dccff7` exe refabriqué. Voir un ajout : `git show <numéro>`. Pourquoi et points : fiches I17 à I23 de `docs/STRATEGIE-100.md`.
