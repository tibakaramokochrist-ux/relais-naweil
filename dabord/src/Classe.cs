using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

// La partie Relais de l'enseignant : lire ce que le correcteur a trouvé sur toute une classe,
// et faire tourner le correcteur (Python, sur ce PC) sans ouvrir de terminal.
// Comme Coeur.cs, aucune dépendance à l'affichage Windows : ce fichier est testé.
namespace Dabord
{
    public class EleveClasse
    {
        public string Numero = "", Cause = "", CauseClasse = "", Paquet = "";
        /// <summary>Le résultat entier, en texte court pour un code QR (feuilles à cocher seulement) : le téléphone refait le diagnostic, sans réseau.</summary>
        public string CodeTelephone = "";
        public int Note, Sur = 20, AVerifier;
        public bool CauseCertaine, CauseParProfesseur, AvisProfesseur;
        public long Octets;
    }

    /// <summary>Une ligne d'un graphique : un nom, un détail, un nombre d'élèves et une part de 0 à 1.</summary>
    public class Compte
    {
        public string Nom = "", Detail = "", Groupe = "";
        public int Nombre;
        public double Part;
    }

    /// <summary>Le bilan d'une classe : ce que le correcteur a trouvé sur toutes les copies d'un contrôle.</summary>
    public class BilanClasse
    {
        public string Dossier = "", Id = "", Titre = "", Classe = "", Evaluation = "", Date = "";
        public List<EleveClasse> Eleves = new List<EleveClasse>();
        /// <summary>Pour chaque notion, la part des élèves qui l'ont acquise.</summary>
        public List<Compte> Notions = new List<Compte>();
        /// <summary>Les vraies causes des erreurs, de la plus fréquente à la moins fréquente.</summary>
        public List<Compte> Causes = new List<Compte>();
        /// <summary>Les idées fausses repérées dans les réponses, et combien d'élèves les ont.</summary>
        public List<Compte> Erreurs = new List<Compte>();
        public double SecondesParCopie;
        /// <summary>Copies écrites à la main (copies.py), et non feuilles à cocher.</summary>
        public bool Manuscrit;
        /// <summary>Le nombre d'élèves par tranche de note, ramenée sur 20 : 0-4, 5-8, 9-12, 13-16, 17-20.</summary>
        public int[] Tranches = new int[5];

        public static readonly string[] NomsTranches = { "0 à 4", "5 à 8", "9 à 12", "13 à 16", "17 à 20" };

        public double Moyenne { get { return Eleves.Count == 0 ? 0 : Eleves.Average(e => Sur20(e)); } }
        public int AFaireVerifier { get { return Eleves.Count(e => e.AVerifier > 0); } }
        public bool AvecPaquets { get { return Eleves.Any(e => e.Paquet != ""); } }

        public static double Sur20(EleveClasse e) { return 20.0 * e.Note / Math.Max(1, e.Sur); }

        public static int Tranche(double sur20) { return sur20 <= 4 ? 0 : sur20 <= 8 ? 1 : sur20 <= 12 ? 2 : sur20 <= 16 ? 3 : 4; }

        static Dictionary<string, object> D(object o) { return o as Dictionary<string, object> ?? new Dictionary<string, object>(); }
        static IEnumerable<object> L(object o) { System.Collections.IEnumerable e = o as System.Collections.IEnumerable; return e == null || o is string ? Enumerable.Empty<object>() : e.Cast<object>(); }
        static object V(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) ? v : null; }
        static string S(Dictionary<string, object> d, string k) { object v = V(d, k); return v == null ? "" : Convert.ToString(v, CultureInfo.InvariantCulture); }
        static int I(Dictionary<string, object> d, string k) { object v = V(d, k); return v == null ? 0 : Convert.ToInt32(v, CultureInfo.InvariantCulture); }
        static double F(Dictionary<string, object> d, string k) { object v = V(d, k); return v == null ? 0 : Convert.ToDouble(v, CultureInfo.InvariantCulture); }

        static Dictionary<string, object> Json(string fichier)
        {
            try { return new JavaScriptSerializer { MaxJsonLength = 20000000 }.DeserializeObject(File.ReadAllText(fichier, Encoding.UTF8)) as Dictionary<string, object>; }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (ArgumentException) { return null; }
            catch (InvalidOperationException) { return null; }
        }

        /// <summary>
        /// Lit le dossier d'une classe : resultats.json (écrit par la correction) et, s'ils existent, les paquets des élèves.
        /// Le sujet est cherché dans le dossier des évaluations, pour donner leur nom aux notions et aux erreurs.
        /// Renvoie null si le dossier ne contient pas de résultats lisibles.
        /// </summary>
        public static BilanClasse Lire(string dossier, string evaluations)
        {
            Dictionary<string, object> r = Json(Path.Combine(dossier, "resultats.json"));
            if (r == null) return null;
            BilanClasse b = new BilanClasse { Dossier = dossier, Id = Path.GetFileName(dossier.TrimEnd('\\', '/')), Evaluation = S(r, "evaluation") };
            string fichierSujet = evaluations == null ? "" : Path.Combine(evaluations, b.Evaluation + ".json");
            Dictionary<string, object> sujet = File.Exists(fichierSujet) ? Json(fichierSujet) : null;
            if (sujet == null) sujet = new Dictionary<string, object>();
            b.Evaluation = b.Evaluation == "" ? b.Id : b.Evaluation;
            b.Titre = S(sujet, "titre") == "" ? b.Evaluation : S(sujet, "titre");
            Dictionary<string, object> notions = D(V(sujet, "notions")), erreurs = D(V(sujet, "erreurs"));

            // Les paquets des élèves, s'ils ont été préparés.
            Dictionary<string, Dictionary<string, object>> paquets = new Dictionary<string, Dictionary<string, object>>();
            Dictionary<string, string> fichiers = new Dictionary<string, string>();
            string dp = Path.Combine(dossier, "paquets");
            if (Directory.Exists(dp))
                foreach (string f in Directory.GetFiles(dp, "*.relais.json"))
                {
                    Dictionary<string, object> p = Json(f);
                    if (p == null || S(p, "format") != Paquet.Format) continue;
                    paquets[S(p, "eleve")] = p;
                    fichiers[S(p, "eleve")] = f;
                    if (b.Classe == "") b.Classe = S(p, "classe");
                    if (b.Date == "") b.Date = S(D(V(p, "evaluation")), "date");
                }

            Dictionary<string, int[]> reussite = new Dictionary<string, int[]>(); // notion -> { justes, réponses }
            Dictionary<string, int> idees = new Dictionary<string, int>();
            foreach (object o in L(V(r, "eleves")))
            {
                Dictionary<string, object> e = D(o);
                EleveClasse x = new EleveClasse { Numero = S(e, "numero"), Note = I(e, "note"), Sur = Math.Max(1, I(e, "sur")), AVerifier = L(V(e, "a_verifier")).Count() };
                Dictionary<string, object> p;
                if (paquets.TryGetValue(x.Numero, out p))
                {
                    Dictionary<string, object> c = D(V(p, "cause"));
                    x.Cause = S(c, "nom"); x.CauseClasse = S(c, "classe");
                    x.CauseCertaine = V(c, "certaine") is bool && (bool)V(c, "certaine");
                    x.CauseParProfesseur = S(c, "par") == "professeur";
                    x.AvisProfesseur = V(p, "avis_professeur") != null;
                    x.Paquet = fichiers[x.Numero];
                    x.Octets = new FileInfo(x.Paquet).Length;
                }
                // Le même format que l'application mobile (mobile/src/coeur/paquet.ts).
                string lettres = string.Concat(L(V(e, "details")).Select(q => S(D(q), "reponse")).Select(t => t == "" ? "-" : t));
                if (S(sujet, "type") != "manuscrit" && lettres.Length > 0 && lettres.All(ch => "ABCD-".IndexOf(ch) >= 0) && lettres.Length == L(V(e, "details")).Count())
                    x.CodeTelephone = "RELAIS1|" + S(r, "evaluation") + "|" + x.Numero + "|" + lettres + "|" + string.Join(",", L(V(e, "a_verifier")).Select(q => Convert.ToString(q, CultureInfo.InvariantCulture)))
                        + (x.CauseParProfesseur ? "|" + S(D(V(paquets[x.Numero], "cause")), "notion") : x.AvisProfesseur && x.Cause == "" ? "|aucune" : "");
                b.Eleves.Add(x);
                b.Tranches[Tranche(Sur20(x))]++;
                foreach (string code in D(V(e, "erreurs")).Keys)
                    idees[code] = (idees.ContainsKey(code) ? idees[code] : 0) + 1;
                foreach (object q in L(V(e, "details")))
                {
                    Dictionary<string, object> d = D(q);
                    string n = S(d, "notion");
                    if (n == "") continue;
                    if (!reussite.ContainsKey(n)) reussite[n] = new int[2];
                    reussite[n][1]++;
                    if (V(d, "juste") is bool && (bool)V(d, "juste")) reussite[n][0]++;
                }
            }
            b.Eleves = b.Eleves.OrderBy(x => x.Numero, StringComparer.Ordinal).ToList();
            int nb = b.Eleves.Count;

            // Les notions : d'après le diagnostic des paquets (acquise ou non), sinon d'après les bonnes réponses.
            List<string> ordre = notions.Keys.Concat(reussite.Keys).Distinct().ToList();
            foreach (string n in ordre)
            {
                Dictionary<string, object> info = D(V(notions, n));
                string nom = S(info, "nom") == "" ? n : S(info, "nom"), classe = S(info, "classe");
                Compte k = new Compte { Nom = nom + (classe == "" ? "" : " (" + classe + ")") };
                List<Dictionary<string, object>> etats = paquets.Values.Select(p => L(V(p, "notions")).Select(z => D(z)).FirstOrDefault(z => S(z, "id") == n)).Where(z => z != null).ToList();
                if (etats.Count > 0)
                {
                    k.Nombre = etats.Count(z => S(z, "etat") == "acquise");
                    k.Part = (double)k.Nombre / etats.Count;
                    k.Detail = k.Nombre + " élève" + (k.Nombre > 1 ? "s" : "") + " sur " + etats.Count;
                }
                else if (reussite.ContainsKey(n))
                {
                    k.Part = (double)reussite[n][0] / Math.Max(1, reussite[n][1]);
                    k.Nombre = reussite[n][0];
                    k.Detail = Math.Round(k.Part * 100) + " % de bonnes réponses";
                }
                else continue;
                b.Notions.Add(k);
            }

            // Les vraies causes : combien d'élèves bloquent en réalité sur chaque notion de base.
            foreach (IGrouping<string, Dictionary<string, object>> g in paquets.Values.Select(p => D(V(p, "cause"))).Where(c => S(c, "nom") != "").GroupBy(c => S(c, "nom")).OrderByDescending(g => g.Count()).ThenBy(g => g.Key))
            {
                Dictionary<string, object> c = g.First();
                List<string> aussi = L(V(c, "explique")).Select(z => Convert.ToString(z)).ToList();
                b.Causes.Add(new Compte
                {
                    Nom = g.Key + (S(c, "classe") == "" ? "" : " (" + S(c, "classe") + ")"), Nombre = g.Count(), Part = (double)g.Count() / Math.Max(1, nb),
                    Detail = aussi.Count == 0 ? "" : "Explique aussi les erreurs sur : " + string.Join(", ", aussi).ToLowerInvariant() + "."
                });
            }

            foreach (KeyValuePair<string, int> x in idees.OrderByDescending(x => x.Value).ThenBy(x => x.Key, StringComparer.Ordinal))
            {
                // La notion où l'idée fausse se montre : celle de la première question qui la piège.
                Dictionary<string, object> q = L(V(sujet, "questions")).Select(z => D(z)).FirstOrDefault(z => D(V(z, "pieges")).Values.Any(v => Convert.ToString(v) == x.Key));
                string groupe = q == null ? "" : S(D(V(notions, S(q, "notion"))), "nom");
                b.Erreurs.Add(new Compte { Nom = S(erreurs, x.Key) == "" ? x.Key : S(erreurs, x.Key), Detail = x.Key, Groupe = groupe == "" ? "Autres" : groupe, Nombre = x.Value, Part = (double)x.Value / Math.Max(1, nb) });
            }

            List<double> durees = D(V(r, "durees_validation_s")).Values.Select(v => Convert.ToDouble(v, CultureInfo.InvariantCulture)).ToList();
            b.SecondesParCopie = durees.Count == 0 ? 0 : durees.Average();
            b.Manuscrit = S(sujet, "type") == "manuscrit";
            if (b.Classe == "") b.Classe = S(sujet, "classe");
            if (b.Classe == "") b.Classe = b.Id;
            return b;
        }
    }

    /// <summary>Le correcteur Relais (Python), rangé à côté de l'application : le trouver, le préparer, le lancer.</summary>
    public static class Correcteur
    {
        static string racine;

        /// <summary>Le dossier du projet (celui qui contient correcteur\scanner.py), cherché à partir de l'application. Null s'il n'y est pas.</summary>
        public static string Racine
        {
            get
            {
                if (racine != null) return racine == "" ? null : racine;
                racine = "";
                for (DirectoryInfo d = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory); d != null; d = d.Parent)
                    if (File.Exists(Path.Combine(d.FullName, @"correcteur\scanner.py"))) { racine = d.FullName; break; }
                return racine == "" ? null : racine;
            }
        }

        public static string Dossier { get { return Path.Combine(Racine, "correcteur"); } }
        public static string Evaluations { get { return Path.Combine(Dossier, "evaluations"); } }
        public static string Resultats { get { return Path.Combine(Dossier, "resultats"); } }
        public static string Python { get { return Path.Combine(Racine, @".venv\Scripts\python.exe"); } }

        /// <summary>Les classes déjà corrigées : les dossiers de résultats, la plus récente d'abord.</summary>
        public static List<string> Classes()
        {
            if (Racine == null || !Directory.Exists(Resultats)) return new List<string>();
            return Directory.GetDirectories(Resultats).Where(d => File.Exists(Path.Combine(d, "resultats.json")))
                .OrderByDescending(d => File.GetLastWriteTime(Path.Combine(d, "resultats.json"))).ToList();
        }

        /// <summary>Les sujets de contrôle que la caméra sait corriger.</summary>
        public static List<string> Sujets()
        {
            if (Racine == null || !Directory.Exists(Evaluations)) return new List<string>();
            return Directory.GetFiles(Evaluations, "*.json").Where(f => !f.EndsWith(".pourquoi.json", StringComparison.OrdinalIgnoreCase) && !Manuscrit(f)).OrderBy(f => f, StringComparer.Ordinal).ToList();
        }

        /// <summary>Vrai si ce sujet est un devoir du professeur, écrit à la main par les élèves (copies.py), et non une feuille à cocher.</summary>
        public static bool Manuscrit(string fichier)
        {
            try { return File.ReadAllText(fichier, Encoding.UTF8).IndexOf("\"type\": \"manuscrit\"", StringComparison.Ordinal) >= 0; }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        /// <summary>Les devoirs du professeur, le plus récent d'abord.</summary>
        public static List<string> Devoirs()
        {
            if (Racine == null || !Directory.Exists(Evaluations)) return new List<string>();
            return Directory.GetFiles(Evaluations, "*.json").Where(f => Manuscrit(f)).OrderByDescending(f => File.GetLastWriteTime(f)).ToList();
        }

        /// <summary>Les sujets qui portent une carte des notions (les suites fabriquées par l'IA répètent la même carte).</summary>
        public static List<string> Cartes()
        {
            return Sujets().Where(f => File.ReadAllText(f, Encoding.UTF8).IndexOf("\"genere_depuis\"", StringComparison.Ordinal) < 0).ToList();
        }

        /// <summary>Vrai si l'IA de lecture (llama.cpp et son modèle) est sur ce PC. Même dossier que lecteur_ia.py.</summary>
        public static bool IaPresente
        {
            get
            {
                string d = Path.Combine(Environment.GetEnvironmentVariable("RELAIS_IA") ?? @"C:\Data\relais-ia", "modeles");
                return Directory.Exists(d) && Directory.GetFiles(d, "*.gguf").Length >= 2;
            }
        }

        /// <summary>Lance un programme sans fenêtre et renvoie son code de sortie (-1 s'il n'a pas pu tourner ou a dépassé le délai).</summary>
        public static int Lancer(string fichier, string arguments, Action<string> ligne, int delaiMs)
        {
            try
            {
                ProcessStartInfo i = new ProcessStartInfo(fichier, arguments)
                {
                    UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                    WorkingDirectory = Racine == null ? Environment.CurrentDirectory : Dossier, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
                };
                i.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
                using (Process p = new Process { StartInfo = i })
                {
                    DataReceivedEventHandler lu = (o, e) => { if (e.Data != null && ligne != null) ligne(e.Data); };
                    p.OutputDataReceived += lu;
                    p.ErrorDataReceived += lu;
                    p.Start();
                    p.BeginOutputReadLine();
                    p.BeginErrorReadLine();
                    if (!p.WaitForExit(delaiMs)) { try { p.Kill(); } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { } return -1; }
                    p.WaitForExit();
                    return p.ExitCode;
                }
            }
            catch (System.ComponentModel.Win32Exception) { return -1; }
            catch (InvalidOperationException) { return -1; }
        }

        /// <summary>Lance un script du correcteur et renvoie ce qu'il a écrit. Lève une exception s'il échoue.</summary>
        public static List<string> Script(string arguments, int delaiMs = 600000)
        {
            List<string> lignes = new List<string>();
            int code = Lancer(Python, arguments, l => { lock (lignes) lignes.Add(l); }, delaiMs);
            if (code != 0) throw new InvalidOperationException(lignes.Count == 0 ? "Le correcteur s'est arrêté (code " + code + ")." : lignes.Last());
            return lignes;
        }

        /// <summary>Ouvre une console visible qui attend une touche à la fin (pour la console de crise, que le jury lit).</summary>
        public static void Console(string titre, string arguments)
        {
            string c = "/c \"title " + titre + " & \"" + Python + "\" " + arguments + " & echo. & pause\"";
            Process.Start(new ProcessStartInfo("cmd.exe", c) { WorkingDirectory = Dossier, UseShellExecute = true });
        }

        /// <summary>Vrai si le Python du projet et ses bibliothèques (OpenCV, NumPy, Pillow) sont prêts.</summary>
        public static bool Pret()
        {
            return Racine != null && File.Exists(Python) && Lancer(Python, "-c \"import cv2, numpy, PIL\"", null, 120000) == 0;
        }

        /// <summary>Un Python 3.10 ou plus récent installé sur le PC : la commande et ses premiers arguments, ou null.</summary>
        static string[] TrouverPython()
        {
            List<string[]> essais = new List<string[]> { new[] { "py", "-3" }, new[] { "python" } };
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string prog = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            foreach (string d in new[] { Path.Combine(local, @"Programs\Python"), prog })
                if (Directory.Exists(d))
                    foreach (string sd in Directory.GetDirectories(d, "Python3*").OrderByDescending(x => x))
                        essais.Add(new[] { Path.Combine(sd, "python.exe") });
            essais.Add(new[] { Path.Combine(local, @"Python\bin\python.exe") });
            foreach (string[] e in essais)
            {
                if (e[0].Contains("\\") && !File.Exists(e[0])) continue;
                StringBuilder sortie = new StringBuilder();
                string args = string.Join(" ", e.Skip(1)) + " -c \"import sys; print(sys.version_info >= (3, 10))\"";
                // Le faux « python » de Windows, qui renvoie vers le Microsoft Store, ne répond pas True : il est écarté.
                if (Lancer(e[0], args, l => sortie.AppendLine(l), 20000) == 0 && sortie.ToString().Contains("True")) return e;
            }
            return null;
        }

        /// <summary>
        /// Prépare le correcteur une fois pour toutes : un Python propre au projet (.venv) et ses bibliothèques.
        /// La première fois, il faut Internet pour télécharger les bibliothèques ; ensuite tout marche sans connexion.
        /// Renvoie un message d'erreur en français, ou null si tout est prêt.
        /// </summary>
        public static string Preparer(Action<string> etape)
        {
            if (Racine == null) return "Le dossier « correcteur » n'est pas à côté de l'application.";
            if (Pret()) return null;
            if (!File.Exists(Python))
            {
                etape("Je cherche Python sur ce PC…");
                string[] py = TrouverPython();
                if (py == null) return "Python 3 n'est pas installé sur ce PC. Installe-le depuis python.org (gratuit), puis clique à nouveau sur « Préparer ».";
                etape("Je prépare un Python réservé à Relais…");
                string args = string.Join(" ", py.Skip(1)) + " -m venv \"" + Path.Combine(Racine, ".venv") + "\"";
                if (Lancer(py[0], args, null, 300000) != 0 || !File.Exists(Python)) return "Impossible de préparer Python dans le dossier du projet.";
            }
            etape("J'installe OpenCV, NumPy et Pillow (quelques minutes, une seule fois)…");
            List<string> sortie = new List<string>();
            int code = Lancer(Python, "-m pip install --disable-pip-version-check -r \"" + Path.Combine(Dossier, "requirements.txt") + "\"", l => { lock (sortie) sortie.Add(l); }, 1200000);
            if (code != 0) return "L'installation des bibliothèques a échoué. Il faut Internet la première fois. (" + (sortie.Count == 0 ? "code " + code : sortie.Last()) + ")";
            return Pret() ? null : "Les bibliothèques sont installées mais ne se chargent pas.";
        }
    }
}
