# Écrire une formule dans le contenu de Relais

Une seule règle pour **tout** le contenu (sujets, notions, rattrapages, conseils, langues), dans toutes les matières : **une formule s'écrit en LaTeX, entre deux `$`.**

| Écrire | S'affiche |
|---|---|
| `$e^{u}$` | e avec u en exposant |
| `$e^{3x}$`, `$x^{2} + 1$` | exposants, l'exposant est entre accolades |
| `$x^2$` | permis : un seul caractère d'exposant sans accolades, comme en LaTeX |
| `$u_{n+1}$`, `$H_{2}O$` | indices |
| `$\frac{3}{4}$` | fraction empilée |
| `$\sqrt{2}$` | racine carrée |
| `$x \leq 3$`, `$+\infty$`, `$2 \times 3$` | symboles |
| `$f'(x) = 3e^{3x}$` | le prime s'écrit tel quel |

Hors des `$`, le texte est du français normal : **`^`, `_`, `\` y sont interdits.** Un `3/4` écrit hors formule reste « 3/4 » ; c'est permis (les fractions de 6e s'écrivent ainsi sur les copies).

## Ce que Relais sait afficher

Exposant `^{…}`, indice `_{…}`, `\frac{…}{…}`, `\sqrt{…}`, `\text{…}`, et les symboles :
`\times \div \cdot \pm \leq \geq \neq \approx \infty \to \Rightarrow \Leftrightarrow \in \notin \subset \cup \cap \pi \alpha \beta \gamma \delta \Delta \theta \lambda \mu \sigma \omega \Omega \varphi \circ \ldots \mathbb{R} \mathbb{N} \mathbb{Z} \mathbb{Q} \left( \right) \left[ \right] \{ \} \, \;`.

Tout autre `\commande` est **refusée** par le contrôleur, avec la ligne où elle se trouve. On ajoute un symbole aux deux afficheurs (Python et Dabord) et au jeu d'essai, jamais à un seul.

## Le contrôleur

`formules.py` relit le sujet et les rattrapages **avant** de fabriquer quoi que ce soit (paquets, fiches papier, classe de démonstration). S'il trouve une formule mal écrite (`^` hors formule, `$` oublié, accolade non fermée, commande inconnue), il s'arrête et dit où :

```powershell
..\.venv\Scripts\python formules.py evaluations\analyse-tle-01.json ressources\terminale-analyse.json
```

## Les afficheurs

- Dabord : `dabord/src/Formules.cs` (lecture) et `Ui.T` (affichage), pour tous les écrans.
- Fiches papier et sujets PDF : `formules.dessiner` dans `formules.py`.
- Application mobile : zone de DeepSeek, à faire sur la même règle et le même jeu d'essai.

Les deux lecteurs (Python et C#) passent le **même jeu d'essai** : `essais/formules-corpus.json` (fractions, exposants, indices de chimie, racines, unités, suites).
