# Identité Relais — règles de design

Document de l'équipe, tenu à jour par DeepSeek pour l'application mobile.
Il répond à la contrainte éliminatoire **E3** du cahier des charges : identité
originale, logo, mode clair et sombre, interface responsive, aucun modèle
d'interface préconçu.

## 1. Le nom et l'idée

**Relais** : la course où l'on se passe un témoin. C'est exactement le trajet du
projet — l'enseignant corrige, le diagnostic comprend, l'élève repart avec son
programme, puis revient au contrôle suivant.

- Signature : **« Corriger. Comprendre. Relancer. »**
- Ton : direct, chaleureux, jamais infantilisant. Français simple, accents
  partout. L'élève de 10 à 15 ans est traité comme une personne.
- Ce qu'on évite : le bleu « logiciel scolaire » générique, les dégradés
  partout, les icônes empruntées à un kit, le jargon (« Knowledge Tracing »)
  dans l'interface.

## 2. Le logo

Le dessin, géométrique et lisible à 24 px :

| Élément | Sens | Forme |
|---|---|---|
| La piste | le parcours de l'élève, la classe | cercle ouvert de 36°, en haut à droite |
| Le témoin | le résultat qui passe d'une main à l'autre | capsule soleil posée dans l'ouverture |
| L'indigo | la confiance, le sérieux | fond du badge |
| La crème | le papier, la feuille-réponse | la piste |
| Le soleil | l'énergie, l'Afrique de l'Ouest | le témoin |

Règles :

- Fichier source vectoriel : `assets/logo-relais.svg` (le même dessin que
  `src/composants/Logo.tsx` et que `tools/logo.py`).
- Zone de respiration : au moins 1/8 de la largeur du badge tout autour.
- Taille minimale : 24 px pour la marque seule, 40 px pour le badge.
- Sur fond sombre, le badge garde ses couleurs et reçoit un liseré crème à 28 %.
- Ne jamais : déformer, changer les couleurs, ajouter une ombre portée, écrire
  « Relais » dans le badge, poser le logo sur une photo chargée.

Images fabriquées par `tools/logo.py` (Pillow, gratuit) :

| Fichier | Usage |
|---|---|
| `assets/icon.png` | icône iOS / Android (coins droits, l'OS découpe) |
| `assets/logo-relais.png` | badge arrondi pour les documents et la présentation |
| `assets/splash-icon.png` | écran de démarrage (marque transparente) |
| `assets/android-icon-*.png` | icône adaptative Android + version monochrome |
| `assets/favicon.png` | version web |

## 3. Couleurs

Deux palettes, une seule source : `src/theme.tsx`. Les écrans n'écrivent jamais
une couleur en dur (sauf le blanc du QR code, qui doit rester blanc pour être lu).

| Rôle | Clair | Sombre |
|---|---|---|
| Fond | `#F7F1E3` | `#0C1220` |
| Carte | `#FFFFFF` | `#151E33` |
| Texte | `#172033` | `#F4EFE4` |
| Texte doux | `#5A6172` | `#A9B0C0` |
| Action | `#16224A` | `#F2A93B` |
| Sur action | `#FDF8EC` | `#172033` |
| Soleil | `#F2A93B` | `#F2A93B` |
| Alerte | `#B3261E` | `#FF7A6B` |
| À surveiller | `#8A5200` | `#F2C14E` |
| Acquise | `#196A4E` | `#4CC9A0` |
| Bord | `#E6DECC` | `#27324B` |

Contrastes mesurés (WCAG 2.2, seuil 4,5 pour le texte normal) :

| Paire | Ratio |
|---|---|
| Clair — texte / fond | 14,44 |
| Clair — texte doux / fond | 5,50 |
| Clair — bouton | 14,55 |
| Clair — texte sur soleil | 8,14 |
| Clair — alerte | 5,38 |
| Clair — à surveiller | 5,62 |
| Clair — acquise | 5,49 |
| Sombre — texte / fond | 16,31 |
| Sombre — texte doux / fond | 8,60 |
| Sombre — bouton | 8,14 |
| Sombre — alerte | 6,01 |
| Sombre — à surveiller | 8,70 |
| Sombre — acquise | 6,86 |

Tout le texte passe AA. Les badges d'état sont vérifiés dans les deux modes.

## 4. Typographie

Pas de police payante, pas de téléchargement : la police du système (SF sur
iPhone, Roboto sur Android, Segoe UI sur Windows). C'est gratuit, lisible,
et cela évite un fichier de plus dans l'application.

| Rôle | Taille | Graisse |
|---|---|---|
| Marque « Relais » | 32 | 800 |
| Titre d'écran | 20 | 700 |
| Texte | 15 / interligne 21 | 400 |
| Texte doux | 14 / interligne 20 | 400 |
| Surtitre (majuscules espacées) | 11 | 700 |

Le texte suit la taille de police du téléphone (pas de `allowFontScaling`
désactivé). Les titres ne descendent jamais sous 18 px, les textes sous 14 px.

## 5. Formes, espace, mouvement

- Grille de 4 px ; les espacements courants sont 8, 12, 16, 20, 28.
- Rayons : 16 px pour les cartes, 12 px pour les boutons, 999 px pour les
  pastilles de choix.
- Ombres : presque rien. Un bord de 1 px suffit ; c'est plus net sur un
  téléphone bon marché et cela ne coûte rien à dessiner.
- Cibles tactiles : 44 × 44 px minimum (boutons 48 px de haut).
- Mouvement : un seul retour visuel, l'opacité à 0,8 quand on appuie. Pas
  d'animation décorative qui ralentit un téléphone d'entrée de gamme.

## 6. Clair, sombre, et le choix de l'utilisateur

- Par défaut : **Auto**, l'application suit le réglage du téléphone.
- L'utilisateur peut forcer **Clair** ou **Sombre** depuis l'accueil ; le choix
  est gardé dans `AsyncStorage` (clé `relais.apparence`).
- La logique est pure et testée : `src/coeur/theme.ts`, 3 tests.
- En mode sombre, l'action principale devient soleil (texte indigo) ; en mode
  clair, elle est indigo (texte crème). Les deux gardent le même sens.

## 7. Responsive

- Téléphone : une colonne, marges de 16 px.
- Tablette / écran large (≥ 720 px) : contenu centré, largeur maximale 880 px,
  marges de 28 px, et les deux espaces (enseignant / élève) passent côte à côte.
- Le texte se replie, les boutons restent à pleine largeur dans leur colonne.
- Rien n'est coupé en orientation paysage ; la mise en page se recentre.

## 8. Composants (écrits pour Relais, sans kit)

`src/ui.tsx` : `Page`, `Duo`, `Carte`, `Titre`, `Surtitre`, `Sous`, `Bouton`,
`ChoixApparence`, `useUi`. `src/composants/Logo.tsx` : le logo vectoriel.
Aucune bibliothèque d'interface ajoutée.

Accessibilité : rôles (`button`, `header`, `radio`, `checkbox`), états
(`selected`, `checked`, `disabled`), libellés explicites pour la caméra et le
numéro d'élève.

## 9. Où l'identité est appliquée

| Partie | État |
|---|---|
| Application mobile | **Fait** : logo, icônes, splash, palettes, choix manuel, responsive |
| Dabord (Windows) | À faire par l'équipe : reprendre les couleurs et le logo (zone Claude) |
| Correcteur (fenêtre OpenCV) | À faire par l'équipe : bandeau indigo, texte crème (zone Claude) |
| Dossier / présentation | À faire : utiliser `assets/logo-relais.png` et cette palette |

## 10. Vérifié / pas vérifié

Vérifié le 15/12/2026, sur l'export web de l'application ouvert dans un
navigateur de bureau (il utilise le même code que le téléphone) :

- accueil en clair et en sombre, sans erreur dans la console ;
- le choix d'apparence est gardé : après rechargement, l'application reste en
  sombre (clé `relais:apparence` dans le stockage du téléphone) ;
- liste des évaluations, écran de classe, saisie d'une copie (numéro 007 +
  réponses), détail avec le QR code et le diagnostic : tout s'affiche dans les
  deux modes, le QR garde son fond blanc ;
- mise en page large : les deux espaces passent côte à côte, le contenu reste
  centré (largeur maximale 880 px). Mesuré en abaissant le seuil de 720 px dans
  une **copie de test** de l'export, pas sur une vraie tablette ;
- contrastes calculés (section 3) ; tests du cœur 8/8, `tsc --noEmit` sans
  erreur, `expo-doctor` 20/20.

Pas encore vérifié :

- rendu sur un vrai Android et un vrai iPhone (Expo Go montre l'icône de
  l'application hôte, pas la nôtre) ;
- icônes et écran de démarrage natifs après `expo prebuild` (le dossier
  `android/` est régénéré, on ne le modifie pas à la main) ;
- lisibilité en plein soleil, taille de police du téléphone poussée à 200 %,
  rotation paysage sur un vrai appareil ;
- quand l'équipe fusionnera : reprendre les couleurs et le logo dans Dabord et
  dans le correcteur (zone de Claude).

*Dernière mise à jour : 15/12/2026.*
