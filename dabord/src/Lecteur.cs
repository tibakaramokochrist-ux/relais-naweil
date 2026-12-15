using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Dabord
{
    /// <summary>Un mot lu sur la page, avec sa position.</summary>
    public class Mot
    {
        public string Texte;
        public double X, Y, L, H;
        public double Cx { get { return X + L / 2; } }
        public double Cy { get { return Y + H / 2; } }
        public Mot(string t, double x, double y, double l, double h) { Texte = t; X = x; Y = y; L = l; H = h; }
    }

    /// <summary>Une page lue : ses mots, et l'image en gris pour retrouver les bords des cases.</summary>
    public class Page
    {
        public List<Mot> Mots = new List<Mot>();
        public byte[] Gris = new byte[0];
        public int L, H;

        /// <summary>
        /// Le haut et le bas (ou la gauche et la droite) de la case qui contient ce mot. On s'éloigne du mot
        /// jusqu'à une rangée presque entièrement différente du fond : un trait ou une autre couleur.
        /// </summary>
        public double[] Case(Mot m, double a, double b, bool vertical)
        {
            int de = (int)(a + (b - a) * 0.15), fin = (int)(b - (b - a) * 0.15), bout = vertical ? H : L, large = vertical ? L : H;
            de = Math.Max(0, de); fin = Math.Min(large - 1, fin);
            if (Gris.Length == 0 || fin - de < 10) return null;
            int haut = (int)(vertical ? m.Y : m.X) - 3, bas = (int)(vertical ? m.Y + m.H : m.X + m.L) + 3;
            if (haut < 1 || bas >= bout - 1) return null;
            int[] histo = new int[256];
            for (int i = de; i <= fin; i++) histo[Point(i, haut, vertical)]++;
            int fond = Array.IndexOf(histo, histo.Max());
            int x = haut, y = bas;
            while (x > 0 && !Bord(x, de, fin, fond, vertical)) x--;
            while (y < bout - 1 && !Bord(y, de, fin, fond, vertical)) y++;
            return x == 0 || y == bout - 1 ? null : new[] { (double)x, y };
        }

        int Point(int i, int rang, bool vertical) { return vertical ? Gris[rang * L + i] : Gris[i * L + rang]; }

        bool Bord(int rang, int de, int fin, int fond, bool vertical)
        {
            int autres = 0;
            for (int i = de; i <= fin; i++) if (Math.Abs(Point(i, rang, vertical) - fond) > 18) autres++;
            return autres > 0.75 * (fin - de + 1);
        }
    }

    /// <summary>
    /// Retrouve les cours dans un emploi du temps en tableau : jours en colonnes ou en lignes,
    /// heures sur le bord ou dans les cases. Le résultat est une proposition, l'étudiant la corrige.
    /// </summary>
    public static partial class Lecteur
    {
        const string H = @"(?<!\d)([01]?\d|2[0-3])\s?(?:[hH:]\s?([0-5]\d)?)";
        static readonly Regex Plage = new Regex(H + @"\s*(?:-|–|—|à|a|>|/|\s)\s*" + H, RegexOptions.CultureInvariant);
        static readonly Regex Seule = new Regex("^" + H + "$", RegexOptions.CultureInvariant);
        static readonly Regex MotHeure = new Regex(@"^[\(\[]?" + H + @"(?:[-–—à/]" + H + @")?[\)\]]?$", RegexOptions.CultureInvariant);
        static readonly Regex Lieu = new Regex(@"\b(?:salle|amphi(?:théâtre|theatre)?|labo)\b\.?\s*:?\s*[\w\-]*", RegexOptions.IgnoreCase);

        class Repere { public int Jour; public Mot Mot; }
        class Borne { public double A, B, Repere; public int Debut, Fin; }
        class Bloc { public List<Mot> Mots; public double[] Cadre; }
        static readonly Regex FausseHeure = new Regex(@"(?<![A-Za-z0-9])[0-9OoIl|]{1,2}(?=\s?[hH:]\s?(?:[0-9Oo]{2}|\W|$))", RegexOptions.CultureInvariant);

        public static List<Cours> Lire(Page page)
        {
            // La lecture confond souvent 0 et O, 1 et I dans les heures.
            List<Mot> mots = page.Mots.Select(m => new Mot(FausseHeure.Replace(m.Texte, x => x.Value.Replace('O', '0').Replace('o', '0').Replace('I', '1').Replace('l', '1').Replace('|', '1')), m.X, m.Y, m.L, m.H)).ToList();
            List<Repere> jours = TrouverJours(mots);
            if (jours.Count < 2) return new List<Cours>();
            double ecartX = jours.Max(j => j.Mot.Cx) - jours.Min(j => j.Mot.Cx), ecartY = jours.Max(j => j.Mot.Cy) - jours.Min(j => j.Mot.Cy);
            bool colonnes = ecartX > ecartY;
            Func<Mot, double> axeJour = m => colonnes ? m.Cx : m.Cy, axeHeure = m => colonnes ? m.Cy : m.Cx;
            jours = jours.OrderBy(j => axeJour(j.Mot)).ToList();

            double[] centres = jours.Select(j => axeJour(j.Mot)).ToArray();
            double pas = Enumerable.Range(1, centres.Length - 1).Select(i => centres[i] - centres[i - 1]).OrderBy(x => x).ElementAt((centres.Length - 1) / 2);
            double avant = centres[0] - pas / 2;

            // Le bord du tableau : les heures écrites avant le premier jour (à gauche ou en haut).
            double finTitres = jours.Max(j => colonnes ? j.Mot.Y + j.Mot.H : j.Mot.X + j.Mot.L);
            List<Mot> bord, corps;
            if (colonnes)
            {
                bord = mots.Where(m => m.Cx < avant && m.Cy > jours[0].Mot.Y - pas).ToList();
                corps = mots.Where(m => m.Cx >= avant && m.Y > finTitres - 2).ToList();
            }
            else
            {
                double haut = jours.Min(j => j.Mot.Y), hauteur = jours[0].Mot.H;
                bord = mots.Where(m => m.Cy < avant || m.Y + m.H < haut - hauteur / 2 && Seule.IsMatch(m.Texte)).Where(m => m.X > finTitres - 2).ToList();
                corps = mots.Where(m => m.Cy >= avant && m.X > finTitres - 2 && !bord.Contains(m)).ToList();
            }
            List<Borne> bornes = TrouverBornes(bord, colonnes);

            List<Cours> cours = new List<Cours>();
            for (int i = 0; i < jours.Count; i++)
            {
                double a = i == 0 ? avant : (centres[i - 1] + centres[i]) / 2;
                double b = i == centres.Length - 1 ? centres[i] + pas / 2 : (centres[i] + centres[i + 1]) / 2;
                List<Mot> caseJour = corps.Where(m => axeJour(m) >= a && axeJour(m) < b).ToList();
                cours.AddRange(LireJour(jours[i].Jour, caseJour, bornes, colonnes, page, a, b));
            }
            return Fusionner(cours);
        }

        static List<Cours> LireJour(int jour, List<Mot> mots, List<Borne> bornes, bool colonnes, Page page, double a0, double b0)
        {
            // Heures écrites dans les cases : elles priment, elles sont plus précises que le bord.
            List<Bloc> blocs = Blocs(mots, colonnes, page, a0, b0);
            List<Cours> l = new List<Cours>();
            foreach (Bloc bloc in blocs)
            {
                List<string> lignes = Lignes(bloc.Mots);
                List<int> avecHeure = Enumerable.Range(0, lignes.Count).Where(i => Plage.IsMatch(lignes[i])).ToList();
                if (avecHeure.Count > 0)
                {
                    bool enTete = avecHeure[0] == 0;
                    for (int k = 0; k < avecHeure.Count; k++)
                    {
                        int de = enTete ? avecHeure[k] : (k == 0 ? 0 : avecHeure[k - 1] + 1);
                        int a = enTete ? (k + 1 < avecHeure.Count ? avecHeure[k + 1] - 1 : lignes.Count - 1) : (k + 1 == avecHeure.Count ? lignes.Count - 1 : avecHeure[k]);
                        Match h = Plage.Match(lignes[avecHeure[k]]);
                        string texte = string.Join(" ", lignes.Skip(de).Take(a - de + 1)).Replace(h.Value, " ");
                        Ajouter(l, jour, Minutes(h, 1), Minutes(h, 3), texte);
                    }
                }
                else if (bornes.Count > 0)
                {
                    double debut = bloc.Mots.Min(m => colonnes ? m.Y : m.X), fin = bloc.Mots.Max(m => colonnes ? m.Y + m.H : m.X + m.L);
                    List<Borne> touchees;
                    if (bloc.Cadre != null)
                    {
                        // L'heure écrite en face de la case, ou juste sur son trait du haut.
                        double marge = bloc.Mots.Average(m => m.H) * 0.7;
                        touchees = bornes.Where(x => x.Repere >= bloc.Cadre[0] - marge && x.Repere < bloc.Cadre[1] - marge).ToList();
                    }
                    else touchees = bornes.Where(x => Math.Min(fin, x.B) - Math.Max(debut, x.A) > 0.25 * Math.Min(fin - debut, x.B - x.A)).ToList();
                    if (touchees.Count == 0) continue;
                    Ajouter(l, jour, touchees.Min(x => x.Debut), touchees.Max(x => x.Fin), string.Join(" ", lignes));
                }
            }
            return l;
        }

        static void Ajouter(List<Cours> l, int jour, int debut, int fin, string texte)
        {
            Match s = Lieu.Match(texte);
            string salle = s.Value.Trim();
            string nom = Regex.Replace(s.Success ? texte.Remove(s.Index, s.Length) : texte, @"\s+", " ").Trim(' ', '-', '–', ':', ',', '.', '|', '(', ')', '/');
            if (nom.Count(char.IsLetter) < 2 || fin <= debut || fin - debut > 10 * 60) return;
            if (Regex.IsMatch(nom, @"^(pause|repas|déjeuner|dejeuner|midi|récréation|recreation|libre|férié|ferie|jour férié|congés?|vacances)\b", RegexOptions.IgnoreCase)) return;
            l.Add(new Cours { Nom = nom, Salle = salle, Jour = jour, Debut = debut, Fin = fin });
        }

        static int Minutes(Match m, int g)
        {
            int h = int.Parse(m.Groups[g].Value, CultureInfo.InvariantCulture);
            return h * 60 + (m.Groups[g + 1].Success ? int.Parse(m.Groups[g + 1].Value, CultureInfo.InvariantCulture) : 0);
        }

        /// <summary>Bandes horaires du bord : « 8h-10h » donne une bande, « 8h » puis « 9h » donnent l'intervalle entre les deux.</summary>
        static List<Borne> TrouverBornes(List<Mot> bord, bool colonnes)
        {
            List<Borne> l = new List<Borne>();
            Func<Mot, double> axe = m => colonnes ? m.Cy : m.Cx;
            List<Mot> heures = bord.Where(m => m.Texte.Any(char.IsDigit) || m.Texte.Length <= 2).ToList();
            if (heures.Count == 0) return l;

            double taille = heures.Average(m => m.H);
            List<Tuple<double, string>> textes = new List<Tuple<double, string>>();
            foreach (List<Mot> g in Grouper(heures, m => colonnes ? m.Y : m.X, m => colonnes ? m.Y + m.H : m.X + m.L, taille * (colonnes ? 0.9 : 1.2)))
                textes.Add(Tuple.Create(g.Average(axe), string.Join(" ", Lignes(g))));

            List<Tuple<double, int, int>> plages = new List<Tuple<double, int, int>>();
            foreach (Tuple<double, string> t in textes)
            {
                Match h = Plage.Match(t.Item2);
                if (h.Success) plages.Add(Tuple.Create(t.Item1, Minutes(h, 1), Minutes(h, 3)));
            }
            if (plages.Count >= 2)
            {
                plages = plages.Where(p => p.Item3 > p.Item2).OrderBy(p => p.Item1).ToList();
                for (int i = 0; i < plages.Count; i++)
                {
                    double moitie = i + 1 < plages.Count ? (plages[i + 1].Item1 - plages[i].Item1) / 2 : i > 0 ? (plages[i].Item1 - plages[i - 1].Item1) / 2 : 50;
                    double a = i > 0 ? (plages[i - 1].Item1 + plages[i].Item1) / 2 : plages[i].Item1 - moitie;
                    l.Add(new Borne { Repere = plages[i].Item1, A = a, B = plages[i].Item1 + moitie, Debut = plages[i].Item2, Fin = plages[i].Item3 });
                }
                return l;
            }

            List<Tuple<double, int>> seules = new List<Tuple<double, int>>();
            foreach (Mot m in heures)
            {
                Match h = Seule.Match(m.Texte.Trim('.', ',', '-'));
                if (h.Success) seules.Add(Tuple.Create(axe(m), Minutes(h, 1)));
            }
            seules = seules.OrderBy(s => s.Item1).ToList();
            for (int i = 0; i < seules.Count && seules.Count > 1; i++)
            {
                // Après la dernière heure, on prolonge du même pas.
                int v = Math.Min(i, seules.Count - 2);
                double ecart = seules[v + 1].Item1 - seules[v].Item1;
                int pas = seules[v + 1].Item2 - seules[v].Item2;
                if (pas > 0) l.Add(new Borne { Repere = seules[i].Item1, A = seules[i].Item1, B = seules[i].Item1 + ecart, Debut = seules[i].Item2, Fin = seules[i].Item2 + pas });
            }
            return l;
        }

        static List<Repere> TrouverJours(List<Mot> mots)
        {
            List<Repere> tous = new List<Repere>();
            foreach (Mot m in mots)
            {
                string t = SansAccent(m.Texte).ToLowerInvariant().Trim('.', ',', ':', ';', '|', '-', '(', ')');
                for (int j = 1; j <= 7; j++)
                    if (t == Temps.Jours[j] || t == Temps.Jours[j].Substring(0, 3) || t.Length >= 5 && Distance(t, Temps.Jours[j]) <= 1)
                    { tous.Add(new Repere { Jour = j, Mot = m }); break; }
            }
            // Un jour peut apparaître aussi dans un titre : on garde l'alignement qui réunit le plus de jours différents.
            List<Repere> mieux = new List<Repere>();
            foreach (Repere r in tous)
                foreach (bool ligne in new[] { true, false })
                {
                    List<Repere> g = tous.Where(x => ligne ? Math.Abs(x.Mot.Cy - r.Mot.Cy) < r.Mot.H * 1.5 : Math.Abs(x.Mot.X - r.Mot.X) < r.Mot.H * 4)
                        .GroupBy(x => x.Jour).Select(x => x.First()).ToList();
                    if (g.Count > mieux.Count) mieux = g;
                }
            return mieux;
        }

        /// <summary>Réunit les mots d'une même case : par ses bords si on les voit, sinon par le vide qui l'entoure.</summary>
        static List<Bloc> Blocs(List<Mot> mots, bool colonnes, Page page, double a, double b)
        {
            List<Bloc> l = new List<Bloc>();
            if (mots.Count == 0) return l;
            double h = mots.Average(m => m.H);
            List<Mot> sansBord = new List<Mot>();
            foreach (Mot m in mots)
            {
                double[] c = page.Case(m, a, b, colonnes);
                if (c == null) { sansBord.Add(m); continue; }
                Bloc meme = l.FirstOrDefault(x => Math.Abs(x.Cadre[0] - c[0]) < h / 2 && Math.Abs(x.Cadre[1] - c[1]) < h / 2);
                if (meme == null) l.Add(meme = new Bloc { Mots = new List<Mot>(), Cadre = c });
                meme.Mots.Add(m);
            }
            if (sansBord.Count > 0) l.AddRange(ParVide(sansBord, colonnes, h).Select(g => new Bloc { Mots = g }));
            return l;
        }

        static List<List<Mot>> ParVide(List<Mot> mots, bool colonnes, double h)
        {
            return colonnes ? Grouper(mots, m => m.Y, m => m.Y + m.H, h * 1.25) : Grouper(mots, m => m.X, m => m.X + m.L, h * 1.4);
        }

        static List<List<Mot>> Grouper(List<Mot> mots, Func<Mot, double> debut, Func<Mot, double> fin, double vide)
        {
            List<List<Mot>> l = new List<List<Mot>>();
            double bout = double.NegativeInfinity;
            foreach (Mot m in mots.OrderBy(debut))
            {
                if (debut(m) - bout > vide) l.Add(new List<Mot>());
                l[l.Count - 1].Add(m);
                bout = Math.Max(bout, fin(m));
            }
            return l;
        }

        static List<string> Lignes(List<Mot> mots)
        {
            List<List<Mot>> l = new List<List<Mot>>();
            foreach (Mot m in mots.OrderBy(m => m.Cy))
            {
                List<Mot> derniere = l.LastOrDefault();
                if (derniere == null || m.Cy - derniere.Average(x => x.Cy) > m.H * 0.6) l.Add(derniere = new List<Mot>());
                derniere.Add(m);
            }
            return l.Select(g => string.Join(" ", g.OrderBy(m => m.X).Select(m => m.Texte))).ToList();
        }

        /// <summary>Un même cours écrit sur deux bandes qui se suivent n'en fait qu'un.</summary>
        public static List<Cours> Fusionner(List<Cours> cours)
        {
            List<Cours> l = new List<Cours>();
            foreach (Cours c in cours.OrderBy(c => c.Jour).ThenBy(c => c.Debut))
            {
                Cours p = l.LastOrDefault();
                if (p != null && p.Jour == c.Jour && p.Nom == c.Nom && p.Type == c.Type && p.Prof == c.Prof && p.Date == c.Date && c.Debut <= p.Fin) p.Fin = Math.Max(p.Fin, c.Fin);
                else l.Add(c);
            }
            return l;
        }

        static string SansAccent(string s)
        {
            StringBuilder b = new StringBuilder();
            foreach (char c in s.Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(c);
            return b.ToString();
        }

        static int Distance(string a, string b)
        {
            int[,] d = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (int j = 0; j <= b.Length; j++) d[0, j] = j;
            for (int i = 1; i <= a.Length; i++)
                for (int j = 1; j <= b.Length; j++)
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j], d[i, j - 1]) + 1, d[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            return d[a.Length, b.Length];
        }
    }
}
