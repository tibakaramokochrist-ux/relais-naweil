using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Dabord
{
    /// <summary>
    /// Les formules du contenu de Relais : du LaTeX entre deux $ (règle : correcteur/FORMULES.md).
    /// Même lecture que correcteur/formules.py ; les deux passent le même jeu d'essai (correcteur/essais/formules-corpus.json).
    /// Le correcteur refuse un contenu mal écrit avant de l'envoyer. Ici, Dabord reste tolérant : un texte
    /// qu'il ne sait pas lire s'affiche tel quel, il ne plante jamais.
    /// </summary>
    public class NoeudFormule
    {
        public string Type;          // "t" texte, "sup" exposant, "sub" indice, "frac" fraction, "sqrt" racine
        public string Texte = "";
        public List<NoeudFormule> A, B;
    }

    public class ErreurFormule : Exception { public ErreurFormule(string m) : base(m) { } }

    public static class Formules
    {
        static readonly Dictionary<string, string> Symboles = new Dictionary<string, string>
        {
            { "times", "×" }, { "div", "÷" }, { "cdot", "·" }, { "pm", "±" }, { "leq", "≤" }, { "geq", "≥" }, { "neq", "≠" }, { "approx", "≈" },
            { "infty", "∞" }, { "to", "→" }, { "Rightarrow", "⇒" }, { "Leftrightarrow", "⇔" }, { "in", "∈" }, { "notin", "∉" }, { "subset", "⊂" },
            { "cup", "∪" }, { "cap", "∩" }, { "pi", "π" }, { "alpha", "α" }, { "beta", "β" }, { "gamma", "γ" }, { "delta", "δ" }, { "Delta", "Δ" },
            { "theta", "θ" }, { "lambda", "λ" }, { "mu", "μ" }, { "sigma", "σ" }, { "omega", "ω" }, { "Omega", "Ω" }, { "varphi", "φ" },
            { "circ", "°" }, { "ldots", "…" }, { ",", " " }, { ";", " " }, { " ", " " }, { "{", "{" }, { "}", "}" }, { "%", "%" },
        };
        static readonly Dictionary<char, string> Ensembles = new Dictionary<char, string> { { 'R', "ℝ" }, { 'N', "ℕ" }, { 'Z', "ℤ" }, { 'Q', "ℚ" }, { 'C', "ℂ" } };
        const string Delimiteurs = "()[]|.";
        static readonly Dictionary<char, char> Haut = Table("0123456789+-=()nixaeouhkmt", "⁰¹²³⁴⁵⁶⁷⁸⁹⁺⁻⁼⁽⁾ⁿⁱˣᵃᵉᵒᵘʰᵏᵐᵗ", '⁻');
        static readonly Dictionary<char, char> Bas = Table("0123456789+-=()aeoxhklmnpst", "₀₁₂₃₄₅₆₇₈₉₊₋₌₍₎ₐₑₒₓₕₖₗₘₙₚₛₜ", '₋');

        static Dictionary<char, char> Table(string de, string vers, char moins)
        {
            Dictionary<char, char> d = new Dictionary<char, char>();
            for (int i = 0; i < de.Length; i++) d[de[i]] = vers[i];
            d['−'] = moins;
            return d;
        }

        // ------------------------------------------------------------ lecture

        static void Ajouter(List<NoeudFormule> l, string c)
        {
            if (l.Count > 0 && l[l.Count - 1].Type == "t") l[l.Count - 1].Texte += c;
            else l.Add(new NoeudFormule { Type = "t", Texte = c });
        }

        static List<NoeudFormule> Espaces(List<NoeudFormule> l)
        {
            foreach (NoeudFormule n in l) if (n.Type == "t") n.Texte = Regex.Replace(n.Texte, @"\s+", " ");
            return l;
        }

        static List<NoeudFormule> LireMath(string s, ref int i, bool groupe)
        {
            List<NoeudFormule> l = new List<NoeudFormule>();
            while (i < s.Length)
            {
                char c = s[i];
                if (groupe && c == '}') { i++; return Espaces(l); }
                if (c == '}') throw new ErreurFormule("accolade « } » en trop");
                if (c == '{')
                {
                    i++;
                    foreach (NoeudFormule n in LireMath(s, ref i, true)) { if (n.Type == "t") Ajouter(l, n.Texte); else l.Add(n); }
                    continue;
                }
                if (c == '^' || c == '_')
                {
                    i++;
                    List<NoeudFormule> arg = Argument(s, ref i, c == '^' ? "exposant" : "indice", false);
                    l.Add(new NoeudFormule { Type = c == '^' ? "sup" : "sub", A = arg });
                    continue;
                }
                if (c == '\\')
                {
                    i++;
                    string nom = Commande(s, ref i);
                    if (nom == "frac")
                    {
                        List<NoeudFormule> a = Argument(s, ref i, "numérateur de \\frac", true);
                        List<NoeudFormule> b = Argument(s, ref i, "dénominateur de \\frac", true);
                        l.Add(new NoeudFormule { Type = "frac", A = a, B = b });
                    }
                    else if (nom == "sqrt") l.Add(new NoeudFormule { Type = "sqrt", A = Argument(s, ref i, "contenu de \\sqrt", true) });
                    else if (nom == "text")
                    {
                        if (i >= s.Length || s[i] != '{') throw new ErreurFormule("\\text doit être suivi de {…}");
                        int j = s.IndexOf('}', i);
                        if (j < 0) throw new ErreurFormule("accolade non fermée après \\text");
                        Ajouter(l, s.Substring(i + 1, j - i - 1));
                        i = j + 1;
                    }
                    else if (nom == "mathbb")
                    {
                        if (!(i + 2 < s.Length && s[i] == '{' && s[i + 2] == '}' && Ensembles.ContainsKey(s[i + 1])))
                            throw new ErreurFormule("\\mathbb s'écrit \\mathbb{R}, {N}, {Z}, {Q} ou {C}");
                        Ajouter(l, Ensembles[s[i + 1]]);
                        i += 3;
                    }
                    else if (nom == "left" || nom == "right")
                    {
                        if (i + 1 < s.Length && s[i] == '\\' && (s[i + 1] == '{' || s[i + 1] == '}')) { Ajouter(l, s[i + 1].ToString()); i += 2; }
                        else if (i < s.Length && Delimiteurs.IndexOf(s[i]) >= 0) { if (s[i] != '.') Ajouter(l, s[i].ToString()); i++; }
                        else throw new ErreurFormule("\\" + nom + " doit être suivi d'une parenthèse ou d'un crochet");
                    }
                    else if (Symboles.ContainsKey(nom)) Ajouter(l, Symboles[nom]);
                    else throw new ErreurFormule("commande inconnue « \\" + nom + " » (voir FORMULES.md)");
                    continue;
                }
                Ajouter(l, c.ToString());
                i++;
            }
            if (groupe) throw new ErreurFormule("accolade « { » non fermée");
            return Espaces(l);
        }

        static string Commande(string s, ref int i)
        {
            if (i >= s.Length) throw new ErreurFormule("« \\ » seul à la fin de la formule");
            if (char.IsLetter(s[i]))
            {
                int j = i;
                while (j < s.Length && char.IsLetter(s[j])) j++;
                string nom = s.Substring(i, j - i);
                i = j;
                return nom;
            }
            return s[i++].ToString();
        }

        static List<NoeudFormule> Argument(string s, ref int i, string quoi, bool accolades)
        {
            if (i >= s.Length || s[i] == '}' || (s[i] == ' ' && !accolades)) throw new ErreurFormule("il manque le " + quoi);
            if (s[i] == '{') { i++; return LireMath(s, ref i, true); }
            if (accolades) throw new ErreurFormule("le " + quoi + " doit être entre accolades");
            if (s[i] == '\\')
            {
                i++;
                string nom = Commande(s, ref i);
                if (!Symboles.ContainsKey(nom)) throw new ErreurFormule("après ^ ou _, mettre « \\" + nom + " » entre accolades");
                return new List<NoeudFormule> { new NoeudFormule { Type = "t", Texte = Symboles[nom] } };
            }
            return new List<NoeudFormule> { new NoeudFormule { Type = "t", Texte = s[i++].ToString() } };
        }

        /// <summary>Le texte en morceaux : texte normal (Noeuds null) ou formule (Noeuds). Lève ErreurFormule si c'est mal écrit.</summary>
        public static List<KeyValuePair<string, List<NoeudFormule>>> Lire(string texte)
        {
            string[] m = (texte ?? "").Split('$');
            if (m.Length % 2 == 0) throw new ErreurFormule("nombre de « $ » impair : une formule n'est pas fermée");
            List<KeyValuePair<string, List<NoeudFormule>>> res = new List<KeyValuePair<string, List<NoeudFormule>>>();
            for (int k = 0; k < m.Length; k++)
            {
                if (k % 2 == 0)
                {
                    if (m[k].IndexOf('^') >= 0 || m[k].IndexOf('_') >= 0 || m[k].IndexOf('\\') >= 0)
                        throw new ErreurFormule("signe de formule hors d'une formule : écrire la formule entre deux $, par exemple $e^{u}$");
                    if (m[k] != "") res.Add(new KeyValuePair<string, List<NoeudFormule>>(m[k], null));
                }
                else
                {
                    if (m[k].Trim() == "") throw new ErreurFormule("formule vide « $$ »");
                    int i = 0;
                    res.Add(new KeyValuePair<string, List<NoeudFormule>>(null, LireMath(m[k], ref i, false)));
                }
            }
            return res;
        }

        public static string Erreur(string texte)
        {
            try { Lire(texte); return null; }
            catch (ErreurFormule e) { return e.Message; }
        }

        /// <summary>Vrai si le texte contient une formule bien écrite (sinon, il s'affiche tel quel).</summary>
        public static bool AUneFormule(string texte) { return texte != null && texte.IndexOf('$') >= 0 && Erreur(texte) == null; }

        // ------------------------------------------------------------ texte simple et structure

        static bool Simple(string x) { return Regex.IsMatch(x, "^[A-Za-z0-9.,]+$"); }

        static string Lin(List<NoeudFormule> l)
        {
            StringBuilder sb = new StringBuilder();
            foreach (NoeudFormule n in l)
            {
                if (n.Type == "t") sb.Append(n.Texte);
                else if (n.Type == "sup" || n.Type == "sub")
                {
                    string d = Lin(n.A);
                    Dictionary<char, char> table = n.Type == "sup" ? Haut : Bas;
                    if (d != "" && d.All(c => table.ContainsKey(c))) sb.Append(new string(d.Select(c => table[c]).ToArray()));
                    else sb.Append(n.Type == "sup" ? "^" : "_").Append(d.Length == 1 ? d : "(" + d + ")");
                }
                else if (n.Type == "frac")
                {
                    string a = Lin(n.A), b = Lin(n.B);
                    sb.Append(Simple(a) ? a : "(" + a + ")").Append("/").Append(Simple(b) ? b : "(" + b + ")");
                }
                else if (n.Type == "sqrt")
                {
                    string a = Lin(n.A);
                    sb.Append("√").Append(Simple(a) ? a : "(" + a + ")");
                }
            }
            return sb.ToString();
        }

        static string Struct(List<NoeudFormule> l)
        {
            StringBuilder sb = new StringBuilder();
            foreach (NoeudFormule n in l)
            {
                if (n.Type == "t") sb.Append(n.Texte);
                else if (n.Type == "sup") sb.Append("[^").Append(Struct(n.A)).Append("]");
                else if (n.Type == "sub") sb.Append("[_").Append(Struct(n.A)).Append("]");
                else if (n.Type == "frac") sb.Append("[frac ").Append(Struct(n.A)).Append("|").Append(Struct(n.B)).Append("]");
                else if (n.Type == "sqrt") sb.Append("[sqrt ").Append(Struct(n.A)).Append("]");
            }
            return sb.ToString();
        }

        /// <summary>Forme de contrôle, la même que formules.structure en Python : e[^u], [frac 3|4], H[_2]O.</summary>
        public static string Structure(string texte)
        {
            return string.Concat(Lire(texte).Select(m => m.Value == null ? m.Key : Struct(m.Value)));
        }

        /// <summary>
        /// Le texte sans LaTeX, en caractères simples (eᵘ, √2, 3/4), pour les notifications, les infobulles et tout
        /// endroit qui n'affiche que du texte. Un texte qui n'est pas lisible est rendu tel quel.
        /// </summary>
        public static string Lineaire(string texte)
        {
            if (texte == null || (texte.IndexOf('$') < 0)) return texte;
            try { return string.Concat(Lire(texte).Select(m => m.Value == null ? m.Key : Lin(m.Value))); }
            catch (ErreurFormule) { return texte; }
        }
    }
}
