# Identité visuelle « Relais »

Réponse au défi **DESIGN & BUDGET ZÉRO** (article 10). Tout est fait par l'équipe, avec des outils gratuits et libres.

![Logo Relais, mode clair](captures/identite/logo-nom-clair.png)

## L'idée

**Relais** : le savoir passe de main en main, de l'enseignant à l'élève, puis d'un élève à son camarade.

Le logo est un **R** dont la jambe est un **témoin de relais** orange qui se détache. Ce témoin est le résultat que l'enseignant remet à l'élève.

- Le logo a été dessiné pour le projet, en trois traits SVG : `design/logo.svg`.
- Aucune image toute faite, aucun modèle, aucune IA d'image.

## Les couleurs

Les couleurs viennent d'Afrique de l'Ouest :

- **indigo** : la teinture indigo (pagnes, bazin) ;
- **terre cuite** : la latérite des routes ;
- **sable** : le papier et la cour d'école.

Il y a deux palettes, claire et sombre, dans `design/couleurs.json`. Ce fichier est la seule source : l'application mobile reçoit une copie fabriquée automatiquement.

Chaque couleur de texte est contrôlée sur son fond par `design/fabriquer.mjs`, selon la règle d'accessibilité **WCAG 2.2 niveau AA** :

- au moins **4,5:1** pour le texte ;
- au moins **3:1** pour les éléments graphiques.

Si un contraste est trop faible, la fabrication **échoue**. Les mesures sont dans `design/contrastes.json`.

| Mode | Texte sur fond | Texte doux | Bouton | Pire paire mesurée |
|---|---|---|---|---|
| Clair | 14,8:1 | 5,7:1 | 10:1 | 4,9:1 (vert « acquise » sur vert clair) |
| Sombre | 16:1 | 7,3:1 | 8,7:1 | 6,1:1 (terre sur terre foncée) |

Le contraste élevé compte en classe : l'écran est souvent lu **en plein soleil**, sur des téléphones d'entrée de gamme.

Pour le daltonisme, l'état d'une notion n'est jamais donné **par la couleur seule**. Chaque pastille porte aussi un mot : acquise, fragile, non acquise.

## La police

La police est **Atkinson Hyperlegible**, du Braille Institute, sous licence libre **SIL OFL 1.1**. La licence est livrée avec : `mobile/assets/polices/OFL.txt`.

Elle a été dessinée pour les **lecteurs malvoyants**. Les lettres qu'on confond d'habitude sont faciles à distinguer : I, l et 1 ; O et 0 ; b et d.

C'est un choix d'**inclusion** : elle aide les élèves qui lisent mal et les écrans de mauvaise qualité. Elle sert aussi pour les numéros d'élève, où une confusion entre 0 et O coûterait une erreur.

On s'en sert dans l'application mobile, sur la feuille-réponse imprimée, sur les fiches papier et sur le sujet du contrôle suivant.

## Mode clair et mode sombre

- Par défaut, l'application **suit le réglage du téléphone** (`userInterfaceStyle: "automatic"`, avec `expo-system-ui` sur Android).
- Le bouton soleil ou lune, en haut à droite, force le mode clair ou le mode sombre.
- Un **appui long** sur ce bouton revient au réglage du téléphone.
- Le choix est gardé sur le téléphone.
- Le QR code reste **noir sur blanc** dans les deux modes : un QR inversé se lit mal.

| Clair | Sombre | Diagnostic (sombre) |
|---|---|---|
| ![](captures/identite/accueil-clair.jpg) | ![](captures/identite/accueil-sombre.jpg) | ![](captures/identite/notions-sombre.jpg) |

## Écrans larges

- Le contenu est centré et ne dépasse pas **720 points** de large.
- Au-delà de 700 points de large (tablette, téléphone couché), l'accueil passe sur **deux colonnes**.
- Les zones à toucher font au moins **44 à 48 points**.

![Tablette](captures/identite/tablette.jpg)

## Fabriquer les images

```powershell
cd design; npm install; node fabriquer.mjs
```

À partir de `logo.svg` et `couleurs.json`, le script fabrique :

- les icônes de l'application : icône, icône adaptative Android (premier plan, fond, version monochrome), écran de démarrage, favicon ;
- le logo noir pour la feuille-réponse ;
- les logos avec le nom ;
- `mobile/src/couleurs.ts`.

Il utilise `@resvg/resvg-js` (licence MPL 2.0), gratuit et hors connexion.

## Budget

Coût : **0 F CFA**.

- Aucun kit d'interface et aucun modèle d'écran : les composants sont dans `mobile/src/ui.tsx`.
- Aucune police payante.
- Aucun service en ligne.

## Ce qui n'est pas vérifié

- Les écrans ont été vérifiés dans la **version web** de l'application (largeurs téléphone et tablette), **pas encore sur un vrai téléphone**.
- Les icônes Android et l'écran de démarrage ne se voient qu'après une nouvelle fabrication de l'application (`npx expo prebuild`, puis build).
- Dabord, l'application de l'élève sur PC, garde son apparence d'origine. Seuls le nom et le titre sont passés à « édition Relais ».
