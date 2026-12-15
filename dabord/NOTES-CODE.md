# Dabord, notes sur le code (privé)

Le code source est la propriété de Regal. Ne pas le publier : seul le dossier `public` est destiné aux utilisateurs.

## Un seul dépôt pour Dabord et Relais (depuis le 15/12/2026)

Le dépôt privé `relais-naweil` est désormais **la seule source officielle** de Dabord :

| Où | Quoi |
|---|---|
| `dabord/src`, `dabord/tests` | Le code de Dabord, édition Relais (la plus récente). |
| `dabord/public` | La vitrine publique (README, licence, captures), avec l'historique du dépôt public `dabord` importé. |
| `dabord/signer.ps1` | La signature des versions. La clé privée reste hors de Git, dans `dabord/cle/` (exclu par `.gitignore`). |

Le dépôt public `tibakaramokochrist-ux/dabord` **ne doit pas être supprimé** : les Dabord déjà installés y cherchent leurs mises à jour (`src/MiseAJour.cs`). On y publie seulement le README et les versions signées, copiés depuis `dabord/public`.

L'ancien dossier `C:\Data\Regal-creation\Dabord` ne sert plus que pour sa clé privée (`cle/`) : la recopier dans `dabord/cle/` avant de signer.

Pour l'instant, l'édition Relais garde ses mises à jour coupées et son propre dossier de données (`src/App.cs`, classe `Edition`), pour ne pas remplacer le Dabord déjà installé chez les utilisateurs.

## Fabriquer

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Aucun logiciel de développement à installer : le script utilise le compilateur présent dans Windows. Ajoute `-Tests essais.exe` pour fabriquer les tests.

| Fichier | Rôle |
|---|---|
| `src/Coeur.cs` | Tâches, règles de blocage, calcul du programme. Sans dépendance à Windows, à reprendre pour Android. |
| `src/Lecteur.cs` | Retrouve les cours dans un tableau lu. Même remarque. |
| `src/Tableau.cs` | Lecture d'Excel et de Word, recherche des groupes de TD. |
| `src/Ocr.cs` | Lecture de texte des PDF et des images, par Windows. |
| `src/Guetteur.cs` | Repère l'application ou le site au premier plan. |
| `src/Moteur.cs` | Minuteur, rappels, décision de bloquer. |
| `src/Concentration.cs` | Le mode concentration, en grand et dans le coin. |
| `src/MiseAJour.cs`, `src/Cle.cs` | Recherche et installation des mises à jour signées. |
| `src/Barrage.cs` | L'écran de blocage et les rappels. |
| `src/Fenetre.cs`, `src/Ui.cs` | Les écrans et leur apparence. |

## Publier une version

1. Augmenter `AssemblyVersion` dans `src/App.cs`, puis fabriquer et tester.
2. Copier `Dabord.exe` dans `public`, puis le signer :

```powershell
powershell -ExecutionPolicy Bypass -File .\signer.ps1 -Exe .\public\Dabord.exe
```

3. Créer la version GitHub `vX.Y.Z` avec **les deux fichiers** : `Dabord.exe` et `Dabord.sig`.

Le dossier `cle` contient la clé privée. Ne jamais la publier. Si elle est perdue, les applications déjà installées refuseront les versions suivantes et il faudra les retélécharger à la main : en garder une copie sur une clé USB.
