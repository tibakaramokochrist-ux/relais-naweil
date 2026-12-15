using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Dabord
{
    /// <summary>Une case d'un tableau Excel ou Word. Une case fusionnée couvre plusieurs lignes ou colonnes.</summary>
    public class Cellule
    {
        public string Texte = "";
        public int R0, R1, C0, C1;
    }

    /// <summary>Une feuille Excel, ou un tableau Word.</summary>
    public class Feuille
    {
        public string Nom = "";
        public List<Cellule> Cases = new List<Cellule>();
        public Feuille Tourner() { return new Feuille { Nom = Nom, Cases = Cases.Select(c => new Cellule { Texte = c.Texte, R0 = c.C0, R1 = c.C1, C0 = c.R0, C1 = c.R1 }).ToList() }; }
        public Feuille Couper(int de, int a) { return new Feuille { Nom = Nom, Cases = Cases.Where(c => c.R0 >= de && c.R0 <= a).ToList() }; }
    }

    /// <summary>Un cours lu, avec les groupes auxquels il s'adresse. Sans groupe, il est pour tout le monde.</summary>
    public class Candidat
    {
        public Cours Cours;
        public HashSet<string> Groupes = new HashSet<string>();
    }

    /// <summary>Un emploi du temps trouvé dans un fichier : une feuille, un tableau ou une page.</summary>
    public class Proposition
    {
        public string Nom = "";
        public List<Candidat> Cours = new List<Candidat>();

        /// <summary>Les groupes au choix, par genre (lettre, numéro, nom). Un seul groupe cité ne fait pas un choix.</summary>
        public List<List<string>> Choix()
        {
            string ici = Groupe.Trouver(Nom).FirstOrDefault() ?? "";
            return Cours.SelectMany(c => c.Groupes).Distinct().GroupBy(Groupe.Genre).Where(g => g.Count() > 1 && (ici == "" || Groupe.Genre(ici) != g.Key))
                .OrderByDescending(g => g.Key).Select(g => g.OrderBy(x => x.Length).ThenBy(x => x, StringComparer.Ordinal).ToList()).ToList();
        }

        /// <summary>Les cours communs et ceux des groupes choisis.</summary>
        public List<Cours> Garder(IEnumerable<string> choisis)
        {
            List<string> miens = choisis.Concat(Groupe.Trouver(Nom).Take(1)).ToList();
            List<Cours> l = new List<Cours>();
            foreach (Candidat c in Cours)
            {
                if (miens.Any(m => c.Groupes.Any(g => Groupe.Genre(g) == Groupe.Genre(m)) && !c.Groupes.Any(g => Groupe.Pareil(g, m)))) continue;
                string nom = miens.Any(m => c.Groupes.Any(g => Groupe.Pareil(g, m))) ? Groupe.Effacer(c.Cours.Nom) : c.Cours.Nom;
                l.Add(Lecteur.Affiner(new Cours { Nom = nom == "" ? c.Cours.Nom : nom, Salle = c.Cours.Salle, Prof = c.Cours.Prof, Date = c.Cours.Date, Volume = c.Cours.Volume, Jour = c.Cours.Jour, Debut = c.Cours.Debut, Fin = c.Cours.Fin }));
            }
            return Lecteur.Fusionner(l);
        }
    }

    /// <summary>Les groupes cités dans un texte : « Gr B », « TD 1 et 2 », « Groupes A à C », « GB ».</summary>
    public static class Groupe
    {
        const string Un = @"(?:[A-L]\d?|\d{1,2})(?![\w+#°]|\s?[hH:]\s?\d|\s?[hH]\b|'|’)";
        static readonly Regex Mention = new Regex(@"(?<![\w])(?:(?<mot>(?i:groupes?|grpes?|grps?|gpes?|gps?|gr))(?![A-Za-z])\s*\.?\s*(?:(?i:de\s+)?(?:TD|TP)\s*)?|(?<td>(?i:td|tp))\s*\.?\s*|(?<g>G)\s?\.?)(?:n°|N°|:|-|_)?\s*(?<liste>" + Un + @"(?:\s*(?:,|/|&|\+|-|;|\bet\b|\bà\b)\s*(?:(?i:gr|td|tp|g)\.?\s*)?" + Un + ")*)", RegexOptions.CultureInvariant);
        static readonly Regex Element = new Regex(@"(?<lien>-|à)?\s*(?:(?i:gr|td|tp)\.?\s*|G)?(?<x>[A-L]\d?|\d{1,2})", RegexOptions.CultureInvariant);

        public static List<string> Trouver(string texte)
        {
            List<string> l = new List<string>();
            foreach (Match m in Mention.Matches(texte ?? ""))
            {
                string avant = "";
                foreach (Match e in Element.Matches(m.Groups["liste"].Value))
                {
                    string x = e.Groups["x"].Value.TrimStart('0');
                    if (x == "") continue;
                    if (e.Groups["lien"].Success && avant != "") Entre(l, avant, x);
                    l.Add((char.IsDigit(x[0]) ? "N:" : "L:") + x);
                    avant = x;
                }
            }
            return l.Distinct().ToList();
        }

        static void Entre(List<string> l, string a, string b)
        {
            int x, y;
            if (int.TryParse(a, out x) && int.TryParse(b, out y)) { for (int i = x + 1; i < y; i++) l.Add("N:" + i); }
            else if (a.Length == 1 && b.Length == 1 && char.IsLetter(a[0]) && char.IsLetter(b[0])) for (char c = (char)(a[0] + 1); c < b[0]; c++) l.Add("L:" + c);
        }

        public static char Genre(string g) { return g[0]; }
        public static string Dire(string g) { return g.Substring(2); }

        /// <summary>B et B1 vont ensemble, 1 et 12 non.</summary>
        public static bool Pareil(string a, string b) { return a == b || a[0] == 'L' && b[0] == 'L' && (a.StartsWith(b, StringComparison.Ordinal) || b.StartsWith(a, StringComparison.Ordinal)); }

        public static string Effacer(string nom) { return Lecteur.Propre(Mention.Replace(nom, m => m.Groups["td"].Success ? m.Groups["td"].Value + " " : " ")); }
    }

    /// <summary>Ouvre les fichiers Excel (.xlsx) et Word (.docx) directement : ce sont des archives de fichiers XML.</summary>
    public static class Bureau
    {
        static readonly XNamespace S = "http://schemas.openxmlformats.org/spreadsheetml/2006/main", R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships", W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        const int MaxR = 3000, MaxC = 300;

        public static bool Connait(string chemin) { return Regex.IsMatch(Path.GetExtension(chemin), @"^\.(xls[xmb]?|xlt[xm]|doc[xm]?)$", RegexOptions.IgnoreCase); }

        public static List<Feuille> Ouvrir(string chemin, bool converti = false)
        {
            using (FileStream f = new FileStream(chemin, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                bool zip = f.ReadByte() == 'P' && f.ReadByte() == 'K';
                f.Position = 0;
                bool word = Path.GetExtension(chemin).StartsWith(".doc", StringComparison.OrdinalIgnoreCase);
                if (!zip && !converti)
                {
                    string neuf = Convertir(chemin, word);
                    if (neuf != null) try { return Ouvrir(neuf, true); } finally { try { File.Delete(neuf); } catch (IOException) { } }
                }
                if (!zip) throw new InvalidDataException("ancien format ou fichier protégé. Ouvre-le dans " + (word ? "Word" : "Excel") + ", puis enregistre-le au format " + (word ? ".docx" : ".xlsx") + " sans mot de passe");
                using (ZipArchive z = new ZipArchive(f, ZipArchiveMode.Read))
                {
                    if (z.GetEntry("xl/workbook.xml") != null) return Excel(z);
                    if (z.GetEntry("word/document.xml") != null) return Word(z);
                }
            }
            throw new InvalidDataException("format non reconnu. Enregistre-le en .xlsx, .docx ou PDF");
        }

        /// <summary>Les anciens .xls et .doc passent par Excel ou Word s'ils sont installés, macros coupées, sur une copie.</summary>
        static string Convertir(string chemin, bool word)
        {
            Type t = Type.GetTypeFromProgID(word ? "Word.Application" : "Excel.Application");
            if (t == null) return null;
            string copie = Path.Combine(Path.GetTempPath(), "dabord-" + Guid.NewGuid().ToString("N")), neuf = copie + (word ? ".docx" : ".xlsx");
            copie += Path.GetExtension(chemin);
            dynamic app = null, doc = null;
            try
            {
                File.Copy(chemin, copie);
                app = Activator.CreateInstance(t);
                app.Visible = false;
                app.AutomationSecurity = 3;
                // Le faux mot de passe évite une fenêtre bloquante si le fichier est protégé.
                if (word)
                {
                    app.DisplayAlerts = 0;
                    doc = app.Documents.Open(copie, false, true, false, "x");
                    doc.SaveAs2(neuf, 16);
                }
                else
                {
                    app.DisplayAlerts = false;
                    doc = app.Workbooks.Open(copie, 0, true, Type.Missing, "x");
                    doc.SaveAs(neuf, 51);
                }
                return neuf;
            }
            catch (Exception) { return null; }
            finally
            {
                try { if (doc != null) doc.Close(false); } catch (Exception) { }
                try { if (app != null) { app.Quit(); System.Runtime.InteropServices.Marshal.FinalReleaseComObject(app); } } catch (Exception) { }
                // Sans ça, Excel reste ouvert en arrière-plan.
                doc = app = null;
                GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                try { File.Delete(copie); } catch (Exception) { }
            }
        }

        static XElement Lire(ZipArchive z, string nom)
        {
            ZipArchiveEntry e = z.GetEntry(nom);
            if (e == null) return null;
            if (e.Length > 80000000) throw new InvalidDataException("fichier trop gros");
            using (Stream s = e.Open()) using (XmlReader x = XmlReader.Create(s, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null })) return XDocument.Load(x).Root;
        }

        static string Att(XElement e, XName n) { XAttribute a = e == null ? null : e.Attribute(n); return a == null ? "" : a.Value; }

        // ---------- Excel

        static List<Feuille> Excel(ZipArchive z)
        {
            XElement classeur = Lire(z, "xl/workbook.xml"), liens = Lire(z, "xl/_rels/workbook.xml.rels"), textes = Lire(z, "xl/sharedStrings.xml"), styles = Lire(z, "xl/styles.xml");
            List<string> partages = textes == null ? new List<string>() : textes.Elements(S + "si").Select(Riche).ToList();
            List<string> formats = Formats(styles);
            int decalage = Regex.IsMatch(Att(classeur.Element(S + "workbookPr"), "date1904"), "^(1|true)$") ? 1462 : 0;
            Dictionary<string, string> cibles = liens.Elements().ToDictionary(e => Att(e, "Id"), e => Att(e, "Target"));

            List<Feuille> l = new List<Feuille>();
            foreach (XElement s in classeur.Element(S + "sheets").Elements(S + "sheet"))
            {
                string cible;
                if (Att(s, "state") != "" && Att(s, "state") != "visible" || !cibles.TryGetValue(Att(s, R + "id"), out cible)) continue;
                XElement feuille = Lire(z, cible.StartsWith("/") ? cible.Substring(1) : "xl/" + cible);
                if (feuille == null || feuille.Element(S + "sheetData") == null) continue;
                Feuille n = new Feuille { Nom = Att(s, "name").Trim() };
                Dictionary<long, Cellule> parPlace = new Dictionary<long, Cellule>();
                int r = -1;
                foreach (XElement ligne in feuille.Element(S + "sheetData").Elements(S + "row"))
                {
                    int num, c = -1;
                    r = int.TryParse(Att(ligne, "r"), out num) ? num - 1 : r + 1;
                    if (r >= MaxR) break;
                    foreach (XElement x in ligne.Elements(S + "c"))
                    {
                        int rr, cc;
                        c = Place(Att(x, "r"), out rr, out cc) ? cc : c + 1;
                        string t = Valeur(x, partages, formats, decalage);
                        if (t == "" || c >= MaxC) continue;
                        Cellule k = new Cellule { Texte = t, R0 = r, R1 = r, C0 = c, C1 = c };
                        n.Cases.Add(k);
                        parPlace[(long)r * 100000 + c] = k;
                    }
                }
                XElement fusions = feuille.Element(S + "mergeCells");
                if (fusions != null)
                    foreach (XElement m in fusions.Elements(S + "mergeCell"))
                    {
                        string[] p = Att(m, "ref").Split(':');
                        int a, b, c, d;
                        Cellule k;
                        if (p.Length != 2 || !Place(p[0], out a, out b) || !Place(p[1], out c, out d) || !parPlace.TryGetValue((long)a * 100000 + b, out k)) continue;
                        k.R1 = Math.Min(c, MaxR); k.C1 = Math.Min(d, MaxC);
                    }
                l.Add(n);
            }
            return l;
        }

        static string Riche(XElement si) { return string.Concat(si.Descendants(S + "t").Where(t => t.Parent.Name != S + "rPh").Select(t => t.Value)).Trim(); }

        static bool Place(string s, out int r, out int c)
        {
            r = c = -1;
            Match m = Regex.Match(s, @"^\$?([A-Z]{1,3})\$?(\d{1,7})$");
            if (!m.Success) return false;
            c = 0;
            foreach (char x in m.Groups[1].Value) c = c * 26 + x - 'A' + 1;
            c--;
            r = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) - 1;
            return true;
        }

        static List<string> Formats(XElement styles)
        {
            if (styles == null || styles.Element(S + "cellXfs") == null) return new List<string>();
            Dictionary<string, string> codes = new Dictionary<string, string>();
            foreach (int i in new[] { 14, 15, 16, 17 }) codes[i.ToString()] = "d/m/y";
            foreach (int i in new[] { 18, 19, 20, 21, 45, 46, 47 }) codes[i.ToString()] = "h:mm";
            codes["22"] = "d/m/y h:mm";
            if (styles.Element(S + "numFmts") != null)
                foreach (XElement f in styles.Element(S + "numFmts").Elements()) codes[Att(f, "numFmtId")] = Regex.Replace(Att(f, "formatCode").Split(';')[0], "\"[^\"]*\"|\\\\.|\\[(?![hH]+\\])[^\\]]*\\]|[_*].", "").ToLowerInvariant();
            return styles.Element(S + "cellXfs").Elements(S + "xf").Select(x => { string c; return codes.TryGetValue(Att(x, "numFmtId"), out c) ? c : ""; }).ToList();
        }

        /// <summary>Le texte affiché. Une heure Excel est une fraction de jour, une date un nombre de jours.</summary>
        static string Valeur(XElement c, List<string> partages, List<string> formats, int decalage)
        {
            string type = Att(c, "t"), v = c.Element(S + "v") == null ? "" : c.Element(S + "v").Value;
            if (type == "inlineStr") return c.Element(S + "is") == null ? "" : Riche(c.Element(S + "is"));
            int i;
            if (type == "s") return int.TryParse(v, out i) && i >= 0 && i < partages.Count ? partages[i] : "";
            if (type == "e" || type == "b") return "";
            double d;
            if (type == "str" || !double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return v.Trim();
            string format = int.TryParse(Att(c, "s"), out i) && i >= 0 && i < formats.Count ? formats[i] : "";
            bool heure = format.Contains("h"), date = format.Contains("d") || format.Contains("y");
            if (!heure && !date || d < 0 || d > 2000000) return v;
            string t = "";
            if (date && d >= 1) t = new DateTime(1899, 12, 30).AddDays(Math.Floor(d) + decalage).ToString("dddd dd/MM/yyyy", Temps.Fr);
            int minutes = (int)Math.Round((d - Math.Floor(d)) * 1440) % 1440;
            if (heure && (t == "" || minutes > 0)) t += (t == "" ? "" : " ") + minutes / 60 + "h" + (minutes % 60).ToString("00");
            return t;
        }

        // ---------- Word

        static List<Feuille> Word(ZipArchive z)
        {
            List<Feuille> l = new List<Feuille>();
            string titre = "";
            XElement corps = Lire(z, "word/document.xml").Element(W + "body");
            if (corps == null) return l;
            foreach (XElement e in corps.Descendants().Where(x => (x.Name == W + "tbl" || x.Name == W + "p") && !x.Ancestors(W + "tbl").Any()))
            {
                if (e.Name == W + "p") { string t = Texte(e); if (t != "") titre = t; continue; }
                Feuille n = new Feuille { Nom = titre.Length > 70 ? titre.Substring(0, 70) : titre };
                titre = "";
                Dictionary<int, Cellule> dessus = new Dictionary<int, Cellule>();
                int r = 0;
                foreach (XElement tr in e.Elements(W + "tr"))
                {
                    XElement pr = tr.Element(W + "trPr");
                    int c = pr == null ? 0 : Entier(pr.Element(W + "gridBefore"), 0);
                    foreach (XElement tc in tr.Elements(W + "tc").Concat(tr.Elements(W + "sdt").Descendants(W + "tc")))
                    {
                        XElement p = tc.Element(W + "tcPr"), v = p == null ? null : p.Element(W + "vMerge");
                        int large = p == null ? 1 : Math.Max(1, Entier(p.Element(W + "gridSpan"), 1));
                        Cellule k;
                        if (v != null && Att(v, W + "val") != "restart" && dessus.TryGetValue(c, out k)) k.R1 = r;
                        else
                        {
                            k = new Cellule { Texte = string.Join("\n", tc.Descendants(W + "p").Select(Texte).Where(t => t != "")), R0 = r, R1 = r, C0 = c, C1 = c + large - 1 };
                            dessus[c] = k;
                            n.Cases.Add(k);
                        }
                        c += large;
                    }
                    if (++r >= MaxR) break;
                }
                n.Cases.RemoveAll(k => k.Texte == "");
                l.Add(n);
            }
            return l;
        }

        static int Entier(XElement e, int defaut) { int n; return int.TryParse(Att(e, W + "val"), out n) ? n : defaut; }
        static string Texte(XElement p) { return string.Concat(p.Descendants().Where(x => x.Name == W + "t" || x.Name == W + "br" || x.Name == W + "tab").Select(x => x.Name == W + "t" ? x.Value : x.Name == W + "br" ? "\n" : " ")).Trim(); }
    }

    /// <summary>La lecture des tableaux, quand on connaît déjà les cases : jours en colonnes, en lignes, ou un cours par ligne.</summary>
    public static partial class Lecteur
    {
        static readonly Regex HeureDe = new Regex(H, RegexOptions.CultureInvariant);
        static readonly Regex PlageNue = new Regex(@"^\s*(\d{1,2})\s*(?:-|–|à|/)\s*(\d{1,2})\s*$");
        static readonly Regex Prof = new Regex(@"^\s*(?:m|mr|mme|mlle|dr|dre|pr|prof|docteure?|professeur|monsieur|madame|enseignante?|chargée?)(?:\.|,|\s|:).*$", RegexOptions.IgnoreCase);
        static readonly Regex SalleSeule = new Regex(@"^\s*[A-Z]{0,4}[ \-]?\d{1,4}[A-Z]?\s*$");

        static readonly Regex Avance = new Regex(@"\(\s*(\d{1,3})\s*([hH]?)\s*/\s*(\d{1,3})\s*([hH]?)\s*(?:\)|$)");
        static readonly Regex TypeDevant = new Regex(@"^\W*(CM|CTD|TD|TPE|TP|CC|(?i:examen|cours magistral))\b[\s;:,.\-–/]*(?=\p{L})"), TypeDerriere = new Regex(@"[\s\(\[,;:\-]+(CM|CTD|TD|TPE|TP|CC)[\)\]]?$");

        /// <summary>Sépare « TD; Structures algébriques (12h/15) » en type, matière et volume d'heures.</summary>
        public static Cours Affiner(Cours c)
        {
            Match a = Avance.Match(c.Nom);
            if (a.Success && !(a.Groups[2].Value != "" && a.Groups[4].Value != ""))
            {
                c.Volume = a.Value.Trim(' ', '(', ')');
                c.Nom = Propre(c.Nom.Remove(a.Index, a.Length));
            }
            Match t = TypeDevant.Match(c.Nom);
            if (t.Success) { c.Type = t.Groups[1].Value.Length > 4 ? "Examen" : t.Groups[1].Value; if (t.Value.ToLowerInvariant().Contains("magistral")) c.Type = "CM"; c.Nom = Propre(c.Nom.Substring(t.Length)); }
            else if ((t = TypeDerriere.Match(c.Nom)).Success && t.Index > 2) { c.Type = t.Groups[1].Value; c.Nom = Propre(c.Nom.Remove(t.Index)); }
            c.Nom = Regex.Replace(c.Nom, @"\s*\($", "");
            c.Prof = Regex.Replace(Propre(c.Prof), @"^(?:M|Mr)\b\s*[,.]?\s*", "M. ");
            c.Salle = Propre(c.Salle);
            if (SalleSeule.IsMatch(c.Salle)) c.Salle = "Salle " + c.Salle;
            return c;
        }

        /// <summary>Ce que contient une ligne étiquetée : la matière, le professeur, la salle ou le groupe.</summary>
        static char Role(string etiquette)
        {
            string t = SansAccent(Propre(etiquette)).ToLowerInvariant();
            return Regex.IsMatch(t, @"^(ue\b|ecue|matiere|module|cours\b|intitule|discipline|enseignement)") ? 'm' : Regex.IsMatch(t, @"^(enseignant|prof|intervenant|charge|formateur)") ? 'p' : Regex.IsMatch(t, @"^(salle|lieu|local|amphi)") ? 's' : Regex.IsMatch(t, @"^groupes?$") ? 'g' : ' ';
        }

        /// <summary>« Lundi 14-12-2026 » : la date, si elle tombe bien ce jour de la semaine.</summary>
        static string DateDe(string texte, int jour)
        {
            Match m = Regex.Match(texte, @"(\d{1,2})\s*[-/.]\s*(\d{1,2})\s*[-/.]\s*(\d{4}|\d{2})\b");
            DateTime d;
            if (m.Success && DateTime.TryParseExact(m.Groups[1].Value + "/" + m.Groups[2].Value + "/" + (m.Groups[3].Length == 2 ? "20" : "") + m.Groups[3].Value, "d/M/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out d)
                || DateTime.TryParseExact(Regex.Match(texte, @"\d{1,2}\s+\p{L}+\s+\d{4}").Value, "d MMMM yyyy", Temps.Fr, DateTimeStyles.None, out d))
                return Temps.Numero(d) == jour ? Temps.Cle(d) : "";
            return "";
        }

        class Jalon { public int Jour; public Cellule Case; public int A, B; }
        class Bande { public int A, B, Debut, Fin; }

        /// <summary>Tous les emplois du temps des feuilles données.</summary>
        public static List<Proposition> Lire(List<Feuille> feuilles)
        {
            List<Proposition> l = new List<Proposition>();
            foreach (Feuille f in feuilles)
            {
                Dictionary<Cellule, int> jours = f.Cases.Select(c => new { c, j = JourDe(c.Texte) }).Where(x => x.j > 0).ToDictionary(x => x.c, x => x.j);
                if (jours.Count == 0) continue;
                int enLigne = jours.GroupBy(x => x.Key.R0).Max(g => g.Select(x => x.Value).Distinct().Count()), enColonne = jours.GroupBy(x => x.Key.C0).Max(g => g.Select(x => x.Value).Distinct().Count());
                if (enLigne < 2 && enColonne < 2) continue;

                List<Tuple<string, List<Candidat>>> tableaux = new List<Tuple<string, List<Candidat>>>();
                if (enLigne >= enColonne) Morceaux(f, f.Cases.Where(c => jours.ContainsKey(c)).GroupBy(c => c.R0).Where(g => g.Select(c => jours[c]).Distinct().Count() >= 2).Select(g => g.Key).OrderBy(r => r).ToList(), (m, r) => Grille(m, r), tableaux);
                else
                {
                    int col = jours.GroupBy(x => x.Key.C0).OrderByDescending(g => g.Select(x => x.Value).Distinct().Count()).ThenBy(g => g.Key).First().Key;
                    // Quand la semaine recommence plus bas, c'est un autre tableau.
                    List<Cellule> suite = jours.Keys.Where(c => c.C0 == col).OrderBy(c => c.R0).ToList();
                    List<int> debuts = new List<int> { suite[0].R0 };
                    for (int i = 1; i < suite.Count; i++) if (jours[suite[i]] < jours[suite[i - 1]]) debuts.Add(suite[i].R0);
                    Morceaux(f, debuts, (m, r) => ParLignes(m, col) ?? Grille(m.Tourner(), col), tableaux);
                }

                // Des tableaux sans titre, ou avec le même, forment un seul emploi du temps.
                tableaux = tableaux.Where(t => t.Item2.Count > 0).ToList();
                bool plusieurs = tableaux.Select(t => t.Item1).Where(t => t != "").Distinct().Count() > 1;
                // « Feuil2 » ne dit rien à personne : on prend le titre écrit dans la feuille.
                if (Regex.IsMatch(f.Nom, @"^(feuil|sheet)\w*\s*\d*$", RegexOptions.IgnoreCase) && tableaux.Count > 0 && !plusieurs && tableaux[0].Item1 != "") f.Nom = Majuscules(tableaux[0].Item1);
                foreach (var g in tableaux.GroupBy(t => plusieurs ? t.Item1 : ""))
                {
                    Proposition p = new Proposition { Nom = f.Nom, Cours = g.SelectMany(t => t.Item2).ToList() };
                    if (g.Key != "") p.Nom = f.Nom == "" || feuilles.Count == 1 ? g.Key : f.Nom + ", " + g.Key;
                    else if (Groupe.Trouver(p.Nom).Count == 0 && tableaux.Count == 1 && Groupe.Trouver(tableaux[0].Item1).Count == 1) p.Nom = (p.Nom + " (groupe " + Groupe.Dire(Groupe.Trouver(tableaux[0].Item1)[0]) + ")").Trim();
                    l.Add(p);
                }
            }
            for (int i = 0; i < l.Count; i++)
            {
                if (l[i].Nom == "") l[i].Nom = "Tableau " + (i + 1);
                int k = 2; string nom = l[i].Nom;
                while (l.Take(i).Any(x => x.Nom == l[i].Nom)) l[i].Nom = nom + " (" + k++ + ")";
            }
            return l;
        }

        /// <summary>Coupe la feuille en tableaux. Les lignes de titre vont avec le tableau qui les suit.</summary>
        static void Morceaux(Feuille f, List<int> debuts, Func<Feuille, int, List<Candidat>> lire, List<Tuple<string, List<Candidat>>> sortie)
        {
            List<int> hauts = new List<int>();
            for (int i = 0; i < debuts.Count; i++)
            {
                int bas = i == 0 ? 0 : debuts[i - 1] + 1, r = debuts[i];
                while (r > bas)
                {
                    List<Cellule> ligne = f.Cases.Where(c => c.R0 <= r - 1 && c.R1 >= r - 1).ToList();
                    bool heures = ligne.Count(c => Heures(c.Texte, true) != null || Seule.IsMatch(c.Texte.Trim())) >= 2;
                    if (i > 0 && ligne.Count > 1 && !heures || i > 0 && ligne.Count == 1 && (HeureDe.IsMatch(Normal(ligne[0].Texte)) || PlageNue.IsMatch(ligne[0].Texte) || JourDe(ligne[0].Texte) > 0)) break;
                    r--;
                }
                hauts.Add(r);
            }
            for (int i = 0; i < debuts.Count; i++)
            {
                Feuille m = f.Couper(hauts[i], i + 1 < debuts.Count ? hauts[i + 1] - 1 : int.MaxValue);
                // Une ligne de plusieurs cases est un en-tête de colonnes, pas un titre.
                List<string> titres = m.Cases.Where(c => c.R0 < debuts[i]).GroupBy(c => c.R0).Where(g => g.Count() < 3 && g.Count(c => Groupe.Trouver(c.Texte).Count > 0) < 2).SelectMany(g => g).Where(c => Heures(c.Texte, true) == null && !Seule.IsMatch(c.Texte.Trim()) && c.Texte.Count(char.IsLetter) > 0).OrderBy(c => c.R0).Select(c => Propre(c.Texte)).ToList();
                string titre = titres.LastOrDefault(t => Groupe.Trouver(t).Count > 0) ?? titres.LastOrDefault() ?? "";
                sortie.Add(Tuple.Create(titre.Length > 70 ? titre.Substring(0, 70) : titre, lire(m, debuts[i])));
            }
        }

        /// <summary>Jours en haut, heures à gauche.</summary>
        static List<Candidat> Grille(Feuille f, int haut)
        {
            List<Candidat> l = new List<Candidat>();
            List<Jalon> jours = f.Cases.Where(c => c.R0 == haut).Select(c => new Jalon { Case = c, Jour = JourDe(c.Texte), A = c.C0, B = c.C1 }).Where(j => j.Jour > 0).OrderBy(j => j.A).ToList();
            if (jours.Count == 0) return l;
            // Sans fusion, un jour va jusqu'au suivant. Le dernier prend la largeur habituelle.
            for (int i = 0; i + 1 < jours.Count; i++) if (f.Cases.All(c => c.R0 != haut || c.C0 <= jours[i].B || c.C0 >= jours[i + 1].A)) jours[i].B = jours[i + 1].A - 1;
            if (jours.Count > 1) { List<int> larges = jours.Take(jours.Count - 1).Select(j => j.B - j.A).OrderBy(x => x).ToList(); Jalon d = jours[jours.Count - 1]; d.B = Math.Max(d.B, d.A + larges[larges.Count / 2]); }

            int bord = jours[0].A, sousTitres = jours.Max(j => j.Case.R1);
            List<Cellule> gauche = f.Cases.Where(c => c.C1 < bord && c.R0 > haut).ToList(), corps = f.Cases.Where(c => c.C1 >= bord && c.R0 > sousTitres).ToList();
            List<Bande> bandes = Bandes(gauche, corps.Count == 0 ? 0 : corps.Max(c => c.R1));
            int premier = bandes.Count > 0 ? bandes[0].A : sousTitres + 1;

            // Les groupes peuvent être écrits sous chaque jour, ou à gauche à côté de l'heure.
            List<Cellule> sous = corps.Where(c => c.R0 < premier).ToList();
            if (bandes.Count == 0) sous = corps.Where(c => c.R0 == premier && Heures(c.Texte, false) == null && Groupe.Trouver(c.Texte).Count > 0).ToList();
            List<Cellule> cotes = gauche.Where(c => c.R0 >= premier && Heures(c.Texte, true) == null && !HeureDe.IsMatch(c.Texte)).ToList();
            corps = corps.Except(sous).ToList();
            // Beaucoup d'écoles écrivent chaque créneau sur plusieurs lignes : « UE », « Enseignant », « Salle ».
            bool etiquettes = cotes.Any(c => Role(c.Texte) == 'm') && cotes.Any(c => Role(c.Texte) == 'p' || Role(c.Texte) == 's');
            if (sous.Select(c => Cle(c.Texte)).Distinct().Count() < 2) sous.Clear();
            if (cotes.Select(c => Cle(c.Texte)).Distinct().Count() < 2) cotes.Clear();

            foreach (Jalon j in jours)
            {
                int avant = l.Count;
                if (etiquettes) Etiquettes(l, j, bandes, cotes, corps, sous);
                else Libre(l, j, bandes, cotes, corps, sous);
                string date = DateDe(j.Case.Texte, j.Jour);
                foreach (Candidat c in l.Skip(avant)) c.Cours.Date = date;
            }
            return l;
        }

        static void Etiquettes(List<Candidat> l, Jalon j, List<Bande> bandes, List<Cellule> cotes, List<Cellule> corps, List<Cellule> sous)
        {
            List<Cellule> titres = sous.Where(c => c.C0 <= j.B && c.C1 >= j.A).ToList();
            foreach (Bande b in bandes)
            {
                var ici = corps.Where(c => c.C0 <= j.B && c.C1 >= j.A && c.R0 >= b.A && c.R0 <= b.B).Select(c => new { c, r = cotes.Where(t => t.R0 <= c.R0 && t.R1 >= c.R0).Select(t => Role(t.Texte)).FirstOrDefault() }).ToList();
                foreach (var m in ici.Where(x => x.r == 'm'))
                {
                    Func<char, string> lire = r => string.Join(" ", ici.Where(x => x.r == r && x.c.C0 <= m.c.C1 && x.c.C1 >= m.c.C0).Select(x => x.c.Texte));
                    HashSet<string> g = Marques(titres, titres.Where(t => t.C0 <= m.c.C1 && t.C1 >= m.c.C0).ToList());
                    if (lire('g') != "") g.UnionWith(Groupe.Trouver("groupe " + lire('g')));
                    // Une matière sans professeur ni salle reste un cours ; une salle sans matière n'en est pas un.
                    Case(l, j.Jour, b.Debut, bandes.Last(x => x.A <= m.c.R1).Fin, m.c.Texte, g, lire('s'), lire('p'));
                }
            }
        }

        static void Libre(List<Candidat> l, Jalon j, List<Bande> bandes, List<Cellule> cotes, List<Cellule> corps, List<Cellule> sous)
        {
            {
                List<Cellule> ici = corps.Where(c => c.C0 <= j.B && c.C1 >= j.A).ToList(), titres = sous.Where(c => c.C0 <= j.B && c.C1 >= j.A).ToList();
                var lots = ici.Select(c =>
                {
                    List<Bande> b = bandes.Where(x => x.A <= c.R1 && x.B >= c.R0).ToList();
                    HashSet<string> g = Marques(titres, titres.Where(t => t.C0 <= c.C1 && t.C1 >= c.C0).ToList());
                    if (b.Count > 0) g.UnionWith(Marques(cotes.Where(t => t.R0 <= b.Last().B && t.R1 >= b[0].A).ToList(), cotes.Where(t => t.R0 <= c.R1 && t.R1 >= c.R0).ToList()));
                    return new { c, b, g, cle = (b.Count == 0 ? "r" + c.R0 : b[0].A + "-" + b.Last().A) + "|" + c.C0 + "|" + string.Join(",", g.OrderBy(x => x)) };
                }).GroupBy(x => x.cle);
                foreach (var lot in lots)
                {
                    var x = lot.First();
                    // Deux cases d'un même créneau qui citent des groupes différents sont deux cours.
                    bool separes = lot.Count() > 1 && lot.Count(y => Groupe.Trouver(y.c.Texte).Count > 0 && y.c.Texte.Count(char.IsLetter) > 6) > 1;
                    foreach (string texte in separes ? lot.OrderBy(y => y.c.R0).Select(y => y.c.Texte) : new[] { string.Join("\n", lot.OrderBy(y => y.c.R0).Select(y => y.c.Texte)) })
                        Case(l, j.Jour, x.b.Count == 0 ? -1 : x.b[0].Debut, x.b.Count == 0 ? -1 : x.b.Last().Fin, texte, x.g, "");
                }
            }
        }

        /// <summary>Un jour et une heure par ligne : soit une liste (matière, salle, groupe), soit une colonne par groupe.</summary>
        static List<Candidat> ParLignes(Feuille f, int colJour)
        {
            var heures = f.Cases.Where(c => c.C0 > colJour && (Heures(c.Texte, true) != null || Seule.IsMatch(Normal(c.Texte)))).GroupBy(c => c.C0).Where(g => g.Select(c => c.R0).Distinct().Count() >= 2).ToDictionary(g => g.Key, g => g.ToList());
            if (heures.Count == 0) return null;
            int colHeure = heures.Keys.Min();
            // Des heures sur toute la largeur d'une ligne : c'est une grille couchée.
            if (f.Cases.Where(c => c.C0 > colJour && (Heures(c.Texte, true) != null || Seule.IsMatch(Normal(c.Texte)))).GroupBy(c => c.R0).Any(g => g.Count() > 2)) return null;
            int colFin = heures[colHeure].All(c => Heures(c.Texte, true) == null) && heures.ContainsKey(colHeure + 1) ? colHeure + 1 : colHeure;
            List<Cellule> creneaux = f.Cases.Where(c => c.C0 == colHeure || c.C0 == colFin).ToList();
            int premier = heures[colHeure].Min(c => c.R0);

            Func<int, string> titre = c => { Cellule t = f.Cases.Where(x => x.R0 < premier && x.C0 <= c && x.C1 >= c && x.C1 - x.C0 < 4).OrderBy(x => x.R0).LastOrDefault(); return t == null ? "" : SansAccent(t.Texte).ToLowerInvariant(); };
            int fin = f.Cases.Max(c => c.C1);
            Dictionary<int, string> titres = Enumerable.Range(colFin + 1, Math.Max(0, fin - colFin)).ToDictionary(c => c, titre);
            Func<string, int> role = motif => titres.Where(t => Regex.IsMatch(t.Value, motif)).Select(t => t.Key).DefaultIfEmpty(-1).First();
            int nom = role(@"^(matiere|module|ue\b|ecue|cours|intitule|enseignement|discipline|unite)"), salle = role(@"^(salle|lieu|amphi|local)"), groupe = role(@"^(groupe|gr\b|gpe|td\b)"), type = role(@"^(type|nature)"), enseignant = role(@"^(enseignant|prof|intervenant|charge|formateur)");

            List<Candidat> l = new List<Candidat>();
            List<Cellule> jours = f.Cases.Where(c => c.C0 == colJour && JourDe(c.Texte) > 0).OrderBy(c => c.R0).ToList();
            List<Bande> bandes = new List<Bande>();
            foreach (var g in creneaux.Where(c => c.R0 >= premier).GroupBy(c => c.R0).OrderBy(g => g.Key))
            {
                int[] h = Heures(string.Join(" ", g.OrderBy(c => c.C0).Select(c => c.Texte)), true);
                if (h != null) bandes.Add(new Bande { A = g.Key, B = g.Max(c => c.R1), Debut = h[0], Fin = h[1] });
            }
            for (int i = 0; i + 1 < bandes.Count; i++) if (nom < 0) bandes[i].B = Math.Max(bandes[i].B, bandes[i + 1].A - 1);
            List<Cellule> intitules = nom >= 0 ? new List<Cellule>() : f.Cases.Where(c => c.R0 < premier && c.C0 > colFin && c.C1 - c.C0 < fin - colFin && c.R1 == f.Cases.Where(x => x.R0 < premier && x.C0 > colFin).Max(x => x.R1)).ToList();

            foreach (Bande b in bandes)
            {
                Cellule jour = jours.LastOrDefault(c => c.R0 <= b.A);
                if (jour == null) continue;
                // Un cours fusionné sur deux heures n'est compté qu'une fois, à partir de la première.
                List<Cellule> ligne = f.Cases.Where(c => c.C0 > colFin && c.R0 <= b.B && c.R1 >= b.A).ToList();
                if (nom >= 0)
                {
                    Func<int, string> dans = c => c < 0 ? "" : string.Join(" ", ligne.Where(x => x.C0 <= c && x.C1 >= c).Select(x => x.Texte));
                    string gr = dans(groupe);
                    HashSet<string> g = new HashSet<string>();
                    if (gr != "" && !Regex.IsMatch(SansAccent(gr), "^(tous|toutes|commun|promo|cm)", RegexOptions.IgnoreCase)) { g.UnionWith(Groupe.Trouver("groupe " + gr)); if (g.Count == 0) g.UnionWith(Groupe.Trouver(gr)); if (g.Count == 0) g.Add(Cle(gr)); }
                    string t = dans(type);
                    Case(l, JourDe(jour.Texte), b.Debut, b.Fin, (t == "" ? "" : t + " ") + dans(nom), g, dans(salle), dans(enseignant));
                }
                else
                    foreach (var lot in ligne.Where(c => c.R0 >= b.A).GroupBy(c => c.C0))
                    {
                        Bande der = bandes.Last(x => x.A <= lot.Max(c => c.R1));
                        Cellule un = lot.First();
                        Case(l, JourDe(jour.Texte), b.Debut, der.Fin > b.Debut ? der.Fin : b.Fin, string.Join("\n", lot.OrderBy(c => c.R0).Select(c => c.Texte)), Marques(intitules, intitules.Where(t => t.C0 <= lot.Max(c => c.C1) && t.C1 >= un.C0).ToList()), "");
                    }
            }
            return l;
        }

        /// <summary>Les groupes des titres touchés. S'ils le sont tous, le cours est commun.</summary>
        static HashSet<string> Marques(List<Cellule> tous, List<Cellule> touches)
        {
            HashSet<string> h = new HashSet<string>();
            if (touches.Count == 0 || tous.Select(c => Cle(c.Texte)).Distinct().Count() == touches.Select(c => Cle(c.Texte)).Distinct().Count() && tous.Count > 1) return h;
            foreach (Cellule c in touches) { List<string> g = Groupe.Trouver(c.Texte); if (g.Count > 0) h.UnionWith(g); else h.Add(Cle(c.Texte)); }
            return h;
        }

        static string Cle(string t)
        {
            t = Propre(t);
            if (Regex.IsMatch(t, @"^[A-L]\d?$")) return "L:" + t;
            if (Regex.IsMatch(t, @"^\d{1,2}$")) return "N:" + t.TrimStart('0');
            List<string> g = Groupe.Trouver(t);
            return g.Count == 1 ? g[0] : "T:" + (t.Length > 30 ? t.Substring(0, 30) : t);
        }

        static List<Bande> Bandes(List<Cellule> gauche, int bas)
        {
            List<Bande> l = new List<Bande>();
            var lignes = gauche.Where(c => HeureDe.IsMatch(Normal(c.Texte)) || PlageNue.IsMatch(c.Texte)).GroupBy(c => c.R0).OrderBy(g => g.Key).Select(g => new { r = g.Key, fin = g.Max(c => c.R1), texte = string.Join(" ", g.OrderBy(c => c.C0).Select(c => c.Texte)) }).ToList();
            List<Tuple<int, int, int>> seules = new List<Tuple<int, int, int>>();
            foreach (var x in lignes)
            {
                int[] h = Heures(x.texte, true);
                if (h != null) l.Add(new Bande { A = x.r, B = x.fin, Debut = h[0], Fin = h[1] });
                else { Match m = HeureDe.Match(Normal(x.texte)); if (m.Success) seules.Add(Tuple.Create(x.r, x.fin, Minutes(m, 1))); }
            }
            if (l.Count == 0)
            {
                // Le trou de midi ne rallonge pas le cours qui le précède.
                List<int> ecarts = Enumerable.Range(1, Math.Max(0, seules.Count - 1)).Select(i => seules[i].Item3 - seules[i - 1].Item3).Where(e => e > 0).OrderBy(e => e).ToList();
                int habituel = ecarts.Count == 0 ? 0 : ecarts[(ecarts.Count - 1) / 2];
                for (int i = 0; i < seules.Count && seules.Count > 1; i++)
                {
                    int pas = i + 1 < seules.Count ? seules[i + 1].Item3 - seules[i].Item3 : habituel;
                    if (ecarts.Count > 2 && pas > habituel * 1.5) pas = habituel;
                    if (pas > 0) l.Add(new Bande { A = seules[i].Item1, B = seules[i].Item2, Debut = seules[i].Item3, Fin = seules[i].Item3 + pas });
                }
            }
            for (int i = 0; i + 1 < l.Count; i++) l[i].B = Math.Max(l[i].B, l[i + 1].A - 1);
            if (l.Count > 1)
            {
                List<int> t = l.Take(l.Count - 1).Select(b => b.B - b.A).OrderBy(x => x).ToList();
                Bande d = l[l.Count - 1];
                d.B = Math.Max(d.B, Math.Min(bas, d.A + t[t.Count / 2]));
            }
            return l;
        }

        static string Normal(string t) { return Regex.Replace(Regex.Replace(t ?? "", @"\s+", " "), @"(?<=\d)\s?(?:mn|min)\b", "", RegexOptions.IgnoreCase).Trim(); }

        /// <summary>« 8h-10h », « 08:00 à 10:00 », « 8h00 10h00 ». Dans une colonne d'heures, « 8-10 » suffit.</summary>
        static int[] Heures(string texte, bool colonne)
        {
            string t = Normal(texte);
            Match m = Plage.Match(t);
            int a, b;
            if (m.Success) { a = Minutes(m, 1); b = Minutes(m, 3); }
            else
            {
                m = colonne ? PlageNue.Match(t) : Match.Empty;
                if (!m.Success) return null;
                a = int.Parse(m.Groups[1].Value) * 60; b = int.Parse(m.Groups[2].Value) * 60;
                if (a < 360) return null;
            }
            return b > a && b <= 1440 ? new[] { a, b } : null;
        }

        static int JourDe(string texte)
        {
            string t = SansAccent(texte ?? "").ToLowerInvariant().Trim();
            Match m = Regex.Match(t, @"^([a-z]+)\b\.?\s*(.*)$", RegexOptions.Singleline);
            if (!m.Success || m.Groups[2].Value.Count(char.IsLetter) > 12) return 0;
            for (int j = 1; j <= 7; j++) if (m.Groups[1].Value == Temps.Jours[j] || m.Groups[1].Value == Temps.Jours[j].Substring(0, 3)) return j;
            return 0;
        }

        /// <summary>Lit le contenu d'une case : heures précises, professeur, salle, groupes, et ce qui reste est le nom du cours.</summary>
        static void Case(List<Candidat> l, int jour, int debut, int fin, string texte, HashSet<string> groupes, string salle, string prof = "")
        {
            List<string> lignes = texte.Split('\n', '\r').Select(x => x.Trim()).Where(x => x != "").ToList();
            // Plusieurs heures dans la même case : plusieurs cours.
            List<int> avec = Enumerable.Range(0, lignes.Count).Where(i => Heures(lignes[i], false) != null).ToList();
            if (avec.Count > 1)
            {
                bool tete = avec[0] == 0;
                for (int k = 0; k < avec.Count; k++)
                {
                    int de = tete ? avec[k] : k == 0 ? 0 : avec[k - 1] + 1, a = tete ? (k + 1 < avec.Count ? avec[k + 1] - 1 : lignes.Count - 1) : k + 1 == avec.Count ? lignes.Count - 1 : avec[k];
                    Case(l, jour, debut, fin, string.Join("\n", lignes.Skip(de).Take(a - de + 1)), groupes, salle, prof);
                }
                return;
            }
            // Une ligne par groupe dans la même case : un cours par ligne.
            if (lignes.Count > 1 && lignes.Count(x => Groupe.Trouver(x).Count > 0 && Groupe.Effacer(x).Count(char.IsLetter) > 3) == lignes.Count)
            {
                foreach (string x in lignes) Case(l, jour, debut, fin, x, groupes, salle, prof);
                return;
            }
            if (avec.Count == 1)
            {
                int[] h = Heures(lignes[avec[0]], false);
                debut = h[0]; fin = h[1];
                lignes[avec[0]] = Plage.Replace(Normal(lignes[avec[0]]), " ", 1);
            }
            if (debut < 0) return;
            List<string> noms = new List<string>();
            foreach (string x in lignes)
            {
                if (Prof.IsMatch(x) && lignes.Count > 1) { if (prof == "") prof = x; continue; }
                if (SalleSeule.IsMatch(x)) { if (salle == "") salle = x; continue; }
                noms.Add(x);
            }
            List<Cours> un = new List<Cours>();
            Ajouter(un, jour, debut, fin, string.Join(" ", noms));
            foreach (Cours c in un)
            {
                if (c.Salle == "") c.Salle = Propre(salle);
                c.Prof = Propre(prof);
                Candidat n = new Candidat { Cours = c, Groupes = new HashSet<string>(groupes) };
                n.Groupes.UnionWith(Groupe.Trouver(texte));
                l.Add(n);
            }
        }

        static string Majuscules(string t) { return Regex.Replace(t, @"\p{Lu}{4,}", m => m.Value[0] + m.Value.Substring(1).ToLower(Temps.Fr)); }

        public static string Propre(string t) { return Regex.Replace(Regex.Replace(t ?? "", @"\(\s*\)|\[\s*\]", " "), @"\s+", " ").Trim(' ', '-', '–', ':', ',', '.', '|', '/', '_', ';'); }

        /// <summary>Les pages d'un PDF ou d'une photo, avec les groupes cités dans les cases.</summary>
        public static List<Proposition> Lire(List<Page> pages)
        {
            List<Proposition> l = new List<Proposition>();
            for (int i = 0; i < pages.Count; i++)
            {
                List<Candidat> c = Lire(pages[i]).Select(x => new Candidat { Cours = x, Groupes = new HashSet<string>(Groupe.Trouver(x.Nom)) }).ToList();
                if (c.Count > 0) l.Add(new Proposition { Nom = "Page " + (i + 1), Cours = c });
            }
            if (l.Count > 1) l.Add(new Proposition { Nom = "Toutes les pages", Cours = l.SelectMany(p => p.Cours).GroupBy(c => c.Cours.Jour + "|" + c.Cours.Debut + "|" + c.Cours.Nom).Select(g => g.First()).ToList() });
            return l;
        }
    }
}
