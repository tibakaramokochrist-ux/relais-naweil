# Défi NAWEIL : design et budget zéro — où en est le projet

Bilan fait le 15/12/2026, à l'annonce des deux nouvelles contraintes (article 10). Pour chaque point : l'état actuel, et ce qu'il faut faire.

## 1. Budget zéro

### Dans le produit (ce que l'école utilise)

| Élément | Coût | État |
|---|---|---|
| Lecture des feuilles : OpenCV, NumPy, Pillow | Gratuit, licences libres | Conforme |
| Diagnostic, paquets, contrôle suivant, console de crise | Code du projet, sans aucun service extérieur | Conforme |
| IA de lecture des copies sur téléphone : ML Kit (Android), Vision (iPhone), petit modèle de vision libre | Gratuit, sur l'appareil, sans compte | Conforme (pas encore codé) |
| Application mobile : Expo, React Native | Gratuit, licence MIT | Conforme |
| Fabrication de l'application Android (EAS, offre gratuite) | Gratuit, avec un compte Expo gratuit | Conforme |
| **Application iPhone installable** | **Compte Apple Developer payant (99 $/an)** | **Exclu.** Démonstration iPhone par Expo Go, gratuit. |
| Dabord (Windows) | Fabriqué avec le compilateur C# inclus dans Windows | Conforme |
| Polices : Segoe UI (Dabord), Arial (feuilles imprimées) | Livrées avec Windows ; à remplacer par une police libre pour l'identité du projet | À faire |
| Serveur, base de données en ligne, IA en ligne | Aucun | Conforme |

### Dans les outils de l'équipe (pour fabriquer le projet)

| Outil | Coût | État |
|---|---|---|
| **DeepSeek par son API** | **Payant à l'usage** | **Non conforme si on l'utilise.** À arrêter, ou à confirmer auprès des organisateurs. |
| Claude (abonnement claude.ai de l'équipe) | Abonnement payant | **À demander aux organisateurs** : la règle vise-t-elle le produit seulement, ou aussi les outils de développement ? |
| OpenCode | Gratuit, licence MIT | Conforme |
| Git, VS Code, Python, Node.js | Gratuits | Conformes |

## 2. Design

> **Mise à jour du 15/12/2026 :** l'identité Relais est faite (logo, icônes, palettes claire et sombre, police libre, écrans larges). Voir [IDENTITE.md](IDENTITE.md). Le tableau ci-dessous montre l'état **avant** ce travail.

| Exigence | État actuel | À faire |
|---|---|---|
| Identité visuelle originale | Aucune identité commune. L'app mobile a une palette verte simple. Dabord garde l'apparence de Regal, faite **avant** le hackathon. | Créer l'identité « Relais » : nom, couleurs, police, logo, règles d'usage. |
| Logo propre au projet | **Aucun.** Les icônes de l'app mobile sont **les images par défaut d'Expo.** | Dessiner le logo nous-mêmes (SVG), puis fabriquer toutes les icônes depuis ce fichier. |
| Mode clair et mode sombre | Dabord : les deux existent. **App mobile : clair seulement** (`userInterfaceStyle: "light"`, couleurs fixes). | Deux palettes dans l'app mobile, qui suivent le réglage du téléphone, avec un choix manuel. |
| Interface moderne, intuitive, responsive | App mobile : écrans simples, pas pensés pour tablette ou écran large. Correcteur PC : fenêtre OpenCV brute. | Mise en page qui s'adapte à la largeur. Écran du correcteur aux couleurs du projet. |
| Aucun modèle d'interface préconçu | Écrans et composants écrits pour le projet (`mobile/src/ui.tsx`), sans kit d'interface. Seules les icônes viennent du modèle Expo. | Remplacer ces icônes. |

## 3. À justifier devant le jury

- **Pourquoi aucun service payant tient debout :** tout le calcul se fait sur le PC du professeur et le téléphone. C'est aussi ce qui fait tenir le projet hors connexion et sous une baisse de budget de 80 %.
- **Pourquoi ces choix graphiques :** à écrire avec l'identité (lisibilité au soleil, petits écrans, téléphones bon marché, élèves de 10 à 15 ans, contraste suffisant).
