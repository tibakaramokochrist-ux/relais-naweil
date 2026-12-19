using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace Dabord
{
    /// <summary>
    /// L'envoi rapide, sans Internet : l'ordinateur du professeur sert les paquets de la classe sur le réseau local
    /// (le Wi-Fi de l'école, ou le partage de connexion de son téléphone, qui ne consomme pas de forfait pour cela).
    /// L'élève les prend depuis son Dabord ou depuis le navigateur de son téléphone. Chaque prise est notée :
    /// c'est l'accusé de réception que le professeur voit en face de chaque élève.
    /// </summary>
    public class ServeurClasse
    {
        public const int Port = 8642;
        TcpListener ecoute;
        public string Dossier { get; private set; }
        public bool Actif { get { return ecoute != null; } }
        /// <summary>Appelé (hors du fil de l'interface) quand un élève a reçu ou ouvert son paquet.</summary>
        public event Action<string> Recu;

        public string Fichier { get { return Path.Combine(Dossier, "envois.json"); } }

        // Le code secret de chaque élève (4 chiffres) : sans lui, on ne peut ni prendre un paquet ni voir une note. Rangé dans acces.json de la classe.
        static readonly Dictionary<string, Dictionary<string, string>> codesParClasse = new Dictionary<string, Dictionary<string, string>>();

        public static Dictionary<string, string> CodesDe(string dossierClasse)
        {
            lock (codesParClasse)
            {
                Dictionary<string, string> c;
                string f = Path.Combine(dossierClasse, "acces.json");
                if (!codesParClasse.TryGetValue(dossierClasse, out c))
                {
                    c = new Dictionary<string, string>();
                    try
                    {
                        Dictionary<string, object> d = File.Exists(f) ? new JavaScriptSerializer().DeserializeObject(File.ReadAllText(f, Encoding.UTF8)) as Dictionary<string, object> : null;
                        if (d != null) foreach (KeyValuePair<string, object> kv in d) c[kv.Key] = Convert.ToString(kv.Value);
                    }
                    catch (IOException) { }
                    catch (ArgumentException) { }
                    catch (InvalidOperationException) { }
                    codesParClasse[dossierClasse] = c;
                }
                string d2 = Path.Combine(dossierClasse, "paquets");
                bool neuf = false;
                if (Directory.Exists(d2))
                    using (System.Security.Cryptography.RandomNumberGenerator alea = System.Security.Cryptography.RandomNumberGenerator.Create())
                        foreach (string n in Directory.GetFiles(d2, "*.relais.json").Select(x => Path.GetFileName(x).Replace(".relais.json", "")))
                            if (!c.ContainsKey(n))
                            {
                                byte[] o = new byte[4];
                                alea.GetBytes(o);
                                c[n] = (BitConverter.ToUInt32(o, 0) % 9000 + 1000).ToString(System.Globalization.CultureInfo.InvariantCulture);
                                neuf = true;
                            }
                if (neuf) File.WriteAllText(f, new JavaScriptSerializer().Serialize(c), new UTF8Encoding(false));
                return new Dictionary<string, string>(c);
            }
        }

        // Les demandes d'admission : l'élève tape son numéro, son téléphone affiche un code, le professeur compare et admet.
        readonly List<string[]> demandes = new List<string[]>();

        public List<string[]> Demandes() { lock (verrouClasse) return demandes.Select(d => new[] { d[0], d[1] }).ToList(); }

        /// <summary>Vrai si c'est une nouvelle demande.</summary>
        bool Demander(string eleve, string code)
        {
            if (code.Length != 4 || code.Any(ch => ch < '0' || ch > '9') || Paquet(eleve) == null) return false;
            lock (verrouClasse)
            {
                if (demandes.Any(d => d[0] == eleve && d[1] == code)) return false;
                if (demandes.Count >= 100 || demandes.Count(d => d[0] == eleve) >= 3) return false; // pas de déluge de demandes sur le réseau
                demandes.Add(new[] { eleve, code });
                return true;
            }
        }

        /// <summary>Le professeur admet cet appareil pour cet élève : son code devient le code de l'élève.</summary>
        public void Admettre(string eleve, string code)
        {
            CodesDe(Dossier);
            lock (codesParClasse)
            {
                Dictionary<string, string> c = codesParClasse[Dossier];
                c[eleve] = code;
                File.WriteAllText(Path.Combine(Dossier, "acces.json"), new JavaScriptSerializer().Serialize(c), new UTF8Encoding(false));
            }
            lock (verrouClasse) demandes.RemoveAll(d => d[0] == eleve);
            Noter(eleve, "admis", "PC");
        }

        bool Autorise(string eleve, string code) { string v; return code != "" && CodesDe(Dossier).TryGetValue(eleve, out v) && v == code; }

        // La classe virtuelle : les élèves qui ont rejoint (ils se manifestent toutes les quelques secondes) et les paquets que le professeur a envoyés.
        readonly Dictionary<string, DateTime> presents = new Dictionary<string, DateTime>();
        readonly Dictionary<string, string> publies = new Dictionary<string, string>();
        readonly object verrouClasse = new object();
        const int SecondesPresent = 20;

        /// <summary>Les numéros des élèves actuellement dans la classe (vus dans les dernières secondes).</summary>
        public List<string> Connectes()
        {
            lock (verrouClasse) return presents.Where(kv => (DateTime.Now - kv.Value).TotalSeconds <= SecondesPresent).Select(kv => kv.Key).OrderBy(x => x, StringComparer.Ordinal).ToList();
        }

        /// <summary>Le professeur envoie : chaque paquet du dossier devient « prêt » pour son élève, qui le reçoit tout seul. Renvoie le nombre de paquets envoyés.</summary>
        public int Publier()
        {
            string d = Path.Combine(Dossier, "paquets");
            if (!Directory.Exists(d)) return 0;
            int n = 0;
            lock (verrouClasse)
                foreach (string f in Directory.GetFiles(d, "*.relais.json"))
                {
                    publies[Path.GetFileName(f).Replace(".relais.json", "")] = File.GetLastWriteTimeUtc(f).Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture) + "-" + DateTime.Now.Ticks;
                    n++;
                }
            return n;
        }

        public int NbPublies { get { lock (verrouClasse) return publies.Count; } }

        /// <summary>Note qu'un élève est là. Vrai si c'est une arrivée (il n'y était pas).</summary>
        bool Present(string eleve)
        {
            lock (verrouClasse)
            {
                DateTime avant;
                bool arrive = !presents.TryGetValue(eleve, out avant) || (DateTime.Now - avant).TotalSeconds > SecondesPresent;
                presents[eleve] = DateTime.Now;
                return arrive;
            }
        }

        string Version(string eleve)
        {
            lock (verrouClasse) { string v; return publies.TryGetValue(eleve, out v) ? v : ""; }
        }

        public void Demarrer(string dossierClasse)
        {
            Arreter();
            Dossier = dossierClasse;
            TcpListener l = new TcpListener(IPAddress.Any, Port);
            l.Start();
            ecoute = l;
            Task.Run(() =>
            {
                while (true)
                {
                    TcpClient c;
                    try { c = l.AcceptTcpClient(); }
                    catch (SocketException) { return; }
                    catch (ObjectDisposedException) { return; }
                    catch (InvalidOperationException) { return; }
                    Task.Run(() => Servir(c));
                }
            });
        }

        public void Arreter()
        {
            if (ecoute == null) return;
            try { ecoute.Stop(); } catch (SocketException) { }
            ecoute = null;
        }

        /// <summary>Les adresses de ce PC sur le réseau local, celles du Wi-Fi d'abord.</summary>
        public static List<string> Adresses()
        {
            List<string> r = new List<string>();
            try
            {
                foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                    .OrderBy(n => n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? 0 : 1))
                    foreach (UnicastIPAddressInformation a in n.GetIPProperties().UnicastAddresses)
                        if (a.Address.AddressFamily == AddressFamily.InterNetwork && !a.Address.ToString().StartsWith("169.254", StringComparison.Ordinal)) r.Add(a.Address.ToString());
            }
            catch (NetworkInformationException) { }
            return r.Distinct().ToList();
        }

        /// <summary>Les accusés de réception : numéro de l'élève → « reçu le … » et « ouvert le … ».</summary>
        public static Dictionary<string, Dictionary<string, object>> Recus(string dossierClasse)
        {
            Dictionary<string, Dictionary<string, object>> r = new Dictionary<string, Dictionary<string, object>>();
            string f = Path.Combine(dossierClasse, "envois.json");
            try
            {
                Dictionary<string, object> d = File.Exists(f) ? new JavaScriptSerializer().DeserializeObject(File.ReadAllText(f, Encoding.UTF8)) as Dictionary<string, object> : null;
                if (d != null) foreach (KeyValuePair<string, object> kv in d) { Dictionary<string, object> x = kv.Value as Dictionary<string, object>; if (x != null) r[kv.Key] = x; }
            }
            catch (IOException) { }
            catch (ArgumentException) { }
            catch (InvalidOperationException) { }
            return r;
        }

        static readonly object verrouFichier = new object();

        /// <summary>Note un accusé de réception dans envois.json (« recu » : fichier pris ; « ouvert » : rangé dans Dabord).</summary>
        public static void NoterDans(string dossierClasse, string eleve, string quoi, string par)
        {
            lock (verrouFichier)
            {
                Dictionary<string, Dictionary<string, object>> r = Recus(dossierClasse);
                Dictionary<string, object> x;
                if (!r.TryGetValue(eleve, out x)) r[eleve] = x = new Dictionary<string, object>();
                x[quoi] = DateTime.Now.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture);
                if (quoi == "ouvert" && !x.ContainsKey("recu")) x["recu"] = x[quoi];
                x["par"] = par;
                File.WriteAllText(Path.Combine(dossierClasse, "envois.json"), new JavaScriptSerializer().Serialize(r), new UTF8Encoding(false));
            }
        }

        public void Noter(string eleve, string quoi, string par)
        {
            NoterDans(Dossier, eleve, quoi, par);
            Action<string> a = Recu;
            if (a != null) a(eleve);
        }

        /// <summary>Lit une requête POST (le paquet envoyé par le professeur après le scan) et répond « ok ».</summary>
        public static string LirePost(TcpClient c)
        {
            using (c)
            {
                try
                {
                    c.ReceiveTimeout = c.SendTimeout = 8000;
                    NetworkStream s = c.GetStream();
                    string tete = LireTete(s);
                    int n = 0;
                    foreach (string l in tete.Split('\n'))
                        if (l.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase)) int.TryParse(l.Substring(15).Trim(), out n);
                    if (!tete.StartsWith("POST /paquet", StringComparison.Ordinal) || n <= 0 || n > 5000000) { Repondre(s, 404, "text/plain", Encoding.ASCII.GetBytes("non")); return null; }
                    byte[] corps = new byte[n];
                    for (int lu = 0, k; lu < n; lu += k) { k = s.Read(corps, lu, n - lu); if (k <= 0) return null; }
                    Repondre(s, 200, "text/plain", Encoding.ASCII.GetBytes("ok"));
                    return Encoding.UTF8.GetString(corps);
                }
                catch (IOException) { return null; }
                catch (SocketException) { return null; }
            }
        }

        /// <summary>Un numéro d'élève sans danger pour un nom de fichier : lettres, chiffres et tiret.</summary>
        static bool NomSur(string eleve) { return eleve.Length > 0 && eleve.Length <= 20 && eleve.All(ch => char.IsLetterOrDigit(ch) || ch == '-'); }

        /// <summary>Lit le corps d'une requête POST selon Content-Length (null si absent, nul ou plus grand que max).</summary>
        static byte[] LireCorps(Stream s, string tete, int max)
        {
            int n = 0;
            foreach (string l in tete.Split('\n'))
                if (l.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase)) int.TryParse(l.Substring(15).Trim(), out n);
            if (n <= 0 || n > max) return null;
            byte[] corps = new byte[n];
            for (int lu = 0, k; lu < n; lu += k) { k = s.Read(corps, lu, n - lu); if (k <= 0) return null; }
            return corps;
        }

        string Paquet(string eleve)
        {
            if (eleve.Length == 0 || eleve.Any(ch => !char.IsLetterOrDigit(ch) && ch != '-')) return null;
            string f = Path.Combine(Dossier, "paquets", eleve + ".relais.json");
            return File.Exists(f) ? f : null;
        }

        void Servir(TcpClient c)
        {
            using (c)
            {
                try
                {
                    c.ReceiveTimeout = c.SendTimeout = 8000;
                    NetworkStream s = c.GetStream();
                    string tete = LireTete(s);
                    string[] premiere = tete.Split('\n')[0].Trim().Split(' ');
                    if (premiere.Length < 2) return;
                    string methode = premiere[0], chemin = Uri.UnescapeDataString(premiere[1].Split('?')[0]);
                    string qui = ((IPEndPoint)c.Client.RemoteEndPoint).Address.ToString();
                    string[] morceaux = chemin.Trim('/').Split('/');
                    string requete = premiere[1].Contains("?") ? premiere[1].Substring(premiere[1].IndexOf('?') + 1) : "", code = "";
                    foreach (string kv in requete.Split('&')) if (kv.StartsWith("c=", StringComparison.Ordinal)) code = Uri.UnescapeDataString(kv.Substring(2));
                    if (morceaux.Length == 2 && (morceaux[0] == "paquet" || morceaux[0] == "ouvert" || morceaux[0] == "retour" || morceaux[0] == "copie")
                        && !Autorise(morceaux[1], code))
                    { Repondre(s, 403, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("Numéro ou code secret incorrect.")); return; }
                    if (methode == "GET" && chemin == "/") { Repondre(s, 200, "text/html; charset=utf-8", Encoding.UTF8.GetBytes(Accueil())); return; }
                    // La classe virtuelle : l'élève rejoint, puis demande toutes les quelques secondes si son professeur lui a envoyé quelque chose.
                    if (methode == "POST" && morceaux.Length == 2 && morceaux[0] == "rejoindre" && NomSur(morceaux[1]))
                    {
                        if (Autorise(morceaux[1], code)) { if (Present(morceaux[1])) Noter(morceaux[1], "rejoint", qui); }
                        else if (Demander(morceaux[1], code)) Noter(morceaux[1], "demande", qui);
                        Repondre(s, 200, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("ok"));
                        return;
                    }
                    if (methode == "GET" && morceaux.Length == 2 && morceaux[0] == "etat" && NomSur(morceaux[1]))
                    {
                        bool admis = Autorise(morceaux[1], code);
                        if (admis) { if (Present(morceaux[1])) Noter(morceaux[1], "rejoint", qui); }
                        else if (Demander(morceaux[1], code)) Noter(morceaux[1], "demande", qui);
                        string v = admis ? Version(morceaux[1]) : "";
                        bool pret = v != "" && Paquet(morceaux[1]) != null;
                        Repondre(s, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes("{\"admis\":" + (admis ? "true" : "false") + ",\"pret\":" + (pret ? "true" : "false") + ",\"version\":\"" + (pret ? v : "") + "\"}"));
                        return;
                    }
                    // Le code QR de la classe : le téléphone y lit les numéros de la classe et l'élève touche le sien.
                    if (methode == "GET" && chemin == "/classe")
                    {
                        Repondre(s, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(new Dictionary<string, object> { { "classe", Path.GetFileName(Dossier) } })));
                        return;
                    }
                    if (methode == "GET" && morceaux.Length == 2 && morceaux[0] == "etat" && NomSur(morceaux[1]))
                    {
                        if (Present(morceaux[1])) Noter(morceaux[1], "rejoint", qui);
                        string v = Version(morceaux[1]);
                        bool pret = v != "" && Paquet(morceaux[1]) != null;
                        Repondre(s, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes("{\"pret\":" + (pret ? "true" : "false") + ",\"version\":\"" + (pret ? v : "") + "\"}"));
                        return;
                    }
                    if (methode == "GET" && morceaux.Length == 2 && morceaux[0] == "paquet")
                    {
                        string f = Paquet(morceaux[1]);
                        if (f == null) { Repondre(s, 404, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("Pas de paquet pour cet élève.")); return; }
                        Repondre(s, 200, "application/json; charset=utf-8", File.ReadAllBytes(f), "attachment; filename=\"" + morceaux[1] + ".relais.json\"");
                        Noter(morceaux[1], "recu", qui);
                        return;
                    }
                    if (methode == "POST" && morceaux.Length == 2 && morceaux[0] == "ouvert" && Paquet(morceaux[1]) != null)
                    {
                        Noter(morceaux[1], "ouvert", qui);
                        Repondre(s, 200, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("ok"));
                        return;
                    }
                    // Du téléphone vers le PC : son retour (JSON : minutes, flamme, tâches finies) ou la photo d'une copie.
                    if (methode == "POST" && morceaux.Length == 2 && (morceaux[0] == "retour" || morceaux[0] == "copie") && NomSur(morceaux[1]))
                    {
                        byte[] corps = LireCorps(s, tete, 15000000);
                        if (corps == null || corps.Length == 0) { Repondre(s, 404, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("Rien reçu (vide ou trop gros).")); return; }
                        bool retour = morceaux[0] == "retour";
                        string ext = retour ? ".json" : (tete.IndexOf("image/png", StringComparison.OrdinalIgnoreCase) >= 0 ? ".png" : ".jpg");
                        string sous = Path.Combine(Dossier, retour ? "retours" : "copies");
                        Directory.CreateDirectory(sous);
                        File.WriteAllBytes(Path.Combine(sous, morceaux[1] + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture) + ext), corps);
                        Noter(morceaux[1], morceaux[0], qui);
                        Repondre(s, 200, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("ok"));
                        return;
                    }
                    Repondre(s, 404, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("Introuvable."));
                }
                catch (IOException) { }
                catch (SocketException) { }
                catch (ObjectDisposedException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        string Accueil()
        {
            StringBuilder h = new StringBuilder("<!DOCTYPE html><html lang=\"fr\"><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\"><title>Relais</title>");
            h.Append("<body style=\"font-family:sans-serif;background:#0d1326;color:#fff;padding:20px\"><h1>Relais : ton rattrapage</h1><p>Touche ton numéro pour prendre ton fichier, puis ouvre-le dans Dabord.</p>");
            h.Append("<p>Ouvre l'application Relais, scanne le code de la classe, et entre ton numéro et ton code secret.</p>");
            return h.Append("</body></html>").ToString();
        }

        static string LireTete(Stream s)
        {
            List<byte> b = new List<byte>();
            int x;
            while (b.Count < 16384 && (x = s.ReadByte()) >= 0)
            {
                b.Add((byte)x);
                int n = b.Count;
                if (n >= 4 && b[n - 4] == 13 && b[n - 3] == 10 && b[n - 2] == 13 && b[n - 1] == 10) break;
            }
            return Encoding.ASCII.GetString(b.ToArray());
        }

        static void Repondre(Stream s, int code, string type, byte[] corps, string piece = null)
        {
            string t = "HTTP/1.1 " + code + (code == 200 ? " OK" : code == 403 ? " Forbidden" : " Not Found") + "\r\nContent-Type: " + type + "\r\nContent-Length: " + corps.Length +
                (piece != null ? "\r\nContent-Disposition: " + piece : "") + "\r\nConnection: close\r\n\r\n";
            byte[] e = Encoding.ASCII.GetBytes(t);
            s.Write(e, 0, e.Length);
            s.Write(corps, 0, corps.Length);
        }

        /// <summary>Côté élève : prend son paquet chez le professeur, puis dit qu'il l'a ouvert. Renvoie le texte du paquet.</summary>
        public static string Prendre(string adresse, string eleve)
        {
            string hote = adresse.Trim();
            if (hote.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) hote = hote.Substring(7);
            hote = hote.TrimEnd('/');
            if (!hote.Contains(":")) hote += ":" + Port;
            using (WebClient w = new WebClient { Encoding = Encoding.UTF8 })
                return w.DownloadString("http://" + hote + "/paquet/" + Uri.EscapeDataString(eleve));
        }

        public static void DireOuvert(string adresse, string eleve)
        {
            string hote = adresse.Trim();
            if (hote.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) hote = hote.Substring(7);
            hote = hote.TrimEnd('/');
            if (!hote.Contains(":")) hote += ":" + Port;
            try { using (WebClient w = new WebClient()) w.UploadString("http://" + hote + "/ouvert/" + Uri.EscapeDataString(eleve), ""); }
            catch (WebException) { }
        }
    }

    /// <summary>Une petite fenêtre qui demande un texte (comme DemandeCode, mais lisible).</summary>
    class DemandeTexte : Window
    {
        string[] valeurs;

        DemandeTexte(Window parent, string titre, string texte, string[] noms, string[] depart)
        {
            WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; AllowsTransparency = true; Background = Brushes.Transparent;
            ShowInTaskbar = false; Title = titre; FontFamily = Ui.Texte; Width = 480; SizeToContent = SizeToContent.Height;
            if (parent != null && parent.IsVisible) { Owner = parent; WindowStartupLocation = WindowStartupLocation.CenterOwner; } else WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Resources.MergedDictionaries.Add(Ui.Styles);
            StackPanel champs = Ui.Pile();
            TextBox[] t = new TextBox[noms.Length];
            for (int i = 0; i < noms.Length; i++)
            {
                t[i] = new TextBox { FontSize = 18, Padding = new Thickness(12, 8, 12, 8), Background = Ui.Creux, Foreground = Ui.Encre, BorderThickness = new Thickness(0), CaretBrush = Ui.Encre, Text = depart[i] };
                champs.Children.Add(Ui.T(noms[i], 13.5, Ui.Gris, true).Marge(0, i == 0 ? 0 : 12, 0, 4));
                champs.Children.Add(t[i]);
            }
            Action valider = () => { valeurs = t.Select(x => x.Text.Trim()).ToArray(); Close(); };
            foreach (TextBox x in t) x.KeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Enter) valider(); };
            WrapPanel boutons = Ui.Suite(Ui.Bouton("Valider", valider, "Fort").Marge(0, 0, 8, 0), Ui.Bouton("Annuler", Close));
            Border b = Ui.Panneau(Ui.Pile(Ui.Titre(titre, 24), Ui.T(texte, 15, Ui.Gris).Marge(0, 8, 0, 16), champs, boutons.Marge(0, 18, 0, 0)), 28).Marge(20, 20, 20, 20);
            b.BorderBrush = Ui.Trait; b.BorderThickness = new Thickness(1);
            b.Effect = new DropShadowEffect { BlurRadius = 30, ShadowDepth = 4, Opacity = 0.45 };
            Content = b;
            PreviewKeyDown += (s, e) => { if (e.Key == System.Windows.Input.Key.Escape) Close(); };
            Loaded += (s, e) => { Ui.Entrer(b); t[0].Focus(); t[0].SelectAll(); };
        }

        /// <summary>Les textes tapés, ou null si on annule.</summary>
        public static string[] Demander(Window parent, string titre, string texte, string[] noms, string[] depart)
        {
            DemandeTexte d = new DemandeTexte(parent, titre, texte, noms, depart);
            d.ShowDialog();
            return d.valeurs;
        }
    }
}
